using Gems.TechSupport.Application.Abstractions.Data;
using Gems.TechSupport.Application.Abstractions.Okdesk;
using Gems.TechSupport.Application.Commands.Assignees;
using Gems.TechSupport.Application.Commands.Contacts;
using Gems.TechSupport.Application.Requests;
using Gems.TechSupport.Domain.Models;
using Gems.TechSupport.Domain.Shared.CQRS;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace Gems.TechSupport.Application.Commands.Issues.AddComments;

internal sealed class AddIssueCommentsCommandHandler(
        IApplicationDbContext dbContext,
        IOkdeskService okdeskService,
        ISender sender,
        ILogger<AddIssueCommentsCommandHandler> logger)
    : ICommandHandler<AddIssueCommentsCommand>
{
    public async Task Handle(AddIssueCommentsCommand request, CancellationToken cancellationToken)
    {
        var incomingIssue = request.Issue;

        if (incomingIssue.Contact is null || incomingIssue.Company is null || incomingIssue.Assignee is null)
        {
            try
            {
                var currentIssue = await okdeskService.GetIssueDetailsByIdAsync(
                    new GetIssueDetailsByIdRequest(incomingIssue.Id), 
                    cancellationToken
                );
                await UpdateIssueByIncomingData(incomingIssue, currentIssue, cancellationToken);

            }
            catch (Exception e)
            {
                logger.LogError(e, "Ошибка при загрузке деталей для заявки {Id}", incomingIssue.Id);
            }
        }

        await SyncCommentsAsync(incomingIssue, cancellationToken);
    }

    private async Task UpdateIssueByIncomingData(Issue targetIssue, Issue? detailsIssue, CancellationToken cancellationToken)
    {
        targetIssue.Contact = detailsIssue?.Contact is not null
            ? await GetContact(detailsIssue.Contact.Id, cancellationToken) ?? detailsIssue.Contact 
            : null;

        targetIssue.Company = detailsIssue?.Company is not null 
            ? await GetCompany(detailsIssue.Company.Id, cancellationToken) ?? detailsIssue.Company
            : null;

        targetIssue.Assignee = detailsIssue?.Assignee is not null
            ? await GetAssignee(detailsIssue.Assignee.Id, cancellationToken) ?? detailsIssue.Assignee
            : null;
    }
    private ValueTask<Contact?> GetContact(long id , CancellationToken cancellationToken) 
        => dbContext.Contacts.FindAsync([ id], cancellationToken);
    private ValueTask<Company?> GetCompany(long id , CancellationToken cancellationToken) 
        => dbContext.Companies.FindAsync([ id], cancellationToken);
    private ValueTask<Assignee?> GetAssignee(long id , CancellationToken cancellationToken) 
        => dbContext.Assignees.FindAsync([ id], cancellationToken);

    private async Task SyncCommentsAsync(Issue incomingIssue, CancellationToken cancellationToken)
    {
        var request = new GetIssueCommentsRequest(incomingIssue.Id);
        var comments = (await okdeskService.GetIssueCommentsAsync(request, cancellationToken)).ToList();

        var contactsInDb = await LoadContactsAsync(comments, cancellationToken);
        var assigneesInDb = await LoadAssigneesAsync(comments, cancellationToken);

        foreach (var comment in comments)
        {
            if (TryResolveAuthor(comment, contactsInDb, assigneesInDb))
            {
                incomingIssue.AddOrUpdateComment(comment);
            }
        }
    }

    private async Task<Dictionary<long, Contact>> LoadContactsAsync(
    IEnumerable<Comment> comments,
    CancellationToken cancellationToken)
    {
        var contacts = comments
            .Select(c => c.Contact)
            .OfType<Contact>()
            .DistinctBy(c => c.Id)
            .ToList();

        if (contacts.Count == 0)
        {
            return [];
        }

        await EnsureContactsExistAsync(contacts, cancellationToken);

        var contactIds = contacts.Select(c => c.Id).ToList();
        return await dbContext.Contacts
            .Where(c => contactIds.Contains(c.Id))
            .ToDictionaryAsync(c => c.Id, cancellationToken);
    }

    private async Task<Dictionary<long, Assignee>> LoadAssigneesAsync(
        IEnumerable<Comment> comments,
        CancellationToken cancellationToken)
    {
        var assignees = comments
            .Select(c => c.Assignee)
            .OfType<Assignee>()
            .DistinctBy(a => a.Id)
            .ToList();

        if (assignees.Count == 0)
        {
            return [];
        }

        await EnsureAssigneesExistAsync(assignees, cancellationToken);

        var assigneeIds = assignees.Select(a => a.Id).ToList();
        return await dbContext.Assignees
            .Where(a => assigneeIds.Contains(a.Id))
            .ToDictionaryAsync(a => a.Id, cancellationToken);
    }

    private bool TryResolveAuthor(
        Comment comment,
        Dictionary<long, Contact> contactsInDb,
        Dictionary<long, Assignee> assigneesInDb)
    {
        if (comment.Contact is { } contact)
        {
            if (contactsInDb.TryGetValue(contact.Id, out var dbContact))
            {
                comment.Contact = dbContact;
                return true;
            }
            return false;
        }

        if (comment.Assignee is { } assignee)
        {
            if (assigneesInDb.TryGetValue(assignee.Id, out var dbAssignee))
            {
                comment.Assignee = dbAssignee;
                return true;
            }
            return false;
        }

        logger.LogDebug("Comment {CommentId} has no author", comment.Id);
        return false;
    }

    private async Task EnsureContactsExistAsync(List<Contact> contactsFromComments, CancellationToken cancellationToken)
    {
        var contactIds = contactsFromComments.Select(c => c.Id).ToList();

        var existingContactId = await dbContext.Contacts
            .Where(c => contactIds.Contains(c.Id))
            .Select(c => c.Id)
            .ToListAsync(cancellationToken);

        var contactsToAdd = contactsFromComments
            .Where(c => !existingContactId.Contains(c.Id))
            .ToList();

        if (contactsToAdd.Count > 0)
        {
            await sender.Send(new AddContactsCommand(contactsToAdd), cancellationToken);
        }
    }

    private async Task EnsureAssigneesExistAsync(List<Assignee> assigneesFromComments, CancellationToken cancellationToken)
    {
        var assigneeIds = assigneesFromComments.Select(c => c.Id).ToList();

        var existingAssigneeId = await dbContext.Assignees
            .Where(c => assigneeIds.Contains(c.Id))
            .Select(c => c.Id)
            .ToListAsync(cancellationToken);

        var assigneesToAdd = assigneesFromComments
            .Where(c => !existingAssigneeId.Contains(c.Id))
            .ToList();

        if (assigneesToAdd.Count > 0)
        {
            await sender.Send(new AddAssigneesCommand(assigneesToAdd), cancellationToken);
        }
    }
}
