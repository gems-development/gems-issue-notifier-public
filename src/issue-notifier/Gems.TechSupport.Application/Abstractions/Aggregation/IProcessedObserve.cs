using Gems.TechSupport.Domain.Primitives;

namespace Gems.TechSupport.Application.Abstractions.Aggregation;

public interface IProcessedObserver
{
    public Task<bool> ObserveMessageAsync(
        long issueId,
        IReadOnlyCollection<IDomainEvent> events,
        int interval,
        CancellationToken cancellationToken
    );
    public Task<bool> ObserveIssueDeadlineUpdatedEventAsync(
        long issueId,
        CancellationToken cancellationToken
    );
}
