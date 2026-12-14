using Gems.TechSupport.Application.Abstractions.Data;
using Gems.TechSupport.Domain.Events;
using Gems.TechSupport.Domain.Primitives;
using Gems.TechSupport.Infrastructure.Services.Aggregation;
using Gems.TechSupport.Persistence.Outbox;
using Gems.TechSupport.Application.Test.HelperMethods;
using Moq;
using NUnit.Framework;

namespace Gems.TechSupport.Application.Test.AggregationTests;

[TestFixture]
public class ProcessedObserverTests
{
    private Mock<IApplicationDbContext> _dbContext = null!;
    private ProcessedObserver _sut = null!;

    [SetUp]
    public void SetUp()
    {
        _dbContext = new Mock<IApplicationDbContext>();
        _sut = new ProcessedObserver(_dbContext.Object);
    }

    [Test]
    public async Task ObserveMessageAsync_WhenEventsContainIssueCompletedEvent_ReturnsFalseWithoutQueryingOutbox()
    {
        // Arrange
        IDomainEvent[] events = [new IssueCompletedEvent(1, 10)];

        // Act
        var result = await _sut.ObserveMessageAsync(1, events, 1, CancellationToken.None);

        // Assert
        Assert.That(result, Is.False);
        _dbContext.Verify(x => x.Set<IssueCommentAggregatorOutBoxMessage>(), Times.Never);
    }

    [Test]
    public async Task ObserveMessageAsync_WhenIssueHasNoUnprocessedMessages_ReturnsFalse()
    {
        // Arrange
        _sut = OutBoxMessagesSetup.SetUpOutbox(
            _dbContext,
        [
            OutBoxMessagesSetup.CreateMessage(issueId: 1, occuredOnUtc: DateTime.UtcNow, processedOnUtc: DateTime.UtcNow)
        ]);

        // Act
        var result = await _sut.ObserveMessageAsync(1, Array.Empty<IDomainEvent>(), 1, CancellationToken.None);

        // Assert
        Assert.That(result, Is.False);
    }

    [Test]
    public async Task ObserveMessageAsync_WhenIssueHasNoProcessedMessages_ReturnsTrue()
    {
        // Arrange
        _sut = OutBoxMessagesSetup.SetUpOutbox(
            _dbContext,
        [
            OutBoxMessagesSetup.CreateMessage(issueId: 1, occuredOnUtc: DateTime.UtcNow)
        ]);

        // Act
        var result = await _sut.ObserveMessageAsync(1, Array.Empty<IDomainEvent>(), 1, CancellationToken.None);

        // Assert
        Assert.That(result, Is.True);
    }

    [Test]
    public async Task ObserveMessageAsync_WhenUnprocessedMessageIsOlderThanInterval_ReturnsTrue()
    {
        // Arrange
        var now = DateTime.UtcNow;
        _sut = OutBoxMessagesSetup.SetUpOutbox(
            _dbContext,
        [
            OutBoxMessagesSetup.CreateMessage(issueId: 1, occuredOnUtc: now.AddHours(-5), processedOnUtc: now.AddHours(-4)),
            OutBoxMessagesSetup.CreateMessage(issueId: 1, occuredOnUtc: now.AddHours(-2)),
            OutBoxMessagesSetup.CreateMessage(issueId: 2, occuredOnUtc: now.AddHours(-20), processedOnUtc: now.AddHours(-10))
        ]);

        // Act
        var result = await _sut.ObserveMessageAsync(1, Array.Empty<IDomainEvent>(), 1, CancellationToken.None);

        // Assert
        Assert.That(result, Is.True);
    }

    [Test]
    public async Task ObserveMessageAsync_WhenUnprocessedMessageIsExactlyAtIntervalBoundary_ReturnsFalse()
    {
        // Arrange
        var now = DateTime.UtcNow;
        _sut = OutBoxMessagesSetup.SetUpOutbox(
            _dbContext,
        [
            OutBoxMessagesSetup.CreateMessage(issueId: 1, occuredOnUtc: now.AddHours(-2), processedOnUtc: now.AddHours(-1)),
            OutBoxMessagesSetup.CreateMessage(issueId: 1, occuredOnUtc: now)
        ]);

        // Act
        var result = await _sut.ObserveMessageAsync(1, Array.Empty<IDomainEvent>(), 1, CancellationToken.None);

        // Assert
        Assert.That(result, Is.False);
    }

    [Test]
    public async Task ObserveMessageAsync_WhenUnprocessedMessageIsWithinInterval_ReturnsFalse()
    {
        // Arrange
        var now = DateTime.UtcNow;
        _sut = OutBoxMessagesSetup.SetUpOutbox(
            _dbContext,
        [
            OutBoxMessagesSetup.CreateMessage(issueId: 1, occuredOnUtc: now.AddHours(-2), processedOnUtc: now.AddHours(-1)),
            OutBoxMessagesSetup.CreateMessage(issueId: 1, occuredOnUtc: now.AddMinutes(-30))
        ]);

        // Act
        var result = await _sut.ObserveMessageAsync(1, Array.Empty<IDomainEvent>(), 1, CancellationToken.None);

        // Assert
        Assert.That(result, Is.False);
    }
}
