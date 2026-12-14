using Gems.TechSupport.Domain.Primitives;

namespace Gems.TechSupport.Domain.Models;

public class Assignee : AuditableEntity
{
    private readonly List<Issue> _issues = [];
    private readonly List<Comment> _comments = [];


    public required string FullName { get; init; }
    public IReadOnlyList<Issue> Issues => _issues.AsReadOnly();
    public IReadOnlyList<Comment> Comments => _comments.AsReadOnly();

}
