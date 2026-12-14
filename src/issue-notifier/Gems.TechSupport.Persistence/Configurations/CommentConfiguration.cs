using Gems.TechSupport.Domain.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Gems.TechSupport.Persistence.Configurations;

internal sealed class CommentConfiguration : IEntityTypeConfiguration<Comment>
{
    public void Configure(EntityTypeBuilder<Comment> builder)
    {
        builder.ToTable("Comments");
        builder.HasKey(nameof(Comment.Id), "IssueId");

        builder.Property(x => x.Id).ValueGeneratedNever();

        builder
            .HasOne(x => x.Issue)
            .WithMany(x => x.Comments);
    }
}
