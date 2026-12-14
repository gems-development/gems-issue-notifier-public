using Gems.TechSupport.Application.Abstractions.Messengers;
using Gems.TechSupport.Domain.Enums;

namespace Gems.TechSupport.Infrastructure.Services.Messengers;

public class MessengerService(IEnumerable<IMessengerService> messengers) : IMessengerService
{
    public Task SendIssueNewCommentNotificationAsync(long IssueId, long? assigneeId, string contactFullName, string commentContent,
        CancellationToken cancellationToken)
    {
        foreach (var messenger in messengers)
        {
            messenger.SendIssueNewCommentNotificationAsync(
                IssueId, 
                assigneeId, 
                contactFullName, 
                commentContent,
                cancellationToken
            );
        }
        
        return Task.CompletedTask;
    }

    public Task SendIssuePriorityUpdatedNotificationAsync(long IssueId, long? assigneeId, string contactFullName,
        IssuePriority priority, CancellationToken cancellationToken)
    {
        foreach (var messenger in messengers)
        {
            messenger.SendIssuePriorityUpdatedNotificationAsync(
                IssueId,
                assigneeId,
                contactFullName,
                priority,
                cancellationToken
            );
        }

        return Task.CompletedTask;
    }

    public Task SendStaleIssueNotificationAsync(long issueId, long? assigneeId, string assigneeFullName, int hoursWithoutComments,
        CancellationToken cancellationToken)
    {
        foreach (var messenger in messengers)
        {
            messenger.SendStaleIssueNotificationAsync(
                issueId,
                assigneeId,
                assigneeFullName,
                hoursWithoutComments,
                cancellationToken
            );
        }
        
        return Task.CompletedTask;
    }

    public Task SendFireStatusNotificationAsync(long issueId, long? assigneeId, string assigneeFullName,
        CancellationToken cancellationToken)
    {
        foreach (var messenger in messengers)
        {
            messenger.SendFireStatusNotificationAsync(
                issueId,
                assigneeId,
                assigneeFullName,
                cancellationToken
            );
        }

        return Task.CompletedTask;
    }
}