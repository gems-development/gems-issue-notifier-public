using Gems.TechSupport.Application.Abstractions.Messengers;
using Gems.TechSupport.Domain.Events;
using Gems.TechSupport.Domain.Shared.CQRS;

namespace Gems.TechSupport.Application.EventHandlers;

public class IssueStaleNotificationEventHandler(
     IMessengerService messengerService
    ) : IDomainEventHandler<StaleIssueNotificationEvent>

{
    public Task Handle(StaleIssueNotificationEvent notification, CancellationToken cancellationToken)
    {
        return messengerService.SendStaleIssueNotificationAsync(
            notification.IssueId,
            notification.AssigneeId,
            notification.AssigneeFullName,
            notification.hours, cancellationToken);
    }
}

