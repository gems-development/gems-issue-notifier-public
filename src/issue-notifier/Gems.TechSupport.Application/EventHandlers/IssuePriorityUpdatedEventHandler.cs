using Gems.TechSupport.Application.Abstractions.Messengers;
using Gems.TechSupport.Domain.Events;
using Gems.TechSupport.Domain.Shared.CQRS;

namespace Gems.TechSupport.Application.EventHandlers;

internal sealed class IssuePriorityUpdatedEventHandler(
    IMessengerService messengerService)
    : IDomainEventHandler<IssuePriorityUpdatedEvent>
{
    public Task Handle(IssuePriorityUpdatedEvent notification, CancellationToken cancellationToken)
    {
        return messengerService.SendIssuePriorityUpdatedNotificationAsync(
            notification.IssueId,
            notification.AssigneeId,
            notification.ContactFullName,
            notification.NewPriority, cancellationToken);
    }
}