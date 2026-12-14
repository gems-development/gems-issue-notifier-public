namespace Gems.TechSupport.Infrastructure.BackgroundJobs;

internal static class ReminderFeature
{
    internal const string Enabled = "ReminderEnabled";
}

internal sealed class ReminderOptions
{
    public required int ServiceStartTimeInHours { get; init; }
    public required int BacklogIssueCommentTimeoutInHours { get; init; }
    public required int DevIssueCommentTimeoutInHours { get; init; }
    public required int VnedrenieIssueCommentTimeoutInHours { get; init; }
    public required IReadOnlyList<string> BacklogTemplates { get; init; }
    public required IReadOnlyList<string> DevelopmentTemplates { get; init; }
    public required IReadOnlyList<string> VnedrenieTemplates { get; init; }
}
