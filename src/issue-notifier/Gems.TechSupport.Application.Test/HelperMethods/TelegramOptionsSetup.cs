using Gems.TechSupport.Infrastructure.Services.Messengers.Telegram;
using Microsoft.Extensions.Options;
using Moq;
using static Gems.TechSupport.Infrastructure.Services.Messengers.MessengerMethods;

namespace Gems.TechSupport.Application.Test.HelperMethods
{
    public static class TelegramOptionsSetup
    {
        public static TelegramOptions DefaultOptions(
            int? maxCommentLength = null,
            string? issueCommentCreatedMessageTemplate = null,
            string? issuePriorityUpdatedMessageTemplate = null,
            string? issueStaleNotificationMessageTemplate = null)
        {
            return new TelegramOptions
            {
                BotToken = "1",
                TeamLeaderUsername = "",
                TeamManagerUsername = "",
                MaxCommentLength = maxCommentLength ?? 4096,
                Methods = new Dictionary<string, TelegramMethodOptions>
                {
                    [IssueCommentCreated] = new TelegramMethodOptions
                    {
                        ChatId = "1",
                        ThreadId = 1,
                        Messagetemplate = issueCommentCreatedMessageTemplate
                            ?? "Issue [id] from [contact]:  [assignee_username] [comment]"
                    },
                    [IssuePriorityUpdated] = new TelegramMethodOptions
                    {
                        ChatId = "2",
                        ThreadId = 3,
                        Messagetemplate = issuePriorityUpdatedMessageTemplate
                            ?? "Issue [id] from [contact]: [assignee_username] [priority]"
                    },
                    [StaleIssueNotification] = new TelegramMethodOptions
                    {
                        ChatId = "3",
                        ThreadId = 3,
                        Messagetemplate = issueStaleNotificationMessageTemplate
                            ?? "Issue [id] from [assignee]:[assignee_username] [hours]"
                    }
                },
                AssigneeUsername = new Dictionary<long, string>
            {
                { 1, "@john" }
            }
            };
        }

        public static TelegramOptions NullThreadIdOptions()
        {
            return new TelegramOptions
            {
                BotToken = "1",
                TeamLeaderUsername = "",
                TeamManagerUsername = "",
                MaxCommentLength = 4096,
                Methods = new Dictionary<string, TelegramMethodOptions>
                {
                    [IssueCommentCreated] = new TelegramMethodOptions
                    {
                        ChatId = "1",
                        ThreadId = null,
                        Messagetemplate = "Issue [id] from [contact]:  [assignee_username] [comment]"
                    },
                    [IssuePriorityUpdated] = new TelegramMethodOptions
                    {
                        ChatId = "2",
                        ThreadId = null,
                        Messagetemplate = "Issue [id] from [contact]: [assignee_username] [priority]"
                    },
                    [StaleIssueNotification] = new TelegramMethodOptions
                    {
                        ChatId = "3",
                        ThreadId = null,
                        Messagetemplate =  "Issue [id] from [assignee]:[assignee_username] [hours]"
                    }
                },
                AssigneeUsername = new Dictionary<long, string>
            {
                { 1, "@john" }
            }
            };
        }


        public static Mock<IOptionsMonitor<TelegramOptions>> CreateOptionsMonitor(TelegramOptions options)
        {
            var mock = new Mock<IOptionsMonitor<TelegramOptions>>();
            mock.Setup(x => x.CurrentValue).Returns(options);
            return mock;
        }
    }
}
