using Gems.TechSupport.Application.Abstractions.Messengers;
using Gems.TechSupport.Domain.Enums;

namespace Gems.TechSupport.Infrastructure.Services.Messengers;

internal sealed class DummyMessengerService : IMessengerService
{
	public Task SendIssueNewCommentNotificationAsync(
			long issueId,
			long? assigneeId,
			string contactFullName,
			string commentContent,
			CancellationToken cancellationToken) =>
		Task.CompletedTask;

	public Task SendIssuePriorityUpdatedNotificationAsync(
			long issueId,
			long? assigneeId,
			string contactFullName,
			IssuePriority priority,
			CancellationToken cancellationToken) =>
		Task.CompletedTask;

	public Task SendStaleIssueNotificationAsync(
			long issueId,
			long? assigneeId,
			string assigneeFullName,
			int hoursWithoutComments,
			CancellationToken cancellationToken) =>
		Task.CompletedTask;

    public Task SendFireStatusNotificationAsync(
            long issueId,
            long? assigneeId,
            string assigneeFullName,
            CancellationToken cancellationToken) =>
        Task.CompletedTask;

}
