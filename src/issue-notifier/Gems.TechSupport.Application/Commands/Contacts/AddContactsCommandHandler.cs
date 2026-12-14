using AsyncKeyedLock;
using Gems.TechSupport.Application.Abstractions.Data;
using Gems.TechSupport.Domain.Models;
using Gems.TechSupport.Domain.Shared.CQRS;
using Microsoft.EntityFrameworkCore;

namespace Gems.TechSupport.Application.Commands.Contacts;

internal sealed class AddContactsCommandHandler(IApplicationDbContext dbContext) : ICommandHandler<AddContactsCommand>
{
    private static readonly AsyncKeyedLocker<string> _asyncKeyedLocker = new();

    public async Task Handle(AddContactsCommand request, CancellationToken cancellationToken)
    {
        var contacts = request.Contacts;
        var contactIds = contacts
            .Select(x => x.Id)
            .ToList();

        var contactIdsInDb = await dbContext.Contacts
            .AsNoTracking()
            .Where(x => contactIds.Contains(x.Id))
            .Select(x => x.Id)
            .ToListAsync(cancellationToken);

        var contactIdsToAddInDb = contactIds.Except(contactIdsInDb).ToList();

        var contactsToAddInDb = contacts.Where(x => contactIdsToAddInDb.Contains(x.Id)).ToList();

        foreach (var contact in contactsToAddInDb)
        {
            await HandleContact(contact, cancellationToken);
        }
    }


       private async Task HandleContact(Contact contact, CancellationToken cancellationToken)
        {
            using (await _asyncKeyedLocker.LockAsync(contact.Id.ToString(), cancellationToken))
            {
                var contactInDb = await dbContext.Contacts
                    .FirstOrDefaultAsync(x => x.Id == contact.Id, cancellationToken);

                if (contactInDb is not null)
                {
                    return;
                }

                dbContext.Contacts.Add(contact);
                await dbContext.SaveChangesAsync(cancellationToken);
            }
        }
}
