using Gems.TechSupport.Application.Abstractions.Okdesk;
using Gems.TechSupport.Application.Requests;
using Gems.TechSupport.Domain.Events;
using Gems.TechSupport.Domain.Shared.CQRS;

namespace Gems.TechSupport.Application.EventHandlers;

internal sealed class IssueStatusUpdatedEventHandler(
    IOkdeskNotificationTemplatesProvider templatesProvider,
    IOkdeskService okdeskService)
    : IDomainEventHandler<IssueStatusUpdatedEvent>
{
    public Task Handle(IssueStatusUpdatedEvent notification, CancellationToken cancellationToken)
    {
        var content = templatesProvider.GetStatusUpdatedTemplate(notification.NewStatus);
        var request = new PostIssueCommentRequest(notification.IssueId, content, notification.AssigneeId);
        return okdeskService.PostCommentAsync(request, cancellationToken);
    }
}
