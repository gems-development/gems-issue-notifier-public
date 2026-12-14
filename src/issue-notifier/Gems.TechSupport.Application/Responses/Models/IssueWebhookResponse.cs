using System.Text.Json;
using System.Text.Json.Serialization;
using System.Text.RegularExpressions;
using Gems.TechSupport.Application.Commands.Okdesk;

namespace Gems.TechSupport.Application.Responses.Models
{
    public record IssueWebhookResponse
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
        public ClientResponse? Client { get; init; }
        public AssigneeWebhookResponse? Assignee { get; init; }

        [JsonIgnore]
        public bool IsSkitType => Title is not null && Regex.Match(Title, SkitPattern).Success;
        
        [JsonInclude]
        private List<WebhookParameterResponse>? Parameters { get; init; }

        [JsonIgnore]
        public bool? NotifyOff => Parameters?.FirstOrDefault(p => p.Code == Constants.NotifyOffNames.CodeNotifyOff)?.AsBool();
    }

    public record StatusResponse(string Code);

    public record TypeResponse(string Code);

    public record PriorityResponse(string Code);

    public record ClientResponse
    {
        public CompanyResponse? Company { get; init; }
        public ContactWebhookResponse? Contact { get; init; }
    }
    public record AssigneeWebhookResponse
    {
        public  GroupWebhookResponse? Group { get; init; }
        public  EmployeeWebhookResponse? Employee { get; init; }
    }
    public record ContactWebhookResponse {
        [JsonPropertyName("first_name")]
        public string? FirstName { get; init; } = string.Empty;
        [JsonPropertyName("last_name")]
        public string? LastName { get; init; } = string.Empty;
        public string? Patronymic { get; init; } = string.Empty;
        public long Id { get; init; }
    }
    public record EmployeeWebhookResponse {
        [JsonPropertyName("first_name")]
        public string? FirstName { get; init; } = string.Empty;
        [JsonPropertyName("last_name")]
        public string? LastName { get; init; } = string.Empty;
        public string? Patronymic { get; init; } = string.Empty;
        public long? Id { get; init; }
    }
    public record GroupWebhookResponse(string? Name, long? Id);

    public class WebhookParameterResponse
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

}
