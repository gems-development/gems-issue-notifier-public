using Gems.TechSupport.Application.Abstractions.Messengers;
using Gems.TechSupport.Domain.Models;
using Gems.TechSupport.Infrastructure.Extensions;
using Gems.TechSupport.Infrastructure.Services.Okdesk;
using Gems.TechSupport.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using Quartz;

namespace Gems.TechSupport.Infrastructure.BackgroundJobs;

[DisallowConcurrentExecution]
internal sealed class StaleIssueNotificationJob(
    ApplicationDbContext dbContext,
    IOptionsMonitor<OkdeskOptions> okdeskOptions,
    IOptionsMonitor<StaleIssueNotificationOptions> optionsMonitor
    ) : IJob
{
    public async Task Execute(IJobExecutionContext context)
    {
        var options = optionsMonitor.CurrentValue;
        var now = DateTime.UtcNow;
        var silenceThreshold = now.AddHours(-options.SilenceThresholdInHours);

        var activeIssues = await GetActiveIssuesAsync(context.CancellationToken);

        foreach (var issue in activeIssues)
        {
            if (issue.IsSkitType) continue;

            var lastCommentAt = issue.Comments
                .Where(c => c.Assignee is not null && c.Assignee.Id == issue.Assignee!.Id)
                .Max(c => (DateTime?)c.CreatedAt);

            var lastActivity = lastCommentAt ?? issue.CreatedAt;
            if (lastActivity is null || lastActivity >= silenceThreshold) continue;

            if (issue.StaleNotifiedAt is not null)
            {
                if (issue.StaleNotifiedAt > lastActivity
                    && (now - issue.StaleNotifiedAt.Value).TotalHours < options.RepeatIntervalInHours)
                    continue;
            }

            var hours = (int)(now - lastActivity.Value).TotalHours;

            issue.MarkAsStaleNotified(hours);
        }

        await dbContext.SaveChangesAsync(context.CancellationToken);

        var trigger = context.Trigger as ISimpleTrigger;

        if (trigger != null)
        {

            var currentIntervalMinutes = (int)trigger.RepeatInterval.TotalMinutes;

            if (currentIntervalMinutes != options.CheckIntervalInMinutes)
                await QuartzTriggerUpdater.UpdateIntervalMinutesAsync(context, options.CheckIntervalInMinutes);
        }
    }

    private Task<List<Issue>> GetActiveIssuesAsync(CancellationToken cancellationToken)
    {
        return dbContext.Issues
            .Active()
            .ApplyFilter(okdeskOptions.CurrentValue)
            .Include(i => i.Assignee)
            .Include(i => i.Comments)
                .ThenInclude(c => c.Assignee)
            .ToListAsync(cancellationToken);
    }
}
