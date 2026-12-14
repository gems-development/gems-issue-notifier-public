using Gems.TechSupport.Application.Commands.Okdesk;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Text.RegularExpressions;

namespace Gems.TechSupport.Application.Responses.Models;

public record IssueResponse
{
    [JsonIgnore]
    private const string SkitPattern = @"\[SKIT\s*#(?<num>\d+)\]";

    public long Id { get; init; }
    [JsonPropertyName("created_at")]
    public DateTime? CreatedAt { get; init; }
    [JsonPropertyName("updated_at")]
    public DateTime? UpdatedAt { get; init; }
    [JsonPropertyName("deadline_at")]
    public DateTime? DeadlineAt { get; init; }
    [JsonPropertyName("completed_at")]
    public DateTime? CompletedAt { get; init; }
    public string? Title { get; init; }
    public string? Description { get; init; }
    public StatusResponse? Status { get; init; }
    public TypeResponse? Type { get; init; }
    public PriorityResponse? Priority { get; init; }
    public CompanyResponse? Company { get; init; }
    [JsonPropertyName("company_id")]
    public long? CompanyId { get; init; }
    public ContactResponse? Contact { get; init; }
    public AssigneeResponse? Assignee { get; init; }
    public ClientResponse? Client { get; init; }

    [JsonIgnore]
    public bool IsSkitType => Title is not null && Regex.Match(Title, SkitPattern).Success;

    [JsonInclude]
    private List<ParameterResponse>? Parameters { get; init; }

    [JsonIgnore]
    public bool? NotifyOff => Parameters?.FirstOrDefault(p => p.Code == Constants.NotifyOffNames.CodeNotifyOff)?.AsBool();
}

public class ParameterResponse
{
    [JsonPropertyName("code")]
    public required string? Code { get; init; }
    [JsonPropertyName("value")]
    public required JsonElement? Value { get; init; }

    public bool? AsBool() => Value?.ValueKind switch
    {
        JsonValueKind.True => true,
        JsonValueKind.False => false,
        JsonValueKind.String => bool.TryParse(Value.Value.GetString(), out var b) ? b : null,
        _ => null
    };
}



