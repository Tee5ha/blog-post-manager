using BlogManager.Domain.Posts;
using BlogManager.Domain.Reading;
using BlogManager.Domain.Users;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace BlogManager.Infrastructure.Persistence.Configurations;

internal sealed class PostNoteConfiguration : IEntityTypeConfiguration<PostNote>
{
    public void Configure(EntityTypeBuilder<PostNote> builder)
    {
        builder.ToTable("post_notes");
        builder.HasKey(n => n.Id);
        builder.Property(n => n.Id).ValueGeneratedNever();
        builder.Property(n => n.Body).HasMaxLength(PostNote.BodyMaxLength).IsRequired();

        builder.HasIndex(n => new { n.UserId, n.PostId }).IsUnique();
        builder.HasIndex(n => new { n.UserId, n.UpdatedAt });

        builder.HasOne<User>().WithMany().HasForeignKey(n => n.UserId).OnDelete(DeleteBehavior.Cascade);
        builder.HasOne<Post>().WithMany().HasForeignKey(n => n.PostId).OnDelete(DeleteBehavior.Cascade);
    }
}
