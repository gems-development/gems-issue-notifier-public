using AsyncKeyedLock;
using Gems.TechSupport.Application.Abstractions.Data;
using Gems.TechSupport.Domain.Models;
using Gems.TechSupport.Domain.Shared.CQRS;
using Microsoft.EntityFrameworkCore;

namespace Gems.TechSupport.Application.Commands.Assignees;

internal sealed class AddAssigneesCommandHandler(IApplicationDbContext dbContext) : ICommandHandler<AddAssigneesCommand>
{
    private static readonly AsyncKeyedLocker<string> _asyncKeyedLocker = new();

    public async Task Handle(AddAssigneesCommand request, CancellationToken cancellationToken)
    {
        var assignees = request.Assignees;
        var assigneeIds = assignees
            .Select(x => x.Id)
            .ToList();

        var assigneesInDb = await dbContext.Assignees
            .AsNoTracking()
            .Where(x => assigneeIds.Contains(x.Id))
            .Select(x => x.Id)
            .ToListAsync(cancellationToken);

        var assigneeIdsToAddInDb = assigneeIds.Except(assigneesInDb).ToList();

        var assigneesToAddInDb = assignees.Where(x => assigneeIdsToAddInDb.Contains(x.Id)).ToList();

        foreach (var assignee in assigneesToAddInDb)
        {
            await HandleAssignee(assignee, cancellationToken);
        }
    }


    private async Task HandleAssignee(Assignee assignee, CancellationToken cancellationToken)
    {
        using (await _asyncKeyedLocker.LockAsync(assignee.Id.ToString(), cancellationToken))
        {
            var assigneeInDb = await dbContext.Assignees
                .FirstOrDefaultAsync(x => x.Id == assignee.Id, cancellationToken);

            if (assigneeInDb is not null)
            {
                return;
            }

            dbContext.Assignees.Add(assignee);
            await dbContext.SaveChangesAsync(cancellationToken);
        }
    }
}
