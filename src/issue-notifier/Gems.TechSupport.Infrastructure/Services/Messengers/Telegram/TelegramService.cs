using Gems.TechSupport.Application.Abstractions.Messengers;
using Gems.TechSupport.Domain.Enums;
using Microsoft.Extensions.Options;
using Telegram.Bot;
using Telegram.Bot.Types.Enums;
using static Gems.TechSupport.Infrastructure.Services.Messengers.MessengerMethods;

namespace Gems.TechSupport.Infrastructure.Services.Messengers.Telegram;

public class TelegramService(ITelegramBotClient telegramClient, IOptionsMonitor<TelegramOptions> options) : IMessengerService
{
    private const int MAX_MESSAGE_LENGTH = 4096;
    private const string commentPlaceholder = "[comment]";
    private string _ellipsis = "...";
    public Task SendIssueNewCommentNotificationAsync(
        long issueId,
        long? assigneeId,
        string contactFullName,
        string commentContent,
        CancellationToken cancellationToken)
    {
        var telegramOptions = options.CurrentValue;

        if (telegramOptions.MaxCommentLength <= 0)
        {
            throw new InvalidOperationException("Invalid MaxCommentLength");
        }

        string assigneeUsername = "";

        if (assigneeId.HasValue &&
            telegramOptions.AssigneeUsername.TryGetValue(assigneeId.Value, out var username))
        {
            assigneeUsername = username;
        }

        commentContent = TelegramHtmlConfiguration.Sanitize(commentContent);

        var methodOptions = telegramOptions.Methods[IssueCommentCreated];

        var messageContent = methodOptions.Messagetemplate
            .Replace("[id]", issueId.ToString())
            .Replace("[contact]", contactFullName)
            .Replace("[assignee_username]", assigneeUsername);

        messageContent = ApplyComment(messageContent, commentContent, telegramOptions);

        return telegramClient.SendMessage(methodOptions.ChatId, messageContent,
                    ParseMode.Html, messageThreadId: methodOptions.ThreadId, cancellationToken: cancellationToken);
    }

    public Task SendIssuePriorityUpdatedNotificationAsync(
        long issueId,
        long? assigneeId,
        string contactFullName,
        IssuePriority priority,
        CancellationToken cancellationToken)
    {
        var telegramOptions = options.CurrentValue;

        string assigneeUsername = "";

        if (assigneeId.HasValue &&
            telegramOptions.AssigneeUsername.TryGetValue(assigneeId.Value, out var username))
        {
            assigneeUsername = username;
        }

        var methodOptions = telegramOptions.Methods[IssuePriorityUpdated];

        var messageContent = methodOptions.Messagetemplate
            .Replace("[id]", issueId.ToString())
            .Replace("[contact]", contactFullName)
            .Replace("[priority]", TranslatePriority(priority))
            .Replace("[assignee_username]", assigneeUsername);

        return telegramClient.SendMessage(methodOptions.ChatId, messageContent,
                    ParseMode.Html, messageThreadId: methodOptions.ThreadId, cancellationToken: cancellationToken);
    }

    public Task SendStaleIssueNotificationAsync(
        long issueId,
        long? assigneeId,
        string assigneeFullName,
        int hoursWithoutComments,
        CancellationToken cancellationToken)
    {
        var telegramOptions = options.CurrentValue;

        string assigneeUsername = "";

        if (assigneeId.HasValue &&
            telegramOptions.AssigneeUsername.TryGetValue(assigneeId.Value, out var username))
        {
            assigneeUsername = username;
        }

        var methodOptions = telegramOptions.Methods[StaleIssueNotification];

        var messageContent = methodOptions.Messagetemplate
            .Replace("[id]", issueId.ToString())
            .Replace("[assignee]", assigneeFullName)
            .Replace("[assignee_username]", assigneeUsername)
            .Replace("[hours]", hoursWithoutComments.ToString());

        return telegramClient.SendMessage(methodOptions.ChatId, messageContent,
                    ParseMode.Html, messageThreadId: methodOptions.ThreadId, cancellationToken: cancellationToken);
    }

    public Task SendFireStatusNotificationAsync(long issueId, long? assigneeId, string assigneeFullName, CancellationToken cancellationToken)
    {
        var telegramOptions = options.CurrentValue;

        string assigneeUsername = "";

        if (assigneeId.HasValue &&
            telegramOptions.AssigneeUsername.TryGetValue(assigneeId.Value, out var username))
        {
            assigneeUsername = username;
        }

        var methodOptions = telegramOptions.Methods[FireStatusNotification];

        var messageContent = methodOptions.Messagetemplate
            .Replace("[id]", issueId.ToString())
            .Replace("[assignee]", assigneeFullName)
            .Replace("[assignee_username]", assigneeUsername)
            .Replace("[team_leader_username]", telegramOptions.TeamLeaderUsername)
            .Replace("[team_manager_username]", telegramOptions.TeamManagerUsername);

        return telegramClient.SendMessage(methodOptions.ChatId, messageContent,
                    ParseMode.Html, messageThreadId: methodOptions.ThreadId, cancellationToken: cancellationToken);
    }

    private string TranslatePriority(IssuePriority priority)
    {
        return priority switch
        {
            IssuePriority.Low => "Низкий",
            IssuePriority.Normal => "Обычный",
            IssuePriority.High => "Высокий",
            IssuePriority.Highest => "Высший",
            _ => "Неизвестный"
        };
    }
    private string ApplyComment(string template, string comment, TelegramOptions telegramOptions)
    {
        int templateWithoutPlaceholderLength = template.Length - commentPlaceholder.Length;
        // maximum comment allowed by message limit
        int maxCommentByTemplate = MAX_MESSAGE_LENGTH - templateWithoutPlaceholderLength;
        if (maxCommentByTemplate <= 0)
        {
            throw new InvalidOperationException("Template content exceeds maximum message length.");
        }
        // maximum comment length
        int allowedCommentLength = Math.Min(telegramOptions.MaxCommentLength, maxCommentByTemplate);
        if (comment.Length > allowedCommentLength)
        {
            int cutLength = Math.Min(allowedCommentLength, maxCommentByTemplate - _ellipsis.Length);
            comment = comment.Substring(0, cutLength) + _ellipsis;
        }
        return template.Replace(commentPlaceholder, comment);
    }
}