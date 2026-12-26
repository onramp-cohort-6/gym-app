using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Core.Domain.Gyms;
using Core.Domain.Identity;
using Core.Domain.Media;
using Core.Domain.Social;

namespace Core.Infrastructure.Persistence.Configurations;

// M7.0-B: the social feed (ER v4.2, Module 7). Every table belongs to one gym (cascade from Workspaces). Links to
// Users, media and between posts and comments use NO ACTION; likes and story views go with their post or comment.

public sealed class PostConfiguration : IEntityTypeConfiguration<Post>
{
    public void Configure(EntityTypeBuilder<Post> builder)
    {
        builder.ToTable("Posts");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Id).ValueGeneratedNever();
        builder.HasOne<Workspace>().WithMany().HasForeignKey(x => x.WorkspaceId).OnDelete(DeleteBehavior.Cascade);
        builder.HasOne<User>().WithMany().HasForeignKey(x => x.AuthorUserId).OnDelete(DeleteBehavior.NoAction);
        builder.HasOne<MediaAsset>().WithMany().HasForeignKey(x => x.MediaAssetId).OnDelete(DeleteBehavior.NoAction);

        builder.Property(x => x.Type).HasConversion<string>().HasMaxLength(20).IsRequired();
        builder.Property(x => x.Status).HasConversion<string>().HasMaxLength(20).IsRequired().HasDefaultValue(PostStatus.Pending);
        builder.Property(x => x.HiddenReason).HasConversion<string>().HasMaxLength(20);
        builder.Property(x => x.LikeCount).IsRequired().HasDefaultValue(0);
        builder.Property(x => x.CommentCount).IsRequired().HasDefaultValue(0);
        builder.Property(x => x.ViewCount).IsRequired().HasDefaultValue(0);

        // One media asset belongs to at most one post.
        builder.HasIndex(x => x.MediaAssetId).IsUnique().HasFilter("\"MediaAssetId\" IS NOT NULL");
        // The gym feed, newest first.
        builder.HasIndex(x => new { x.WorkspaceId, x.Status, x.CreatedAt, x.Id }).IsDescending(false, false, true, true);
        // The job that expires stories.
        builder.HasIndex(x => x.ExpiresAt).HasFilter("\"Status\" = 'Published' AND \"ExpiresAt\" IS NOT NULL");
    }
}

public sealed class CommentConfiguration : IEntityTypeConfiguration<Comment>
{
    public void Configure(EntityTypeBuilder<Comment> builder)
    {
        builder.ToTable("Comments");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Id).ValueGeneratedNever();
        builder.HasOne<Workspace>().WithMany().HasForeignKey(x => x.WorkspaceId).OnDelete(DeleteBehavior.Cascade);
        builder.HasOne<Post>().WithMany().HasForeignKey(x => x.PostId).OnDelete(DeleteBehavior.NoAction);
        builder.HasOne<User>().WithMany().HasForeignKey(x => x.AuthorUserId).OnDelete(DeleteBehavior.NoAction);
        builder.HasOne<Comment>().WithMany().HasForeignKey(x => x.ParentCommentId).OnDelete(DeleteBehavior.NoAction);
        builder.HasOne<MediaAsset>().WithMany().HasForeignKey(x => x.MediaAssetId).OnDelete(DeleteBehavior.NoAction);

        builder.Property(x => x.Body).IsRequired();
        builder.Property(x => x.Status).HasConversion<string>().HasMaxLength(20).IsRequired().HasDefaultValue(CommentStatus.Published);
        builder.Property(x => x.LikeCount).IsRequired().HasDefaultValue(0);
        builder.Property(x => x.ReplyCount).IsRequired().HasDefaultValue(0);

        // The comments of one post, in order.
        builder.HasIndex(x => new { x.PostId, x.CreatedAt, x.Id });
    }
}

public sealed class PostLikeConfiguration : IEntityTypeConfiguration<PostLike>
{
    public void Configure(EntityTypeBuilder<PostLike> builder)
    {
        builder.ToTable("PostLikes");
        builder.HasKey(x => new { x.PostId, x.UserId });
        builder.HasOne<Workspace>().WithMany().HasForeignKey(x => x.WorkspaceId).OnDelete(DeleteBehavior.Cascade);
        builder.HasOne<Post>().WithMany().HasForeignKey(x => x.PostId).OnDelete(DeleteBehavior.Cascade);
        builder.HasOne<User>().WithMany().HasForeignKey(x => x.UserId).OnDelete(DeleteBehavior.NoAction);
    }
}

public sealed class CommentLikeConfiguration : IEntityTypeConfiguration<CommentLike>
{
    public void Configure(EntityTypeBuilder<CommentLike> builder)
    {
        builder.ToTable("CommentLikes");
        builder.HasKey(x => new { x.CommentId, x.UserId });
        builder.HasOne<Workspace>().WithMany().HasForeignKey(x => x.WorkspaceId).OnDelete(DeleteBehavior.Cascade);
        builder.HasOne<Comment>().WithMany().HasForeignKey(x => x.CommentId).OnDelete(DeleteBehavior.Cascade);
        builder.HasOne<User>().WithMany().HasForeignKey(x => x.UserId).OnDelete(DeleteBehavior.NoAction);
    }
}

public sealed class StoryViewConfiguration : IEntityTypeConfiguration<StoryView>
{
    public void Configure(EntityTypeBuilder<StoryView> builder)
    {
        builder.ToTable("StoryViews");
        builder.HasKey(x => new { x.PostId, x.ViewerUserId });
        builder.HasOne<Workspace>().WithMany().HasForeignKey(x => x.WorkspaceId).OnDelete(DeleteBehavior.Cascade);
        builder.HasOne<Post>().WithMany().HasForeignKey(x => x.PostId).OnDelete(DeleteBehavior.Cascade);
        builder.HasOne<User>().WithMany().HasForeignKey(x => x.ViewerUserId).OnDelete(DeleteBehavior.NoAction);
    }
}
