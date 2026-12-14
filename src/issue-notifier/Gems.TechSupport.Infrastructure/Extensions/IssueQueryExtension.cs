using Gems.TechSupport.Domain.Enums;
using Gems.TechSupport.Domain.Models;
using Gems.TechSupport.Infrastructure.Services.Okdesk;
using Microsoft.Extensions.Options;

namespace Gems.TechSupport.Infrastructure.Extensions;

internal static class IssueQueryExtensions
{
    public static IQueryable<Issue> Active(this IQueryable<Issue> q) =>
        q.Where(i => i.Deleted != true
                  && i.Status != null
                  && i.Assignee != null
                  && i.Status != IssueStatus.Closed
                  && i.Status != IssueStatus.Completed);

    public static IQueryable<Issue> ApplyFilter(this IQueryable<Issue> q, OkdeskOptions options)
    {
        if (options.FilterByCompanyIds?.Any() is true)
        {
            var ids = ParseIds(options.FilterByCompanyIds);
            q = q.Where(i => i.Company != null && ids.Contains(i.Company.Id));
        }

        if (options.FilterByContactIds?.Any() is true)
        {
            var ids = ParseIds(options.FilterByContactIds);
            q = q.Where(i => i.Contact != null && ids.Contains(i.Contact.Id));
        }

        if (options.FilterByAssigneeIds?.Any() is true)
        {
            var ids = ParseIds(options.FilterByAssigneeIds);
            q = q.Where(i => i.Assignee != null && ids.Contains(i.Assignee.Id));
        }

        if (options.FilterByStatuses?.Any() is true)
        {
            var statuses = ParseStatuses(options.FilterByStatuses);
            q = q.Where(i => i.Status == null || statuses.Contains(i.Status.Value));
        }

        return q;
    }

    private static long[] ParseIds(IEnumerable<string> values) =>
        values.Select(v => long.TryParse(v, out var id) ? (long?)id : null)
              .Where(id => id != null)
              .Select(id => id!.Value)
              .ToArray();

    private static IssueStatus[] ParseStatuses(IEnumerable<string> values) =>
        values.Select(v => Enum.TryParse<IssueStatus>(v, true, out var s) ? (IssueStatus?)s : null)
              .Where(s => s != null)
              .Select(s => s!.Value)
              .ToArray();
}