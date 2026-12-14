using Gems.TechSupport.Application.Test.HelperMethods;
using Gems.TechSupport.Domain.Enums;
using Gems.TechSupport.Domain.Events;
using Gems.TechSupport.Domain.Models;
using NUnit.Framework;

namespace Gems.TechSupport.Application.Test.DomainTests;

public class IssueTests
{
    private static readonly object[] IsSkitTypeCases =
    {
        new object[] { "[SKIT #123] Test issue", true },
        new object[] { "[SKIT#123] Test issue", true },
        new object[] { "[SKIT   #123] Test issue", true },
        new object[] { "Regular issue", false },
        new object[] { "[SKIT #abc] Test issue", false },
        new object[] { "[SKIT 123] Test issue", false },
        new object?[] { null, false },
    };

    private static readonly object[] PriorityChangedCases =
    {
        new object[]
        {
            new IssueBuilder()
                .WithPriority(IssuePriority.Normal)
                .WithStatus(IssueStatus.Opened)
                .BuildExisting(),
            true,
        },
        new object[]
        {
            new IssueBuilder()
                .AsSkit()
                .WithPriority(IssuePriority.Normal)
                .WithStatus(IssueStatus.Opened)
                .BuildExisting(),
            false,
        },
    };
    private static readonly object[] StatusChangedCases =
    {
        new object[]
        {
            new IssueBuilder()
                .WithPriority(IssuePriority.Normal)
                .WithStatus(IssueStatus.Opened)
                .BuildExisting(),
            true,
        },
        new object[]
        {
            new IssueBuilder()
                .AsSkit()
                .WithPriority(IssuePriority.Normal)
                .WithStatus(IssueStatus.Opened)
                .BuildExisting(),
            false,
        },
    };
    private static readonly object[] DeadlineChangedCases =
    {
        new object[]
        {
            new IssueBuilder()
                .WithDeadlineAt(new DateTime(2026, month: 1, 1, 9, 0, 0, DateTimeKind.Utc))
                .WithStatus(IssueStatus.InWork)
                .BuildExisting(),
            true,
        },
        new object[]
        {
            new IssueBuilder()
                .AsSkit()
                .WithDeadlineAt(new DateTime(2026, month: 1, 1, 9, 0, 0, DateTimeKind.Utc))
                .WithStatus(IssueStatus.InWork)
                .BuildExisting(),
            false,
        },
    };
    private static readonly object[] ProblemChangedCases =
        {
        new object[]
        {
            new IssueBuilder()
                .WithStatus(IssueStatus.InWork)
                .BuildExisting(),
            true,
        },
    };
    private static readonly object[] NotifyOffCases =
        {
        new object[]
        {
            new IssueBuilder()
                .WithNotifyOff(false)
                .BuildExisting(),
        },
        new object[]
        {
            new IssueBuilder()
                .WithNotifyOff(true)
                .BuildExisting(),
        },
    };
    private static readonly object[] UpdateIssueCasess =
        {
        new object[]
        {
            new IssueBuilder()
                .WithTitle("Old title")
                .WithDescription("Old description")
                .WithType(IssueType.Incident)
                .WithUpdatedAt(new DateTime(2026, 1, 1, 9, 30, 0, DateTimeKind.Utc))
                .WithDeadlineAt(new DateTime(2026, 1, 2, 9, 0, 0, DateTimeKind.Utc))
                .WithContact(DomainTestFactory.CreateContact(id: 11, fullName: "Old contact"))
                .WithAssignee(DomainTestFactory.CreateAssignee(id: 21, fullName: "Old assignee"))
                .WithCompany(DomainTestFactory.CreateCompany(id: 31, companyName: "Old company"))
                .WithNotifyOff(false)
                .BuildExisting(),
        },
    };
    private static readonly object[] AddOrUpdateCommentCases =
    {
        CreateUpdateExistingCommentCase(),
        CreateAddNewCommentCase()
    };

    private static object[] CreateUpdateExistingCommentCase()
    {
        var existingComment = DomainTestFactory.CreateComment(
            id: 101,
            content: "Existing comment");
        var incomingComment = DomainTestFactory.CreateComment(
            id: 101,
            content: "Incoming comment",
            isPublic: false);
        var issue = new IssueBuilder()
            .WithComments(existingComment)
            .BuildExisting();

        return [issue, incomingComment, new[] { existingComment }];
    }

    private static object[] CreateAddNewCommentCase()
    {
        var existingComment = DomainTestFactory.CreateComment(
            id: 101,
            content: "Existing comment");
        var incomingComment = DomainTestFactory.CreateComment(
            id: 102,
            content: "Incoming comment");
        var issue = new IssueBuilder()
            .WithComments(existingComment)
            .BuildExisting();

