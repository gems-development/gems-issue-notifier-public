using Gems.TechSupport.Domain.Enums;
using Gems.TechSupport.Application.Abstractions.Messengers;
using Microsoft.Extensions.Options;
using static Gems.TechSupport.Infrastructure.Services.Messengers.MessengerMethods;

namespace Gems.TechSupport.Infrastructure.Services.Messengers.Fluxer;

public class FluxerService(IFluxerClientProvider fluxerClientProvider, IOptionsMonitor<FluxerOptions> options) : IMessengerService
{
    private const int MAX_MESSAGE_LENGTH = 2000;
    private const string commentPlaceholder = "[comment]";
    private string ellipsis = "...";

    public Task SendIssueNewCommentNotificationAsync(
        long issueId, 
        long? assigneeId, 
        string contactFullName, 
        string commentContent, 
        CancellationToken cancellationToken)
    {
        var fluxerOptions = options.CurrentValue;

        if (fluxerOptions.MaxCommentLength <= 0)
        {
            throw new InvalidOperationException("Invalid MaxCommentLength");
        }

        string assigneeUsername = "";

        if (assigneeId.HasValue &&
            fluxerOptions.AssigneeUsername.TryGetValue(assigneeId.Value, out var username))
        {
            assigneeUsername = username;
        }

        commentContent = FluxerMarkdownConfiguration.Sanitize(commentContent);

        var methodOptions = fluxerOptions.Methods[IssueCommentCreated];

        var messageContent = methodOptions.Messagetemplate
            .Replace("[id]", issueId.ToString())
            .Replace("[contact]", contactFullName)
            .Replace("[assignee_username]", assigneeUsername);

        messageContent = ApplyComment(messageContent, commentContent, fluxerOptions);

        return fluxerClientProvider.SendMessageAsync(methodOptions.ChannelId, messageContent);
    }

    public Task SendIssuePriorityUpdatedNotificationAsync(
        long issueId,
        long? assigneeId,
        string contactFullName,
        IssuePriority priority,
        CancellationToken cancellationToken)
    {
        var fluxerOptions = options.CurrentValue;

        if (fluxerOptions.MaxCommentLength <= 0)
        {
            throw new InvalidOperationException("Invalid MaxCommentLength");
        }

        string assigneeUsername = "";

        if (assigneeId.HasValue &&
            fluxerOptions.AssigneeUsername.TryGetValue(assigneeId.Value, out var username))
        {
            assigneeUsername = username;
        }

        var methodOptions = fluxerOptions.Methods[IssuePriorityUpdated];

        var messageContent = methodOptions.Messagetemplate
            .Replace("[id]", issueId.ToString())
            .Replace("[contact]", contactFullName)
            .Replace("[priority]", TranslatePriority(priority))
            .Replace("[assignee_username]", assigneeUsername);

            return fluxerClientProvider.SendMessageAsync(methodOptions.ChannelId, messageContent);
    }

    public Task SendStaleIssueNotificationAsync(
        long issueId,
        long? assigneeId,
        string assigneeFullName,
        int hoursWithoutComments,
        CancellationToken cancellationToken)
    {
        var fluxerOptions = options.CurrentValue;

        string assigneeUsername = "";

        if (assigneeId.HasValue &&
            fluxerOptions.AssigneeUsername.TryGetValue(assigneeId.Value, out var username))
        {
            assigneeUsername = username;
        }

        var methodOptions = fluxerOptions.Methods[StaleIssueNotification];

        var messageContent = methodOptions.Messagetemplate
            .Replace("[id]", issueId.ToString())
            .Replace("[assignee]", assigneeFullName)
            .Replace("[assignee_username]", assigneeUsername)
            .Replace("[hours]", hoursWithoutComments.ToString());

        return fluxerClientProvider.SendMessageAsync(methodOptions.ChannelId, messageContent);
    }

    public Task SendFireStatusNotificationAsync(long issueId, long? assigneeId, string assigneeFullName, CancellationToken cancellationToken)
    {
        var fluxerOptions = options.CurrentValue;

        string assigneeUsername = "";

        if (assigneeId.HasValue &&
            fluxerOptions.AssigneeUsername.TryGetValue(assigneeId.Value, out var username))
        {
            assigneeUsername = username;
        }

        var methodOptions = fluxerOptions.Methods[FireStatusNotification];

        var messageContent = methodOptions.Messagetemplate
            .Replace("[id]", issueId.ToString())
            .Replace("[assignee]", assigneeFullName)
            .Replace("[assignee_username]", assigneeUsername)
            .Replace("[team_leader_username]", fluxerOptions.TeamLeaderUsername)
            .Replace("[team_manager_username]", fluxerOptions.TeamManagerUsername);

        return fluxerClientProvider.SendMessageAsync(methodOptions.ChannelId, messageContent);
    }

    private string TranslatePriority(IssuePriority priority)
    {
        return priority switch
        {
            IssuePriority.Low => "Низкий",
            IssuePriority.Normal => "Обычный",
            IssuePriority.High => "Высокий",
            IssuePriority.Highest => "Наивысший",
            _ => "Неизвестный"
        };
    }

    private string ApplyComment(string template, string comment, FluxerOptions fluxerOptions)
    {
        int templateWithoutPlaceholderLength = template.Length - commentPlaceholder.Length;
        int maxCommentByTemplate = MAX_MESSAGE_LENGTH - templateWithoutPlaceholderLength;

        if (maxCommentByTemplate <= 0)
        {
            throw new InvalidOperationException("Template content exceeds maximum message length.");
        }

        int allowedCommentLength = Math.Min(fluxerOptions.MaxCommentLength, maxCommentByTemplate);

        if (comment.Length > allowedCommentLength)
        {
            int cutLength = Math.Min(allowedCommentLength, maxCommentByTemplate - ellipsis.Length);
            comment = comment.Substring(0, cutLength) + ellipsis;
        }

        return template.Replace(commentPlaceholder, comment);
    }
}
