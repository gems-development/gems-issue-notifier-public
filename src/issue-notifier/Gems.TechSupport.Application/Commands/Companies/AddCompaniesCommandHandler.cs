using AsyncKeyedLock;
using Gems.TechSupport.Application.Abstractions.Data;
using Gems.TechSupport.Domain.Models;
using Gems.TechSupport.Domain.Shared.CQRS;
using Microsoft.EntityFrameworkCore;

namespace Gems.TechSupport.Application.Commands.Companies;

internal sealed class AddCompaniesCommandHandler(IApplicationDbContext dbContext) : ICommandHandler<AddCompaniesCommand>
{
    private static readonly AsyncKeyedLocker<string> _asyncKeyedLocker = new();

    public async Task Handle(AddCompaniesCommand request, CancellationToken cancellationToken)
    {
        var companies = request.Companies;
        var companyIds = companies
            .Select(x => x.Id)
            .ToList();

        var companiesInDb = await dbContext.Companies
            .AsNoTracking()
            .Where(x => companyIds.Contains(x.Id))
            .Select(x => x.Id)
            .ToListAsync(cancellationToken);

        var companyIdsToAddInDb = companyIds.Except(companiesInDb).ToList();

        var companiesToAddInDb = companies.Where(x => companyIdsToAddInDb.Contains(x.Id)).ToList();


        foreach (var company in companiesToAddInDb)
        {
            await HandleCompany(company, cancellationToken);
        }
    }

    private async Task HandleCompany(Company company, CancellationToken cancellationToken)
    {
        using (await _asyncKeyedLocker.LockAsync(company.Id.ToString(), cancellationToken))
        {
            var companyInDb = await dbContext.Companies
                .FirstOrDefaultAsync(x => x.Id == company.Id, cancellationToken);

            if (companyInDb is not null)
            {
                return;
            }

            dbContext.Companies.Add(company);
            await dbContext.SaveChangesAsync(cancellationToken);
        }
    }
}
