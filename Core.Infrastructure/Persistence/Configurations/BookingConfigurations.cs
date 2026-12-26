using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Core.Domain.Bookings;
using Core.Domain.CheckIns;
using Core.Domain.Identity;

namespace Core.Infrastructure.Persistence.Configurations;

// M3.0-B: services and booking (ER v4.2, Module 3). Every table belongs to one gym (cascade from Workspaces).
// Links between booking tables and to Users use NO ACTION: history is never deleted by accident, and a gym
// delete still cascades because PostgreSQL checks NO ACTION only at the end of the statement.

public sealed class SpaceConfiguration : IEntityTypeConfiguration<Space>
{
    public void Configure(EntityTypeBuilder<Space> builder)
    {
        builder.ToTable("Spaces", t => t.HasCheckConstraint("CK_Spaces_ConcurrentSessions", "\"ConcurrentSessions\" >= 1"));
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Id).ValueGeneratedNever();
        builder.HasOne<Workspace>().WithMany().HasForeignKey(x => x.WorkspaceId).OnDelete(DeleteBehavior.Cascade);

        builder.Property(x => x.Name).IsRequired().HasMaxLength(Space.NameMaxLength);
        builder.Property(x => x.ConcurrentSessions).IsRequired().HasDefaultValue(1);
        builder.Property(x => x.IsActive).IsRequired().HasDefaultValue(true);

        builder.HasMany(x => x.Hours).WithOne().HasForeignKey(h => h.SpaceId).OnDelete(DeleteBehavior.Cascade);
        builder.HasIndex(x => new { x.WorkspaceId, x.Name }).IsUnique();
    }
}

public sealed class SpaceHoursConfiguration : IEntityTypeConfiguration<SpaceHours>
{
    public void Configure(EntityTypeBuilder<SpaceHours> builder)
    {
        builder.ToTable("SpaceHours", t => t.HasCheckConstraint("CK_SpaceHours_Times", "\"ClosesAt\" > \"OpensAt\""));
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Id).ValueGeneratedNever();
        builder.HasOne<Workspace>().WithMany().HasForeignKey(x => x.WorkspaceId).OnDelete(DeleteBehavior.Cascade);
        builder.HasIndex(x => new { x.SpaceId, x.DayOfWeek });
    }
}

public sealed class ServiceConfiguration : IEntityTypeConfiguration<Service>
{
    public void Configure(EntityTypeBuilder<Service> builder)
    {
        builder.ToTable("Services", t =>
        {
            t.HasCheckConstraint("CK_Services_DurationMinutes", "\"DurationMinutes\" > 0");
            t.HasCheckConstraint("CK_Services_DefaultCapacity", "\"DefaultCapacity\" >= 1");
        });
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Id).ValueGeneratedNever();
        builder.HasOne<Workspace>().WithMany().HasForeignKey(x => x.WorkspaceId).OnDelete(DeleteBehavior.Cascade);

        builder.Property(x => x.Name).IsRequired().HasMaxLength(Service.NameMaxLength);
        builder.Property(x => x.Kind).HasConversion<string>().HasMaxLength(20).IsRequired();
        builder.Property(x => x.Description).HasMaxLength(Service.DescriptionMaxLength);
        builder.Property(x => x.DefaultCapacity).IsRequired().HasDefaultValue(1);
        builder.Property(x => x.RequiresApproval).IsRequired().HasDefaultValue(true);
        builder.Property(x => x.Price).HasPrecision(18, 2);
        builder.Property(x => x.IsActive).IsRequired().HasDefaultValue(true);

        builder.HasIndex(x => x.WorkspaceId);
    }
}

public sealed class CoachAvailabilityConfiguration : IEntityTypeConfiguration<CoachAvailability>
{
    public void Configure(EntityTypeBuilder<CoachAvailability> builder)
    {
        builder.ToTable("CoachAvailability", t => t.HasCheckConstraint("CK_CoachAvailability_Times", "\"EndTime\" > \"StartTime\""));
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Id).ValueGeneratedNever();
        builder.HasOne<Workspace>().WithMany().HasForeignKey(x => x.WorkspaceId).OnDelete(DeleteBehavior.Cascade);
        builder.HasOne<User>().WithMany().HasForeignKey(x => x.CoachUserId).OnDelete(DeleteBehavior.NoAction);
        builder.HasIndex(x => new { x.WorkspaceId, x.CoachUserId });
    }
}

public sealed class CoachTimeOffConfiguration : IEntityTypeConfiguration<CoachTimeOff>
{
    public void Configure(EntityTypeBuilder<CoachTimeOff> builder)
    {
        builder.ToTable("CoachTimeOff", t => t.HasCheckConstraint("CK_CoachTimeOff_Times", "\"EndsAt\" > \"StartsAt\""));
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Id).ValueGeneratedNever();
        builder.HasOne<Workspace>().WithMany().HasForeignKey(x => x.WorkspaceId).OnDelete(DeleteBehavior.Cascade);
        builder.HasOne<User>().WithMany().HasForeignKey(x => x.CoachUserId).OnDelete(DeleteBehavior.NoAction);
        builder.Property(x => x.Reason).HasMaxLength(CoachTimeOff.ReasonMaxLength);
        builder.HasIndex(x => new { x.WorkspaceId, x.CoachUserId, x.StartsAt });
    }
}

