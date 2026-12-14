namespace Gems.TechSupport.Infrastructure.Services.Messengers.Fluxer;

public class FluxerOptions
{
    public required string BotToken { get; init; } = String.Empty;
    public required string ApiLink { get; init; }
    public required string GatewayLink { get; init; }
    public required string? TeamLeaderUsername { get; init; }
    public required string? TeamManagerUsername { get; init; } 
    public required Dictionary<string, FluxerMethodOptions> Methods { get; init; }
    public required Dictionary<long, string> AssigneeUsername { get; init; } = new();
    public required int MaxCommentLength { get; init; }
}

public class FluxerMethodOptions
{
    public required ulong ChannelId { get; init; }
    public required string Messagetemplate { get; init; } = String.Empty;

}