        return [issue, incomingComment, new[] { existingComment, incomingComment }];
    }

    [TestCaseSource(nameof(AddOrUpdateCommentCases))]
    public void Issue_AddOrUpdateComment_UpdatesExistingCommentOrAddsNewOne(
        Issue issue,
        Comment incomingComment,
        Comment[] expectedComments)
    {
        //act
        issue.AddOrUpdateComment(incomingComment);

        //assert
        Assert.That(issue.Comments, Has.Count.EqualTo(expectedComments.Length));
        for (var index = 0; index < expectedComments.Length; index++)
        {
            Assert.That(issue.Comments[index], Is.SameAs(expectedComments[index]));
        }
        Assert.That(issue.Comments[^1].Content, Is.EqualTo(incomingComment.Content));
        Assert.That(issue.Comments[^1].Public, Is.EqualTo(incomingComment.Public));
    }
    [TestCaseSource(nameof(UpdateIssueCasess))]
    public void Issue_UpdateValuesPreservingExistingOnNull(Issue existingIssue)
    {
        //arrange
        var oldDeadline = new DateTime(2026, 1, 2, 9, 0, 0, DateTimeKind.Utc);
        var updatedAt = new DateTime(2026, 1, 3, 9, 0, 0, DateTimeKind.Utc);

        var newContact = DomainTestFactory.CreateContact(id: 12, fullName: "New contact");
        var newAssignee = DomainTestFactory.CreateAssignee(id: 22, fullName: "New assignee");
        var newCompany = DomainTestFactory.CreateCompany(id: 32, companyName: "New company");
        
        var incomingIssue = new IssueBuilder()
            .WithTitle("New title")
            .WithDescription(null)
            .WithType(IssueType.Service)
            .WithUpdatedAt(updatedAt)
            .WithDeadlineAt(null)
            .WithContact(newContact)
            .WithAssignee(newAssignee)
            .WithCompany(newCompany)
            .WithNotifyOff(true)
            .BuildExisting();

        //act
        existingIssue.Update(incomingIssue);

        //assert
        Assert.Multiple(() =>
        {
            Assert.That(existingIssue.Title, Is.EqualTo("New title"));
            Assert.That(existingIssue.Description, Is.EqualTo("Old description"));
            Assert.That(existingIssue.Type, Is.EqualTo(IssueType.Service));
            Assert.That(existingIssue.UpdatedAt, Is.EqualTo(updatedAt));
            Assert.That(existingIssue.DeadlineAt, Is.EqualTo(oldDeadline));
            Assert.That(existingIssue.Contact, Is.SameAs(newContact));
            Assert.That(existingIssue.Assignee, Is.SameAs(newAssignee));
            Assert.That(existingIssue.Company, Is.SameAs(newCompany));
            Assert.That(existingIssue.NotifyOff, Is.True);
        });
    }
    [TestCase(false, 1)]
    [TestCase(true, 0)]
    public void Issue_AddsCommentAndRaisesEventUnlessNotifyOff(bool notifyOff, int expectedEventCount)
    {
        //arrange
        var existingIssue = new IssueBuilder()
            .WithComments()
            .WithNotifyOff(false)
            .BuildExisting();
        var comment = DomainTestFactory.CreateComment(content: "Incoming comment");
        comment.Id = 42;
        var incomingIssue = new IssueBuilder()
            .WithComments(comment)
            .WithNotifyOff(notifyOff)
            .BuildExisting();

        //act
        existingIssue.Update(incomingIssue);

        //assert
        Assert.That(existingIssue.Comments, Has.Count.EqualTo(1));
        Assert.That(existingIssue.Comments.Single(), Is.SameAs(comment));

        var events = existingIssue.DomainEvents.OfType<IssueCommentCreatedEvent>().ToList();
        Assert.That(events, Has.Count.EqualTo(expectedEventCount));
        if (expectedEventCount > 0)
        {
            Assert.That(events.Single().CommentContent, Is.EqualTo(comment.Content));
        }
    }
    [TestCaseSource(nameof(NotifyOffCases))]
    public void Issue_NotifyOffControlsEventGeneration(Issue existingIssue)
    {
         //arrange
        var incomingIssue = new IssueBuilder()
            .WithNotifyOff(true)
            .WithPriority(IssuePriority.Low)
            .BuildExisting();

        //act
        existingIssue.UpdatePriority(incomingIssue, "employee");

        //assert
        Assert.That(existingIssue.Priority, Is.EqualTo(incomingIssue.Priority));

        var events = existingIssue.DomainEvents.OfType<IssuePriorityUpdatedEvent>().ToList();
        Assert.That(events.Count, Is.EqualTo(0));
    }
    [TestCaseSource(nameof(IsSkitTypeCases))]
    public void Issue_IsSkitType_ShouldReturnExpectedResult(string? title, bool expected)
    {
        //arrange
        var issue = new IssueBuilder()
            .WithTitle(title)
            .BuildExisting();
        //assert
        Assert.That(issue.IsSkitType, Is.EqualTo(expected));
    }

