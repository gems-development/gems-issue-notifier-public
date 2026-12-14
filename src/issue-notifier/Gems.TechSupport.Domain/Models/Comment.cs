using Gems.TechSupport.Domain.Primitives;

namespace Gems.TechSupport.Domain.Models;

public class Comment : Entity
{
    public required string Content { get; set; }
    public required bool Public { get; set; }
    public DateTime CreatedAt { get; init; }
    public Issue? Issue { get; set; }
    public Contact? Contact { get; set; }
    public Assignee? Assignee { get; set; } 

    public void UpdateFrom(string newContent, bool newPublic)
    {
        if (!newContent.Equals(this.Content))
        {
            this.Content = newContent;
        }
        if (newPublic != this.Public)
        {
            this.Public = newPublic;
        }
    }
}
