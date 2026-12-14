using Gems.TechSupport.Application.Abstractions.Messengers;
using Gems.TechSupport.Domain.Enums;
using Gems.TechSupport.Infrastructure.Services.Messengers.Fluxer;
using static Gems.TechSupport.Infrastructure.Services.Messengers.MessengerMethods;
using Moq;
using NUnit.Framework;

namespace Gems.TechSupport.Application.Test.FluxerTests;

[TestFixture]
public class FluxerSendIssuePriorityUpdatedNotificationAsyncTests
{
    private const long IssueId = 1;
    private const long AssigneeId = 1;
    private const string ContactFullName = "name";

    private Mock<IFluxerClientProvider> _fluxerClientProvider = null!;
    private ulong? _sentChannelId;
    private string? _sentMessage;

    private ulong SentChannelId
    {
        get
        {
            Assert.That(_sentChannelId, Is.Not.Null, "No message was sent.");
            return _sentChannelId!.Value;
        }
    }

    private string SentMessage
    {
        get
        {
            Assert.That(_sentMessage, Is.Not.Null, "No message was sent.");
            return _sentMessage!;
        }
    }

    [SetUp]
    public void SetUp()
    {
        _sentChannelId = null;
        _sentMessage = null;

        _fluxerClientProvider = new Mock<IFluxerClientProvider>();
        _fluxerClientProvider
            .Setup(x => x.SendMessageAsync(It.IsAny<ulong>(), It.IsAny<string>()))
            .Callback<ulong, string>((channelId, content) =>
            {
                _sentChannelId = channelId;
                _sentMessage = content;
            });
    }
    // ---------- Valid configuration ----------


    [Test]
    public async Task GivenChannelConfigured_ShouldSendToThatChannel()
    {
        var sut = CreateSut();

        await SendAsync(sut, IssuePriority.Low);

        VerifyRequestCount(Times.Once());

        Assert.That(SentChannelId, Is.EqualTo(FluxerOptionsSetup.DefaultOptions().Methods[IssuePriorityUpdated].ChannelId));
    }

    [Test]

    public async Task GivenValidConfiguration_ShouldReplaceAndSendMessage()
    {
        var sut = CreateSut();

        await SendAsync(sut, IssuePriority.Low);

        VerifyRequestCount(Times.Once());

        Assert.That(SentMessage, Does.Contain(FluxerOptionsSetup.DefaultOptions().AssigneeUsername[AssigneeId]));
        Assert.That(SentMessage, Does.Contain(IssueId.ToString()));
        Assert.That(SentMessage, Does.Contain(ContactFullName));
    }

    [TestCase(IssuePriority.Low, "Низкий")]
    public async Task GivenPriority_ShouldTranslateAndSendMessage(IssuePriority priority, string translatedPriority)
    {
        var sut = CreateSut();

        await SendAsync(sut, priority);

        VerifyRequestCount(Times.Once());
        Assert.That(SentMessage, Does.Contain(translatedPriority));
    }

    // ---------- Helpers ----------

    private IMessengerService CreateSut(FluxerOptions? options = null)
    {
        var monitor = FluxerOptionsSetup.CreateOptionsMonitor(
            options ?? FluxerOptionsSetup.DefaultOptions());
        return new FluxerService(_fluxerClientProvider.Object, monitor.Object);
    }

    private static Task SendAsync(IMessengerService sut, IssuePriority priority) =>
        sut.SendIssuePriorityUpdatedNotificationAsync(
            IssueId, AssigneeId, ContactFullName, priority, CancellationToken.None);

    private void VerifyRequestCount(Times times) =>
        _fluxerClientProvider.Verify(
            x => x.SendMessageAsync(It.IsAny<ulong>(), It.IsAny<string>()),
            times);
}