using Gems.TechSupport.Domain.Enums;

namespace Gems.TechSupport.Application.Abstractions.Messengers;

public interface IMessengerService
{
    Task SendIssueNewCommentNotificationAsync(long issueId, long? assigneeId, string contactFullName, string commentContent, CancellationToken cancellationToken);
    Task SendIssuePriorityUpdatedNotificationAsync(long issueId, long? assigneeId, string contactFullName, IssuePriority priority, CancellationToken cancellationToken);
    Task SendStaleIssueNotificationAsync(long issueId, long? assigneeId, string assigneeFullName, int hoursWithoutComments, CancellationToken cancellationToken);
    Task SendFireStatusNotificationAsync(long issueId, long? assigneeId, string assigneeFullName, CancellationToken cancellationToken);

}
