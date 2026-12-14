using Gems.TechSupport.Application.Abstractions.Data;
using Gems.TechSupport.Infrastructure.Services.Aggregation;
using Gems.TechSupport.Persistence.Outbox;
using MockQueryable.Moq;
using Moq;

namespace Gems.TechSupport.Application.Test.HelperMethods;

internal static class OutBoxMessagesSetup
{
    public static ProcessedObserver SetUpOutbox(
        Mock<IApplicationDbContext> dbContext,
        List<IssueCommentAggregatorOutBoxMessage> messages)
    {
        dbContext
            .Setup(x => x.Set<IssueCommentAggregatorOutBoxMessage>())
            .Returns(messages.BuildMockDbSet().Object);

        return new ProcessedObserver(dbContext.Object);
    }

    public static IssueCommentAggregatorOutBoxMessage CreateMessage(
        long issueId,
        DateTime occuredOnUtc,
        DateTime? processedOnUtc = null) =>
        new()
        {
            Id = Guid.NewGuid(),
            IssueId = issueId,
            Type = "test",
            Content = "test",
            OccuredOnUtc = occuredOnUtc,
            ProcessedOnUtc = processedOnUtc
        };
}