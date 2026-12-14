using Gems.TechSupport.Application.Abstractions.Data;
using Gems.TechSupport.Application.Abstractions.Okdesk;
using Gems.TechSupport.Application.Abstractions.Responses;
using Gems.TechSupport.Application.Commands.Assignees;
using Gems.TechSupport.Application.Commands.Companies;
using Gems.TechSupport.Application.Commands.Contacts;
using Gems.TechSupport.Application.Commands.Issues.AddIssues;
using Gems.TechSupport.Application.Responses.Webhooks;
using Gems.TechSupport.Application.Extensions;
using Gems.TechSupport.Domain.Models;
using Gems.TechSupport.Domain.Shared.CQRS;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace Gems.TechSupport.Application.Commands.Okdesk;

internal sealed class OkdeskWebhookProcessingCommandHandler(
    IOkdeskNotificationTemplatesProvider provider,
    IApplicationDbContext dbContext,
    ISender sender,
    IResponseToDomainMapper mapper,
    ILogger<OkdeskWebhookProcessingCommandHandler> logger)
    : ICommandHandler<OkdeskWebhookProcessingCommand>
{
    public async Task Handle(OkdeskWebhookProcessingCommand request, CancellationToken cancellationToken)
    {
        var issue = request.Issue;
        var webhookEvent = request.WebhookEvent;

        try
        {
            switch (webhookEvent)
            {
                case PriorityUpdatedWebhookEvent priorityEvent:
                    await HandlePriorityUpdate(issue, priorityEvent, cancellationToken);
                    break;
                case StatusUpdatedWebhookEvent statusEvent:
                    await HandleStatusUpdate(issue, statusEvent, cancellationToken);
                    break;
                case ProblemUpdatedWebhookEvent problemEvent:
                    await HandleProblemUpdate(issue, problemEvent, cancellationToken);
                    break;
                case TypeUpdatedWebhookEvent typeEvent:
                    await HandleTypeUpdate(issue, typeEvent, cancellationToken);
                    break;
                case IssueDeletedWebhookEvent deletedEvent:
                    await HandleIssueDeleted(issue, deletedEvent, cancellationToken);
                    break;

                default:
                    logger.LogWarning("Unhandled event type: {EventType}", webhookEvent.GetType().Name);
                    break;
            }
        }
        catch (Exception e)
        {
            logger.LogError(
                    e,
                    "Error Okdesk Webhook process. Issueid:{Issueid}, EventType={EventType}",
                    issue.Id,
                    webhookEvent.GetType().Name);
            throw;
        }
    }

    private async Task<Issue?> GetIssueFromDb(Issue issue, CancellationToken cancellationToken)
    {
        var issueInDb = await dbContext.Issues
            .Include(x => x.Assignee)
            .Include(x => x.Company)
            .Include(x => x.Contact)
            .FirstOrDefaultAsync(x => x.Id == issue.Id, cancellationToken);
        return issueInDb;
    }

    private async Task HandlePriorityUpdate(
        Issue issue,
        PriorityUpdatedWebhookEvent priorityUpdatedEvent,
        CancellationToken cancellationToken)
    {
        var issueInDb = await GetIssueFromDb(issue, cancellationToken);

        if (issueInDb is null)
        {
            var issueToAddInDb = Issue.CreateNew(
            id: issue.Id,
            title: issue.Title,
            description: issue.Description,
            priority: mapper.ToDomain(priorityUpdatedEvent.OldPriority),
            status: issue.Status,
            type: issue.Type,
            createdAt: issue.CreatedAt,
            updatedAt: issue.UpdatedAt,
            deadlineAt: issue.DeadlineAt,
            completedAt: issue.CompletedAt,
            company: issue.Company,
            contact: issue.Contact,
            assignee: issue.Assignee
          );

            await CreateNewIssue(issueToAddInDb, cancellationToken);

            issueInDb = issueToAddInDb;
        }
        else await SyncReferenceEntities(new[] { issue }, cancellationToken);

        var authorType = priorityUpdatedEvent.Author.Type;
        issueInDb.UpdatePriority(issue, authorType);

        await dbContext.SaveChangesAsync(cancellationToken);
    }

    private async Task HandleStatusUpdate(
     Issue issue,
     StatusUpdatedWebhookEvent statusUpdatedEvent,
     CancellationToken cancellationToken)
    {
        var issueInDb = await GetIssueFromDb(issue, cancellationToken);

        if (issueInDb is null)
        {
            var issueToAddInDb = Issue.CreateNew(
            id: issue.Id,
            title: issue.Title,
            description: issue.Description,
            priority: issue.Priority,
            status: mapper.ToDomain(statusUpdatedEvent.OldStatus),
            type: issue.Type,
            createdAt: issue.CreatedAt,
            updatedAt: issue.UpdatedAt,
            deadlineAt: issue.DeadlineAt,
            completedAt: issue.CompletedAt,
            company: issue.Company,
            contact: issue.Contact,
            assignee: issue.Assignee
          );

            await CreateNewIssue(issueToAddInDb, cancellationToken);

            issueInDb = issueToAddInDb;
        }
        else await SyncReferenceEntities(new[] { issue }, cancellationToken);



        issueInDb.UpdateStatus(issue);

        await dbContext.SaveChangesAsync(cancellationToken);
    }

    private async Task HandleProblemUpdate(
        Issue issue,
        ProblemUpdatedWebhookEvent problemEvent,
        CancellationToken cancellationToken)
    {
        var issueInDb = await GetIssueFromDb(issue, cancellationToken);

        if (issueInDb is null)
        {
            var issueToAddInDb = Issue.CreateNew(
            id: issue.Id,
            title: issue.Title,
            description: issue.Description,
            priority: issue.Priority,
            status: issue.Status,
            type: issue.Type,
            createdAt: issue.CreatedAt,
            updatedAt: issue.UpdatedAt,
            deadlineAt: issue.DeadlineAt,
            completedAt: issue.CompletedAt,
            company: issue.Company,
            contact: issue.Contact,
            assignee: issue.Assignee
          );
            await CreateNewIssue(issueToAddInDb, cancellationToken);

            issueInDb = issueToAddInDb;
        }
        else await SyncReferenceEntities(new[] { issue }, cancellationToken);


        var problemParameters = problemEvent.Parameters.FirstOrDefault(x => x.Code!.Equals(Constants.AutoCloseProblemNames.CodeProblem));

        if (problemParameters != null && provider.GetProblemTemplate(problemParameters.NewProblem) != string.Empty)
        {
            issueInDb.UpdateProblem(issue, problemParameters.NewProblem);
        }
        else
        {
            return;
        }
        await dbContext.SaveChangesAsync(cancellationToken);
    }
    private async Task HandleTypeUpdate(
    Issue issue,
    TypeUpdatedWebhookEvent typeUpdatedEvent,
    CancellationToken cancellationToken)
    {
        var issueInDb = await GetIssueFromDb(issue, cancellationToken);

        if (issueInDb is null)
        {
            var issueToAddInDb = Issue.CreateNew(
            id: issue.Id,
            title: issue.Title,
            description: issue.Description,
            priority: issue.Priority,
            status: issue.Status,
            type: mapper.ToDomain(typeUpdatedEvent.OldType),
            createdAt: issue.CreatedAt,
            updatedAt: issue.UpdatedAt,
            deadlineAt: issue.DeadlineAt,
            completedAt: issue.CompletedAt,
            company: issue.Company,
            contact: issue.Contact,
            assignee: issue.Assignee
          );
            await CreateNewIssue(issueToAddInDb, cancellationToken);

            issueInDb = issueToAddInDb;
        }
        else await SyncReferenceEntities(new[] { issue }, cancellationToken);


        var newType = mapper.ToDomain(typeUpdatedEvent.NewType);

        issueInDb.UpdateType(newType);

        await dbContext.SaveChangesAsync(cancellationToken);

    }

    private async Task HandleIssueDeleted(
        Issue issue,
        IssueDeletedWebhookEvent issueDeletedEvent,
        CancellationToken cancellationToken)
    {
        var issueInDb = await GetIssueFromDb(issue, cancellationToken);

        if (issueInDb is null)
        {
            return;
        }
        issueInDb.MarkAsDeleted();

        await dbContext.SaveChangesAsync(cancellationToken);
    }
    private async Task CreateNewIssue(Issue issueToAddInDb, CancellationToken cancellationToken)
    {
        var issuesToAddInDb = new List<Issue> { issueToAddInDb };
        var addIssuesCommand = new AddIssuesCommand(issuesToAddInDb);
        await sender.Send(addIssuesCommand, cancellationToken);
    }

    private async Task SyncReferenceEntities(IReadOnlyCollection<Issue> issues, CancellationToken cancellationToken)
    {
        var assignees = issues.Select(x => x.Assignee).OfType<Assignee>().DistinctBy(x => x.Id).ToList();
        var companies = issues.Select(x => x.Company).OfType<Company>().DistinctBy(x => x.Id).ToList();
        var contacts = issues.Select(x => x.Contact).OfType<Contact>().DistinctBy(x => x.Id).ToList();

        var addAssigneesCommand = new AddAssigneesCommand(assignees);
        var addCompaniesCommand = new AddCompaniesCommand(companies);
        var addContactsCommand = new AddContactsCommand(contacts);

        await sender.Send(addAssigneesCommand, cancellationToken);
        await sender.Send(addContactsCommand, cancellationToken);

        await issues.LoadReferenceEntities(dbContext, cancellationToken);

        foreach (var issue in issues)
        {
            if (issue.Company is not null && issue.Contact is not null)
            {
                issue.Company.Contact = issue.Contact;
            }
        }
        await sender.Send(addCompaniesCommand, cancellationToken);
    }
}
