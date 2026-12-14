using Gems.TechSupport.Domain.Enums;
using Gems.TechSupport.Domain.Events;
using Gems.TechSupport.Domain.Primitives;
using System.ComponentModel.DataAnnotations.Schema;
using System.Text.RegularExpressions;

namespace Gems.TechSupport.Domain.Models;

public class Issue : AggregateRoot
{
    private readonly List<Comment> _comments = [];
    private const string SkitPattern = @"\[SKIT\s*#(?<num>\d+)\]";

    private Issue(
        long id,
        string? title,
        string? description,
        bool? notifyOff,
        IssuePriority? priority,
        IssueStatus? status,
        IssueType? type,
        DateTime? createdAt,
        DateTime? updatedAt,
        DateTime? deadlineAt,
        DateTime? completedAt,
        Company? company,
        Contact? contact,
        Assignee? assignee)
    {
        Id = id;
        Title = title;
        Description = description;
        NotifyOff = notifyOff;
        Priority = priority;
        Status = status;
        Type = type;
        CreatedAt = createdAt;
        UpdatedAt = updatedAt;
        DeadlineAt = deadlineAt;
        CompletedAt = completedAt;
        Company = company;
        Contact = contact;
        Assignee = assignee;
    }

    protected Issue()
    {
    }

    public string? Title { get; private set; }
    public string? Description { get; set; }
    [NotMapped]
    public bool? NotifyOff { get; private set; }
    public IssuePriority? Priority { get; private set; }
    public IssueStatus? Status { get; private set; }
    public IssueType? Type { get; private set; }
    public DateTime? CreatedAt { get; private set; }
    public DateTime? UpdatedAt { get; private set; }
    public DateTime? DeadlineAt { get; private set; }
    public DateTime? CompletedAt { get; private set; }
    public IReadOnlyList<Comment> Comments => _comments.AsReadOnly();
    public Company? Company { get; set; }
    public Contact? Contact { get; set; }
    public Assignee? Assignee { get; set; }
    public bool Deleted { get; private set; } = false;
    public DateTime? StaleNotifiedAt { get; private set; }
    public DateTime? LastReminderAt { get; private set; }
    public DateTime? FireStatusNotifiedAt { get; private set; }


    public bool IsSkitType => Title is not null && Regex.Match(Title, SkitPattern).Success;

    public void MarkAsDeleted() => Deleted = true;

    public void MarkAsStaleNotified(int hours) {
        StaleNotifiedAt = DateTime.UtcNow;
        if (Assignee is not null)
        {
            AddDomainEvent(new StaleIssueNotificationEvent(
                    Id, Assignee.Id, Assignee.FullName, hours));
        }
    }

    public void MarkReminderSent() => LastReminderAt = DateTime.UtcNow;
    public void MarkAsFireStatusNotified() {
        FireStatusNotifiedAt = DateTime.UtcNow;
        if (Assignee is not null)
        {
            AddDomainEvent(new FireStatusNotificationEvent(Id, Assignee.Id, Assignee.FullName));
        }
    }


    /// <summary>
    /// Recreates an existing issue from the Okdesk API without triggering creation events.
    /// This method should be used to add new issues that were created outside the specified time interval,
    /// for which the issue list is requested.
    /// Does not generate domain events for notifications about creation as this represents an existing entity.
    /// </summary>
    public static Issue CreateExisting(
        long id,
        string? title = null,
        string? description = null,
        bool? notifyOff=null,
        IssuePriority? priority = null,
        IssueStatus? status = null,
        IssueType? type = null,
        DateTime? createdAt = null,
        DateTime? updatedAt = null,
        DateTime? deadlineAt = null,
        DateTime? completedAt = null,
        Company? company = null,
        Contact? contact = null,
        Assignee? assignee = null,
        List<Comment>? comments = null)
    {
        return Create(id, false, title, description, notifyOff, priority, status, type, createdAt, updatedAt,
            deadlineAt, completedAt, company, contact, assignee, comments);
    }

