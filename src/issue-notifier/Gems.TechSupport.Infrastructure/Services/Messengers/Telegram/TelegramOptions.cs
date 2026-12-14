namespace Gems.TechSupport.Infrastructure.Services.Messengers.Telegram;

public class TelegramOptions
{
    public const string ConfigurationSection = "Telegram";
    public required string BotToken { get; init; } = string.Empty;
    public required string? TeamLeaderUsername { get; init;  }
    public required string? TeamManagerUsername { get; init; }
    public required Dictionary<string, TelegramMethodOptions> Methods { get; init; }
    public required Dictionary<long, string> AssigneeUsername { get; init; } = new();
    public required int MaxCommentLength { get; init; }
}

public class TelegramMethodOptions
{
    public required string ChatId { get; init; } = string.Empty;
    public required int? ThreadId { get; init; }
    public required string Messagetemplate { get; init; } = string.Empty;

}