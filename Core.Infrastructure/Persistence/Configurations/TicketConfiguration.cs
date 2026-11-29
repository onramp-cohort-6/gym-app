using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Core.Domain.Tickets;

namespace Core.Infrastructure.Persistence.Configurations;

public sealed class TicketConfiguration : IEntityTypeConfiguration<Ticket>
{
    public void Configure(EntityTypeBuilder<Ticket> builder)
    {
        builder.ToTable("Tickets");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Id).ValueGeneratedNever();

        builder.Property(x => x.WorkspaceId).IsRequired();
        builder.Property(x => x.CreatedByUserId).IsRequired();
        builder.Property(x => x.Title).IsRequired().HasMaxLength(200);
        builder.Property(x => x.Status).IsRequired();

        builder.HasIndex(x => new { x.WorkspaceId, x.CreatedByUserId });
        builder.HasIndex(x => new { x.WorkspaceId, x.AssigneeUserId });
        // "My tickets" across workspaces (data export) filters by user alone.
        builder.HasIndex(x => x.CreatedByUserId);
        builder.HasIndex(x => x.AssigneeUserId);

        // Deleting a workspace removes its tickets (and their comments) instead of orphaning them.
        builder.HasOne<Core.Domain.Identity.Workspace>()
            .WithMany()
            .HasForeignKey(x => x.WorkspaceId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasMany(x => x.Comments)
            .WithOne(x => x.Ticket)
            .HasForeignKey(x => x.TicketId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
