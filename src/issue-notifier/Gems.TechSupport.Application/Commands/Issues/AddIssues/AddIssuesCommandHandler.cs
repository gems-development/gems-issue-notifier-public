using AsyncKeyedLock;
using Gems.TechSupport.Application.Abstractions.Data;
using Gems.TechSupport.Application.Commands.Assignees;
using Gems.TechSupport.Application.Commands.Companies;
using Gems.TechSupport.Application.Commands.Contacts;
using Gems.TechSupport.Application.Commands.Issues.AddComments;
using Gems.TechSupport.Application.Extensions;
using Gems.TechSupport.Domain.Models;
using Gems.TechSupport.Domain.Shared.CQRS;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace Gems.TechSupport.Application.Commands.Issues.AddIssues;

internal sealed class AddIssueCommandHandler(IApplicationDbContext dbContext, ISender sender)
    : ICommandHandler<AddIssuesCommand>
{
    private static readonly AsyncKeyedLocker<string> _asyncKeyedLocker = new();
    public async Task Handle(AddIssuesCommand request, CancellationToken cancellationToken)
    {
        var issues = request.Issues;
        await issues.LoadReferenceEntities(dbContext, cancellationToken);

        foreach (var issue in issues)
        {
            await HandleIssue(issue, cancellationToken);
        }
    }

    private async Task HandleIssue(Issue issue, CancellationToken cancellationToken)
    {
        using (await _asyncKeyedLocker.LockAsync(issue.Id.ToString(), cancellationToken))
        {
            var issueInDb = await dbContext.Issues
                .FirstOrDefaultAsync(x => x.Id == issue.Id, cancellationToken);

            if (issueInDb is not null)
            {
                return;
            }

            var issues = new List<Issue> { issue };
            await SyncReferenceEntities(issues, cancellationToken);

            var addComments = new AddIssueCommentsCommand(issue);
            await sender.Send(addComments, cancellationToken);

            await SyncReferenceEntities(issues, cancellationToken);
            await issues.LoadReferenceEntities(dbContext, cancellationToken);

            dbContext.Issues.Add(issue);
            await dbContext.SaveChangesAsync(cancellationToken);
        }
    }

    private async Task SyncReferenceEntities(IReadOnlyCollection<Issue> issues, CancellationToken cancellationToken)
    {
        var assignees = issues.Select(x => x.Assignee).OfType<Assignee>().Distinct().ToList();
        var companies = issues.Select(x => x.Company).OfType<Company>().Distinct().ToList();
        var contacts = issues.Select(x => x.Contact).OfType<Contact>().Distinct().ToList();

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
