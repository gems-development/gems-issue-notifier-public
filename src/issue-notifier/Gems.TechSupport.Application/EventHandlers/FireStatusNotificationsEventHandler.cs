using Gems.TechSupport.Application.Abstractions.Messengers;
using Gems.TechSupport.Domain.Events;
using Gems.TechSupport.Domain.Shared.CQRS;

namespace Gems.TechSupport.Application.EventHandlers;
internal sealed class FireStatusNotificationEventHandler(
     IMessengerService messengerService
    ) : IDomainEventHandler<FireStatusNotificationEvent>

{
    public Task Handle(FireStatusNotificationEvent notification, CancellationToken cancellationToken)
    {
        return messengerService.SendFireStatusNotificationAsync(
            notification.IssueId,
            notification.AssigneeId,
            notification.AssigneeFullName,
            cancellationToken);
    }
}
