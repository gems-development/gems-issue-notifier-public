using Gems.TechSupport.Application.Abstractions.Okdesk;
using Gems.TechSupport.Application.Commands.Okdesk;
using Gems.TechSupport.Application.Requests;
using Gems.TechSupport.Domain.Enums;
using Gems.TechSupport.Infrastructure.Extensions;
using Gems.TechSupport.Infrastructure.Services.Okdesk;
using Gems.TechSupport.Persistence;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Microsoft.FeatureManagement;
using Quartz;

namespace Gems.TechSupport.Infrastructure.BackgroundJobs;

[DisallowConcurrentExecution]
internal sealed class ReminderJob(
    ApplicationDbContext dbContext,
    IOkdeskService okdeskService,
    ISender sender,
    IOptionsMonitor<OkdeskOptions> okdeskOptions,
    IOptionsMonitor<ReminderOptions> options,
    IFeatureManager featureManager,
    ILogger<ReminderJob> logger)
    : IJob
{
    public async Task Execute(IJobExecutionContext context)
    {
        var ct = context.CancellationToken;

        if (!await featureManager.IsEnabledAsync(ReminderFeature.Enabled))
        {
            logger.LogDebug("ReminderJob: feature disabled, skipping");
            await UpdateTriggerIntervalAsync(context, options.CurrentValue);
            return;
        }

        var opts = options.CurrentValue;
        var now = DateTime.UtcNow;

        var syncSince = now.Subtract(TimeSpan.FromHours(opts.ServiceStartTimeInHours));
        var syncCommand = new OkdeskSyncCommand(syncSince, now, 50);
        await sender.Send(syncCommand, ct);

        if (opts.BacklogTemplates.Count == 0)
        {
            logger.LogWarning("ReminderJob: no templates configured for Backlog");
        }

        if (opts.DevelopmentTemplates.Count == 0)
        {
            logger.LogWarning("ReminderJob: no templates configured for Development");
        }

        if (opts.VnedrenieTemplates.Count == 0)
        {
            logger.LogWarning("ReminderJob: no templates configured for Vnedrenie");
        }

        var issues = await dbContext.Issues
            .Active()
            .ApplyFilter(okdeskOptions.CurrentValue)
            .Include(i => i.Comments)
            .Where(i => i.Status == IssueStatus.Backlog
                || i.Status == IssueStatus.Development
                || i.Status == IssueStatus.Vnedrenie)
            .ToListAsync(ct);

        logger.LogDebug("ReminderJob: fetched {Count} candidate issues", issues.Count);

        foreach (var issue in issues)
        {
            try
            {
                var timeoutHours = issue.Status switch
                {
                    IssueStatus.Backlog => opts.BacklogIssueCommentTimeoutInHours,
                    IssueStatus.Development => opts.DevIssueCommentTimeoutInHours,
                    IssueStatus.Vnedrenie => opts.VnedrenieIssueCommentTimeoutInHours,
                    _ => 0
                };

                var lastCommentAt = issue.Comments.Count == 0
                    ? issue.CreatedAt
                    : issue.Comments.Max(c => c.CreatedAt);

                // Берём самую свежую из двух отметок: реальный комментарий из синхронизации
                // и собственное напоминание бота. LastReminderAt — устойчивый локальный маркер,
                // который не зависит от того, вернётся ли комментарий бота следующей синхронизацией.
                DateTime? lastActivity = (lastCommentAt, issue.LastReminderAt) switch
                {
                    (null, null) => null,
                    (null, var r) => r,
                    (var c, null) => c,
                    (var c, var r) => c > r ? c : r
                };

                if (lastActivity is null)
                {
                    continue;
                }

                if (now - lastActivity.Value < TimeSpan.FromHours(timeoutHours))
                {
                    continue;
                }

                var templates = issue.Status switch
                {
                    IssueStatus.Backlog => opts.BacklogTemplates,
                    IssueStatus.Development => opts.DevelopmentTemplates,
                    IssueStatus.Vnedrenie => opts.VnedrenieTemplates,
                    _ => (IReadOnlyList<string>)Array.Empty<string>()
                };

                if (templates.Count == 0)
                {
                    continue;
                }

                var content = templates[Random.Shared.Next(templates.Count)];

                var request = new PostIssueCommentRequest(issue.Id, content, issue.Assignee!.Id);
                await okdeskService.PostCommentAsync(request, ct);

                issue.MarkReminderSent();

                logger.LogInformation(
                    "ReminderJob: posted reminder comment to IssueId={IssueId} Status={Status}",
                    issue.Id, issue.Status);
            }
            catch (Exception ex)
            {
                logger.LogError(ex,
                    "ReminderJob: failed to post reminder for IssueId={IssueId} Status={Status}",
                    issue.Id, issue.Status);
            }
        }

        await dbContext.SaveChangesAsync(ct);

        await UpdateTriggerIntervalAsync(context, opts);
    }

    private static async Task UpdateTriggerIntervalAsync(IJobExecutionContext context, ReminderOptions opts)
    {
        var trigger = context.Trigger as ISimpleTrigger;
        if (trigger is null)
        {
            return;
        }

        var desiredIntervalSeconds = opts.ServiceStartTimeInHours * 3600;
        var currentIntervalSeconds = (int)trigger.RepeatInterval.TotalSeconds;
        if (currentIntervalSeconds != desiredIntervalSeconds)
        {
            await QuartzTriggerUpdater.UpdateIntervalSecondsAsync(context, desiredIntervalSeconds);
        }
    }
}