    /// <summary>
    /// Creates a new issue in the system with domain events for notifications.
    /// This method should be used when the issue was created in Okdesk system within the specified time interval during which
    /// the list of issues is requested.
    /// Triggers deadline notification events for assignees when all required data is provided.
    /// </summary>
    public static Issue CreateNew(
        long id,
        string? title = null,
        string? description = null,
        bool? notifyOff = null,
        IssuePriority? priority = null,
        IssueStatus? status = null,
        IssueType? type = null,
        DateTime? createdAt = null,
        DateTime? updatedAt = null,
        DateTime? deadlineAt = null,
        DateTime? completedAt = null,
        Company? company = null,
        Contact? contact = null,
        Assignee? assignee = null,
        List<Comment>? comments = null)
    {
        return Create(id, true, title, description, notifyOff,priority, status, type, createdAt, updatedAt,
            deadlineAt, completedAt, company, contact, assignee, comments);
    }

    public void Update(Issue issue)
    {
        UpdateGeneral(issue);
        UpdateStatus(issue);
        UpdateDeadline(issue);

        bool isNewComment;

        foreach (var comment in issue._comments)
        {
            isNewComment = !_comments.Contains(comment);
            AddOrUpdateComment(comment);

            if (isNewComment && !ShouldDisableEventGeneration(issue.NotifyOff))
            {
                if (comment.Contact is not null)
                {
                    var issueCommentCreatedEvent = new IssueCommentCreatedEvent(Id, Assignee?.Id, comment.Contact.Id,
                    comment.Contact.FullName, comment.Public, comment.Content);
                    AddDomainEvent(issueCommentCreatedEvent);
                }
            }
        }
    }

    public void UpdatePriority(Issue issue, string updateAuthorType)
    {
        UpdateGeneral(issue);

        if (issue.Priority is not null && issue.Priority != Priority)
        {
            var oldPriority = Priority;
            Priority = issue.Priority;

            if (!ShouldDisableEventGeneration(issue.NotifyOff) && Assignee is not null && Contact is not null && IsSkitType is false && oldPriority is not null)
            {

                if (string.Equals(updateAuthorType, IssueUpdateAuthorType.Employee, StringComparison.OrdinalIgnoreCase) && !(oldPriority != IssuePriority.Undefined &&
                    (Priority < oldPriority || Priority == IssuePriority.Highest)))
                {
                    return;
                }
                if(!(string.Equals(updateAuthorType, IssueUpdateAuthorType.Employee, StringComparison.OrdinalIgnoreCase)) && !(oldPriority < Priority))
                {
                    return;
                }
                var priorityUpdatedEvent = new IssuePriorityUpdatedEvent(
                    Id, Assignee.Id, Contact.FullName, oldPriority.Value, issue.Priority.Value, updateAuthorType);

                AddDomainEvent(priorityUpdatedEvent);
            }
        }
    }
    public void AddOrUpdateComment(Comment comment)
    {
        var existingComment = Comments?.FirstOrDefault(item=>item.Id == comment.Id);
        if(existingComment is not null)
        {
            existingComment.UpdateFrom(comment.Content, comment.Public);
            return;
            
        }
        _comments.Add(comment);
    }

    private static Issue Create(
        long id,
        bool newCreated = false,
        string? title = null,
        string? description = null,
        bool? notifyOff = null,
        IssuePriority? priority = null,
        IssueStatus? status = null,
        IssueType? type = null,
        DateTime? createdAt = null,
        DateTime? updatedAt = null,
        DateTime? deadlineAt = null,
        DateTime? completedAt = null,
        Company? company = null,
        Contact? contact = null,
        Assignee? assignee = null,
        List<Comment>? comments = null)
    {
        var issue = new Issue(id, title, description, notifyOff,priority, status, type, createdAt,
            updatedAt, deadlineAt, completedAt, company, contact, assignee);

        if (comments is not null)
        {
            issue._comments.AddRange(comments);
        }

        return issue;
    }

