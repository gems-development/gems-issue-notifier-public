using Gems.TechSupport.Infrastructure.Services.Okdesk;
using Microsoft.Extensions.Options;
using Quartz;

namespace Gems.TechSupport.Infrastructure.BackgroundJobs;

internal sealed class BackgroundJobsSetup(
    IOptionsMonitor<OkdeskOptions> okdeskOptionsMonitor,
    IOptionsMonitor<ProcessOutboxMessagesOptions> outboxOptionsMonitor,
    IOptionsMonitor<StaleIssueNotificationOptions> staleOptionsMonitor,
    IOptionsMonitor<ReminderOptions> reminderOptionsMonitor,
    IOptionsMonitor<FireStatusNotificationOptions> fireStatusOptionsMonitor)
    : IConfigureOptions<QuartzOptions>
{
    public void Configure(QuartzOptions options)
    {
        var okdeskOptions = okdeskOptionsMonitor.CurrentValue;

        var okdeskJobKey = new JobKey(nameof(OkdeskSyncJob));

        options
            .AddJob<OkdeskSyncJob>(jobKeyBuilder => jobKeyBuilder.WithIdentity(okdeskJobKey))
            .AddTrigger(t => t
                .ForJob(okdeskJobKey)
                .WithSimpleSchedule(
                    s => s.WithIntervalInMinutes(okdeskOptions.IssuesRequestIntervalInMinutes)
                    .RepeatForever()));

#if !DEBUG
        var domainEventOutboxOptions = outboxOptionsMonitor.CurrentValue;

        var domainEventOutboxJobKey = new JobKey(nameof(ProcessDomainEventOutboxMessagesJob));
        options
            .AddJob<ProcessDomainEventOutboxMessagesJob>(jobKeyBuilder => jobKeyBuilder.WithIdentity(domainEventOutboxJobKey))
            .AddTrigger(t => t.ForJob(domainEventOutboxJobKey).WithSimpleSchedule(
                s => s.WithIntervalInSeconds(domainEventOutboxOptions.DomainEventProcessIntervalInSeconds)
                .RepeatForever()));


        var issueCommentAggregatorOutboxOptions = outboxOptionsMonitor.CurrentValue;

        var issueCommentAggregatorOutboxJobKey = new JobKey(nameof(ProcessIssueCommentAggregatorOutboxMessagesJob));
        options
            .AddJob<ProcessIssueCommentAggregatorOutboxMessagesJob>(jobKeyBuilder => jobKeyBuilder.WithIdentity(issueCommentAggregatorOutboxJobKey))
            .AddTrigger(t => t.ForJob(issueCommentAggregatorOutboxJobKey).WithSimpleSchedule(
                s => s.WithIntervalInSeconds(issueCommentAggregatorOutboxOptions.CommentAggregatorProcessIntervalInSeconds)
                .RepeatForever()));

        var staleOptions = staleOptionsMonitor.CurrentValue;

        var staleJobKey = new JobKey(nameof(StaleIssueNotificationJob));
        options
            .AddJob<StaleIssueNotificationJob>(jobKeyBuilder => jobKeyBuilder.WithIdentity(staleJobKey))
            .AddTrigger(t => t.ForJob(staleJobKey).WithSimpleSchedule(
                s => s.WithIntervalInMinutes(staleOptions.CheckIntervalInMinutes)
                .RepeatForever()));

        var reminderOptions = reminderOptionsMonitor.CurrentValue;

        var reminderJobKey = new JobKey(nameof(ReminderJob));
        options
            .AddJob<ReminderJob>(jobKeyBuilder => jobKeyBuilder.WithIdentity(reminderJobKey))
            .AddTrigger(t => t
                .ForJob(reminderJobKey)
                .WithSimpleSchedule(s => s
                    .WithIntervalInHours(reminderOptions.ServiceStartTimeInHours)
                    .RepeatForever()));

        var fireStatusOptions = fireStatusOptionsMonitor.CurrentValue;

        var fireStatusJobKey = new JobKey(nameof(FireStatusNotificationJob));
        options
            .AddJob<FireStatusNotificationJob>(jobKeyBuilder => jobKeyBuilder.WithIdentity(fireStatusJobKey))
            .AddTrigger(t => t.ForJob(fireStatusJobKey).WithSimpleSchedule(
                s => s.WithIntervalInMinutes(fireStatusOptions.CheckIntervalInMinutes)
                .RepeatForever()));
        #endif
    }
}