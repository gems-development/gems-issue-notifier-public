using Gems.TechSupport.Domain.Primitives;

namespace Gems.TechSupport.Domain.Events;

public record StaleIssueNotificationEvent(
    long IssueId,
    long AssigneeId,
    string AssigneeFullName,
    int hours) : IDomainEvent;