    public void UpdateStatus(Issue issue)
    {
        UpdateGeneral(issue);

        if (issue.Status is not null && issue.Status != Status)
        {
            var oldStatus = Status;
            var canGenerateEvents = !ShouldDisableEventGeneration(issue.NotifyOff);
            Status = issue.Status;

            if (issue.CompletedAt is not null && issue.CompletedAt != CompletedAt)
            {
                CompletedAt = issue.CompletedAt;

                if (canGenerateEvents && Contact is not null && Assignee is not null && IsSkitType is false)
                {
                    if (Status == IssueStatus.Completed)
                    {
                        var issueCompletedEvent = new IssueCompletedEvent(Id, Assignee.Id);
                        AddDomainEvent(issueCompletedEvent);
                    }
                    else if (Status == IssueStatus.Wish)
                    {
                        var statusUpdatedEvent = new IssueStatusUpdatedEvent(
                        Id, Assignee.Id, Contact.FullName, oldStatus!.Value, issue.Status.Value);

                        AddDomainEvent(statusUpdatedEvent);
                    }
                }
            }
            else if (canGenerateEvents && oldStatus == IssueStatus.Opened && issue.Status == IssueStatus.InWork)
            {
                if (Assignee is not null && Contact is not null && Type is not null && Priority is not null && IsSkitType is false)
                {
                    var deadlineNotificationEvent = new IssueDeadlineNotificationEvent(
                        Id, Assignee.Id, Contact.FullName, Type.Value, Priority.Value);

                    AddDomainEvent(deadlineNotificationEvent);
                }
            }
            else if (canGenerateEvents && Assignee is not null && Contact is not null && IsSkitType is false && oldStatus is not null)
            {
                var statusUpdatedEvent = new IssueStatusUpdatedEvent(
                    Id, Assignee.Id, Contact.FullName, oldStatus!.Value, issue.Status.Value);

                AddDomainEvent(statusUpdatedEvent);
            }
        }
    }

    public void UpdateProblem(Issue issue, string? newProblemName)
    {
        UpdateGeneral(issue);

        if (ShouldDisableEventGeneration(issue.NotifyOff) ||
            string.IsNullOrWhiteSpace(newProblemName) ||
            Assignee is null ||
            IsSkitType)
        { return; }

        Status = IssueStatus.Completed;

        if (Assignee is not null && IsSkitType is false)
        {
            var issueAutoCompletedEvent = new IssueAutoCompletedEvent(Id, Assignee.Id, newProblemName);
            AddDomainEvent(issueAutoCompletedEvent);
            var issueCompletedEvent = new IssueCompletedEvent(Id, Assignee.Id);
            AddDomainEvent(issueCompletedEvent);
            var postCommentForClosedIssue = new IssueProblemPostCommentEvent(Id, Assignee.Id, newProblemName);
            AddDomainEvent(postCommentForClosedIssue);
        }
    }

    private void UpdateDeadline(Issue issue)
    {
        if (issue.DeadlineAt is not null && issue.DeadlineAt != DeadlineAt)
        {
            DeadlineAt = issue.DeadlineAt;

            if (!ShouldDisableEventGeneration(issue.NotifyOff) && Assignee is not null && Contact is not null && issue.DeadlineAt is not null && IsSkitType is false)
            {
                var deadlineUpdatedEvent = new IssueDeadlineUpdatedEvent(
                Id, Assignee.Id, Contact.FullName, issue.DeadlineAt.Value);

                AddDomainEvent(deadlineUpdatedEvent);
            }
        }
    }
    public void UpdateType(IssueType? newType)
    {
        if (newType is not null && newType != Type)
        {
            Type = newType;
        }
    }

    private void UpdateGeneral(Issue issue)
    {
        Title = UpdateIfNotNull(issue.Title, Title);
        Type = UpdateIfNotNull(issue.Type, Type);
        Description = UpdateIfNotNull(issue.Description, Description);
        NotifyOff = UpdateIfNotNull(issue.NotifyOff, NotifyOff);
        UpdatedAt = UpdateIfNotNull(issue.UpdatedAt, UpdatedAt);
        Assignee = UpdateIfNotNull(issue.Assignee, Assignee);
        Contact = UpdateIfNotNull(issue.Contact, Contact);
        Company = UpdateIfNotNull(issue.Company, Company);
    }

    private static T UpdateIfNotNull<T>(T? newValue, T current) => newValue ?? current;


    private bool ShouldDisableEventGeneration(bool? notifyOff)
    {
        return notifyOff == true ||
            Status == IssueStatus.Completed ||
            Status == IssueStatus.Closed ||
            Status == IssueStatus.Wish;
    }
}
