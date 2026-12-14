using Gems.TechSupport.Domain.Primitives;

namespace Gems.TechSupport.Domain.Events;
public record FireStatusNotificationEvent(
    long IssueId, 
    long AssigneeId, 
    string AssigneeFullName) : IDomainEvent;
