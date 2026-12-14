using Gems.TechSupport.Application.Abstractions.Messengers;
using Gems.TechSupport.Domain.Events;
using Gems.TechSupport.Domain.Shared.CQRS;

namespace Gems.TechSupport.Application.EventHandlers;

internal sealed class IssueCommentCreatedEventHandler(IMessengerService messengerService) 
    : IDomainEventHandler<IssueCommentCreatedEvent>
{
    public Task Handle(IssueCommentCreatedEvent notification, CancellationToken cancellationToken)
    {
        if (notification.isCommentPublic) {
            return messengerService.SendIssueNewCommentNotificationAsync(
                notification.IssueId,
                notification.AssigneeId,
                notification.ContactFullName,
                notification.CommentContent, cancellationToken);
        }
        return Task.CompletedTask;
    }
}