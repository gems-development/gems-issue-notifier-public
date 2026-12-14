using Gems.TechSupport.Application.Commands.Okdesk;
using Gems.TechSupport.Application.Abstractions.Responses;
using Gems.TechSupport.Application.Responses.Webhooks;
using Gems.TechSupport.EndpointsSettings;
using MediatR;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.Options;
using Gems.TechSupport.Infrastructure.Services.Okdesk;
using Gems.TechSupport.Domain.Models;

namespace Gems.TechSupport.Features.Webhooks;

public sealed class OkdeskWebhooks(IResponseToDomainMapper mapper) : IEndpoint
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        app.MapPost("/webhooks",
            async ([FromBody] WebhookPayload webhookPayload,
                    [FromServices] ISender sender,
                    [FromServices] IOptionsMonitor<OkdeskOptions> options,
                    CancellationToken cancellationToken) =>
        {
            var issue = mapper.ToDomainExisting(webhookPayload.IssueData);
            var filter = options.CurrentValue;

            if (!IsAllowed(issue, filter))
            {
                return Results.Accepted();
            }

            var processWebhookCommand = new OkdeskWebhookProcessingCommand(issue, webhookPayload.WebhookEvent);
            await sender.Send(processWebhookCommand, cancellationToken);

            return Results.Accepted();
        });
    }
    private static bool IsAllowed(Issue issue, OkdeskOptions filter)
    {
        if (filter.FilterByCompanyIds?.Any() is true)
        {
            if (issue.Company?.Id is long companyId)
            {
                if (!filter.FilterByCompanyIds.Contains(companyId.ToString()))
                {
                    return false;
                }
            }
            else return false;
        }
        if (filter.FilterByContactIds?.Any() is true)
        {
            if (issue.Contact?.Id is long contactId)
            {
                if (!filter.FilterByContactIds.Contains(contactId.ToString()))
                {
                    return false;
                }
            }
            else return false;
        }
        if (filter.FilterByAssigneeIds?.Any() is true)
        {
            if (issue.Assignee?.Id is long assigneeId)
            {
                if (!filter.FilterByAssigneeIds.Contains(assigneeId.ToString()))
                {
                    return false;
                }
            }
            else return false;
        }
        if (issue.Status is not null && filter.FilterByStatuses?.Any() is true)
        {
            var statusName = issue.Status.Value.ToString();
            var allowed = filter.FilterByStatuses.Any(s => string.Equals(s, statusName, StringComparison.OrdinalIgnoreCase));
            if (!allowed) return false;
        }
        return true;
    }
}