public sealed class SessionSeriesConfiguration : IEntityTypeConfiguration<SessionSeries>
{
    public void Configure(EntityTypeBuilder<SessionSeries> builder)
    {
        builder.ToTable("SessionSeries", t => t.HasCheckConstraint("CK_SessionSeries_Capacity", "\"Capacity\" IS NULL OR \"Capacity\" >= 1"));
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Id).ValueGeneratedNever();
        builder.HasOne<Workspace>().WithMany().HasForeignKey(x => x.WorkspaceId).OnDelete(DeleteBehavior.Cascade);
        builder.HasOne<Service>().WithMany().HasForeignKey(x => x.ServiceId).OnDelete(DeleteBehavior.NoAction);
        builder.HasOne<User>().WithMany().HasForeignKey(x => x.CoachUserId).OnDelete(DeleteBehavior.NoAction);
        builder.HasOne<Space>().WithMany().HasForeignKey(x => x.SpaceId).OnDelete(DeleteBehavior.NoAction);
        builder.HasIndex(x => x.WorkspaceId);
    }
}

public sealed class SessionConfiguration : IEntityTypeConfiguration<Session>
{
    public void Configure(EntityTypeBuilder<Session> builder)
    {
        builder.ToTable("Sessions", t =>
        {
            t.HasCheckConstraint("CK_Sessions_Times", "\"EndsAt\" > \"StartsAt\"");
            t.HasCheckConstraint("CK_Sessions_Capacity", "\"Capacity\" >= 1");
        });
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Id).ValueGeneratedNever();
        builder.HasOne<Workspace>().WithMany().HasForeignKey(x => x.WorkspaceId).OnDelete(DeleteBehavior.Cascade);
        builder.HasOne<Service>().WithMany().HasForeignKey(x => x.ServiceId).OnDelete(DeleteBehavior.NoAction);
        builder.HasOne<User>().WithMany().HasForeignKey(x => x.CoachUserId).OnDelete(DeleteBehavior.NoAction);
        builder.HasOne<Space>().WithMany().HasForeignKey(x => x.SpaceId).OnDelete(DeleteBehavior.NoAction);
        builder.HasOne<SessionSeries>().WithMany().HasForeignKey(x => x.SeriesId).OnDelete(DeleteBehavior.NoAction);

        builder.Property(x => x.Status).HasConversion<string>().HasMaxLength(20).IsRequired()
            .HasDefaultValue(SessionStatus.Scheduled);

        // Schedule screens read one gym's sessions by time; the coach clash check reads one coach's.
        builder.HasIndex(x => new { x.WorkspaceId, x.StartsAt });
        builder.HasIndex(x => new { x.CoachUserId, x.StartsAt });
        builder.HasIndex(x => x.SeriesId);
    }
}

public sealed class BookingConfiguration : IEntityTypeConfiguration<Booking>
{
    /// <summary>Statuses that hold (or ask for) a place; a member has at most one such booking per session.</summary>
    public const string OpenStatusFilter = "\"Status\" IN ('Requested', 'Approved', 'CancelRequested')";

    public void Configure(EntityTypeBuilder<Booking> builder)
    {
        builder.ToTable("Bookings");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Id).ValueGeneratedNever();
        builder.HasOne<Workspace>().WithMany().HasForeignKey(x => x.WorkspaceId).OnDelete(DeleteBehavior.Cascade);
        builder.HasOne<Session>().WithMany().HasForeignKey(x => x.SessionId).OnDelete(DeleteBehavior.NoAction);
        builder.HasOne<User>().WithMany().HasForeignKey(x => x.MemberUserId).OnDelete(DeleteBehavior.NoAction);
        builder.HasOne<User>().WithMany().HasForeignKey(x => x.DecidedByUserId).OnDelete(DeleteBehavior.NoAction);
        builder.HasOne<CheckIn>().WithMany().HasForeignKey(x => x.CheckInId).OnDelete(DeleteBehavior.NoAction);

        builder.Property(x => x.Status).HasConversion<string>().HasMaxLength(20).IsRequired()
            .HasDefaultValue(BookingStatus.Requested);
        builder.Property(x => x.Source).HasConversion<string>().HasMaxLength(20).IsRequired()
            .HasDefaultValue(BookingSource.Member);
        builder.Property(x => x.Note).HasMaxLength(Booking.NoteMaxLength);

        // Withdrawn, rejected or cancelled rows stay as history, so the member may book the same session again.
        builder.HasIndex(x => new { x.SessionId, x.MemberUserId }).IsUnique().HasFilter(OpenStatusFilter);
        builder.HasIndex(x => new { x.SessionId, x.Status });
        builder.HasIndex(x => new { x.WorkspaceId, x.MemberUserId });
    }
}
