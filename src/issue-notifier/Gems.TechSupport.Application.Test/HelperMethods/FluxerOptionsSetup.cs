using Gems.TechSupport.Infrastructure.Services.Messengers.Fluxer;
using Microsoft.Extensions.Options;
using Moq;
using static Gems.TechSupport.Infrastructure.Services.Messengers.MessengerMethods;

public static class FluxerOptionsSetup
{
    public static FluxerOptions DefaultOptions(
        int? maxCommentLength = null, 
        string? issueCommentCreatedMessageTemplate = null,
        string? issuePriorityUpdatedMessageTemplate = null,
        string? issueStaleNotificationMessageTemplate = null)
    {
        return new FluxerOptions
        {
            BotToken = "1",
            ApiLink = "",
            GatewayLink = "",
            TeamLeaderUsername = "",
            TeamManagerUsername = "",
            MaxCommentLength = maxCommentLength ?? 4096,
            Methods = new Dictionary<string, FluxerMethodOptions>
            {
                [IssueCommentCreated] = new FluxerMethodOptions
                {
                    ChannelId = 1,
                    Messagetemplate = issueCommentCreatedMessageTemplate
                        ?? "Issue [id] from [contact]: [assignee_username] [comment]"
                },
                [IssuePriorityUpdated] = new FluxerMethodOptions
                {
                    ChannelId = 2,
                    Messagetemplate = issuePriorityUpdatedMessageTemplate
                            ?? "Issue [id] from [contact]: [assignee_username] [priority]"
                },
                [StaleIssueNotification] = new FluxerMethodOptions
                {
                    ChannelId = 3,
                    Messagetemplate = issueStaleNotificationMessageTemplate
                            ?? "Issue [id] from [assignee]: [assignee_username] [hours]"
                }
            },
            AssigneeUsername = new Dictionary<long, string>
        {
            { 1, "<@1>" }
        }
        };
    }

    public static Mock<IOptionsMonitor<FluxerOptions>> CreateOptionsMonitor(FluxerOptions options)
    {
        var mock = new Mock<IOptionsMonitor<FluxerOptions>>();
        mock.Setup(x => x.CurrentValue).Returns(options);
        return mock;
    }
}