    [TestCaseSource(nameof(PriorityChangedCases))]
    public void Issue_WhenPriorityChanged_ShouldUpdatePriority(Issue existingIssue, bool shouldCreateEvent)
    {
        //arrange
        var incomingIssue = new IssueBuilder()
            .WithTitle(existingIssue.Title)
            .WithPriority(IssuePriority.Low)
            .BuildExisting();

        //act
        existingIssue.UpdatePriority(incomingIssue, "employee");

        //assert
        Assert.That(existingIssue.Priority, Is.EqualTo(incomingIssue.Priority));

        var events = existingIssue.DomainEvents.OfType<IssuePriorityUpdatedEvent>().ToList();
        Assert.That(events.Count, Is.EqualTo(shouldCreateEvent ? 1 : 0));

        if (shouldCreateEvent)
        {
            var domainEvent = events.Single();
            Assert.That(domainEvent.OldPriority, Is.EqualTo(IssuePriority.Normal));
            Assert.That(domainEvent.NewPriority, Is.EqualTo(IssuePriority.Low));
        }
    }
    [TestCaseSource(nameof(StatusChangedCases))]
    public void Issue_WhenStatusChanged_ShouldUpdateStatus(Issue existingIssue, bool shouldCreateEvent)
    {
        //arrange 
        var incomingIssue = new IssueBuilder()
            .WithTitle(existingIssue.Title)
            .WithStatus(IssueStatus.InWork)
            .BuildExisting();

        //act
        existingIssue.UpdateStatus(incomingIssue);

        //assert
        var events = existingIssue.DomainEvents.OfType<IssueDeadlineNotificationEvent>().ToList();
        Assert.That(events.Count, Is.EqualTo(shouldCreateEvent ? 1 : 0));

        if (shouldCreateEvent)
        {
            Assert.That(existingIssue.Status, Is.EqualTo(incomingIssue.Status));
        }
    }
    [TestCaseSource(nameof(DeadlineChangedCases))]
    public void Issue_WhenDeadlineChanged_ShouldUpdateDeadline(Issue existingIssue, bool shouldCreateEvent)
    {
        //arrange 
        var incomingIssue = new IssueBuilder()
        .WithTitle(existingIssue.Title)
        .WithDeadlineAt(new DateTime(2026, month: 1, 1, 10, 0, 0, DateTimeKind.Utc))
        .WithStatus(IssueStatus.InWork)
        .BuildExisting();
        //act
        existingIssue.Update(incomingIssue);

        //assert
        var events = existingIssue.DomainEvents.OfType<IssueDeadlineUpdatedEvent>().ToList();
        Assert.That(events.Count, Is.EqualTo(shouldCreateEvent ? 1 : 0));
        if (shouldCreateEvent)
        {
            Assert.That(existingIssue.DeadlineAt, Is.EqualTo(incomingIssue.DeadlineAt));
            Assert.That(existingIssue.DomainEvents.Any(x => x is IssueStatusUpdatedEvent), Is.False);
            Assert.That(existingIssue.DomainEvents, Has.Exactly(1).TypeOf<IssueDeadlineUpdatedEvent>());
        }
    }
    [TestCaseSource(nameof(ProblemChangedCases))]
    public void Issue_WhenProblemChanged_ShouldUpdateProblem(Issue existingIssue, bool shouldCreateEvent)
    {
        //arrange 
        var problemName = "Problem test";
        //act
        existingIssue.UpdateProblem(existingIssue, problemName);

        //assert
        var events = existingIssue.DomainEvents.ToList();
        Assert.That(events.Count, Is.EqualTo(shouldCreateEvent ? 3 : 0));
        if (shouldCreateEvent)
        {
            Assert.That(existingIssue.Status, Is.EqualTo(IssueStatus.Completed));

            Assert.That(existingIssue.DomainEvents.Count, Is.EqualTo(3));
            Assert.That(existingIssue.DomainEvents, Has.Exactly(1).TypeOf<IssueAutoCompletedEvent>());
            Assert.That(existingIssue.DomainEvents, Has.Exactly(1).TypeOf<IssueCompletedEvent>());
            Assert.That(existingIssue.DomainEvents, Has.Exactly(1).TypeOf<IssueProblemPostCommentEvent>());
        }
    }
}
