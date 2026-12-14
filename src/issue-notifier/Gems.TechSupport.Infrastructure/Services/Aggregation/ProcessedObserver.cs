using Gems.TechSupport.Application.Abstractions.Data;
using Gems.TechSupport.Application.Abstractions.Aggregation;
using Gems.TechSupport.Domain.Events;
using Gems.TechSupport.Domain.Primitives;
using Gems.TechSupport.Persistence.Outbox;
using Microsoft.EntityFrameworkCore;

namespace Gems.TechSupport.Infrastructure.Services.Aggregation;

internal sealed class ProcessedObserver(IApplicationDbContext dbContext) : IProcessedObserver
{
    public async Task<bool> ObserveMessageAsync(
         long issueId,
         IReadOnlyCollection<IDomainEvent> events,
         int interval,
         CancellationToken cancellationToken)
    {
        if (events.Any(x => x is IssueCompletedEvent))
        {
            return false;
        }

        var firstUnprocessedEvent = await dbContext
            .Set<IssueCommentAggregatorOutBoxMessage>()
            .AsNoTracking()
            .Where(x => x.IssueId == issueId && x.ProcessedOnUtc == null)
            .MinAsync(x => (DateTime?)x.OccuredOnUtc, cancellationToken);

        if (firstUnprocessedEvent is null)
        {
            return false;
        }

        var lastProcessedEvent = await dbContext
            .Set<IssueCommentAggregatorOutBoxMessage>()
            .AsNoTracking()
            .Where(x => x.IssueId == issueId && x.ProcessedOnUtc != null)
            .MaxAsync(x => (DateTime?)x.ProcessedOnUtc, cancellationToken);

        if (lastProcessedEvent is null)
        {
            return true;
        }

        var alreadyProcessedInWindow = firstUnprocessedEvent.Value - lastProcessedEvent.Value;

        return alreadyProcessedInWindow > TimeSpan.FromHours(interval);
    }
    public async Task<bool> ObserveIssueDeadlineUpdatedEventAsync(
        long issueId,
         CancellationToken cancellationToken)
    {

        var lastProcessedIssueDeadlineUpdatedEvent = await dbContext
            .Set<IssueCommentAggregatorOutBoxMessage>()
            .AsNoTracking()
            .Where(x => x.IssueId == issueId 
                && x.ProcessedOnUtc != null 
                && x.Type.Equals("IssueDeadlineUpdatedEvent"))
            .MaxAsync(x => (DateTime?)x.ProcessedOnUtc, cancellationToken);

        var IsIssueDeadlineUpdatedProcessedMoreMonth = dbContext
            .Set<IssueCommentAggregatorOutBoxMessage>()
            .AsNoTracking()
            .Where(x => x.IssueId == issueId 
                && lastProcessedIssueDeadlineUpdatedEvent >= DateTime.Today.AddDays(1));
    
        return lastProcessedIssueDeadlineUpdatedEvent.HasValue
            && lastProcessedIssueDeadlineUpdatedEvent.Value > DateTime.UtcNow.AddDays(-1);
    }
}
