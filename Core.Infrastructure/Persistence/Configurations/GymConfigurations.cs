using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Core.Domain.Gyms;
using Core.Domain.Identity;

namespace Core.Infrastructure.Persistence.Configurations;

public sealed class GymSettingsConfiguration : IEntityTypeConfiguration<GymSettings>
{
    public void Configure(EntityTypeBuilder<GymSettings> builder)
    {
        builder.ToTable("GymSettings");
        builder.HasKey(x => x.WorkspaceId);
        builder.Property(x => x.WorkspaceId).ValueGeneratedNever();

        builder.HasOne<Workspace>().WithOne().HasForeignKey<GymSettings>(x => x.WorkspaceId).OnDelete(DeleteBehavior.Cascade);

        builder.Property(x => x.JoinCode).IsRequired().HasMaxLength(32);
        builder.HasIndex(x => x.JoinCode).IsUnique();
        builder.Property(x => x.JoinCodeActive).IsRequired().HasDefaultValue(true);

        builder.Property(x => x.CheckInQrToken).IsRequired().HasMaxLength(64);
        builder.HasIndex(x => x.CheckInQrToken).IsUnique();

        builder.Property(x => x.Latitude).HasPrecision(9, 6);
        builder.Property(x => x.Longitude).HasPrecision(9, 6);
        builder.Property(x => x.CheckInRadiusMeters).IsRequired().HasDefaultValue(GymSettings.DefaultCheckInRadiusMeters);
        builder.Property(x => x.Address).HasMaxLength(500);
        builder.Property(x => x.Phone).HasMaxLength(50);
        builder.Property(x => x.Description).HasMaxLength(2000);
        builder.Property(x => x.JoinRequiresApproval).IsRequired().HasDefaultValue(true);
        builder.Property(x => x.DeclineWaitDays).IsRequired().HasDefaultValue(GymSettings.DefaultDeclineWaitDays);
        builder.Property(x => x.PartnerRequestExpiryDays).IsRequired().HasDefaultValue(GymSettings.DefaultPartnerRequestExpiryDays);
        builder.Property(x => x.DailyPointCap).IsRequired().HasDefaultValue(GymSettings.DefaultDailyPointCap);
        builder.Property(x => x.BookingCancelWindowHours).IsRequired().HasDefaultValue(GymSettings.DefaultBookingCancelWindowHours);
        builder.Property(x => x.NextReservationNumber).IsRequired().HasDefaultValue(1);
        builder.Property(x => x.IsListed).IsRequired().HasDefaultValue(false);
        builder.Property(x => x.City).HasMaxLength(50);
        builder.Property(x => x.Area).HasMaxLength(100);
        builder.Property(x => x.ShowPhone).IsRequired().HasDefaultValue(false);
    }
}

public sealed class GymOpeningHoursConfiguration : IEntityTypeConfiguration<GymOpeningHours>
{
    public void Configure(EntityTypeBuilder<GymOpeningHours> builder)
    {
        builder.ToTable("GymOpeningHours", t => t.HasCheckConstraint("CK_GymOpeningHours_Times", "\"ClosesAt\" > \"OpensAt\""));
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Id).ValueGeneratedNever();
        builder.HasOne<Workspace>().WithMany().HasForeignKey(x => x.WorkspaceId).OnDelete(DeleteBehavior.Cascade);
        builder.HasIndex(x => new { x.WorkspaceId, x.DayOfWeek });
    }
}

public sealed class GymAmenityConfiguration : IEntityTypeConfiguration<GymAmenity>
{
    public void Configure(EntityTypeBuilder<GymAmenity> builder)
    {
        builder.ToTable("GymAmenities");
        builder.HasKey(x => new { x.WorkspaceId, x.Code });
        builder.Property(x => x.Code).HasMaxLength(GymAmenity.CodeMaxLength);
        builder.HasOne<Workspace>().WithMany().HasForeignKey(x => x.WorkspaceId).OnDelete(DeleteBehavior.Cascade);
    }
}

public sealed class GymBlockConfiguration : IEntityTypeConfiguration<GymBlock>
{
    public void Configure(EntityTypeBuilder<GymBlock> builder)
    {
        builder.ToTable("GymBlocks");
        builder.HasKey(x => new { x.WorkspaceId, x.UserId });
        builder.HasOne<Workspace>().WithMany().HasForeignKey(x => x.WorkspaceId).OnDelete(DeleteBehavior.Cascade);
        builder.HasOne<User>().WithMany().HasForeignKey(x => x.UserId).OnDelete(DeleteBehavior.Cascade);
    }
}

public sealed class GymPoliciesConfiguration : IEntityTypeConfiguration<GymPolicies>
{
    public void Configure(EntityTypeBuilder<GymPolicies> builder)
    {
        builder.ToTable("GymPolicies");
        builder.HasKey(x => x.WorkspaceId);
        builder.Property(x => x.WorkspaceId).ValueGeneratedNever();

        builder.HasOne<Workspace>().WithOne().HasForeignKey<GymPolicies>(x => x.WorkspaceId).OnDelete(DeleteBehavior.Cascade);

        builder.Property(x => x.AdminsCanManageRoles).IsRequired().HasDefaultValue(false);
        builder.Property(x => x.MembersSeeSameLevel).IsRequired().HasDefaultValue(false);
        builder.Property(x => x.MembersSeeHigherLevel).IsRequired().HasDefaultValue(false);
        builder.Property(x => x.MembersSeeLowerLevel).IsRequired().HasDefaultValue(false);
    }
}

public sealed class MemberProfileConfiguration : IEntityTypeConfiguration<MemberProfile>
{
    public void Configure(EntityTypeBuilder<MemberProfile> builder)
    {
        builder.ToTable("MemberProfiles");
        builder.HasKey(x => x.WorkspaceMembershipId);
        builder.Property(x => x.WorkspaceMembershipId).ValueGeneratedNever();

        builder.HasOne(x => x.WorkspaceMembership)
            .WithOne()
            .HasForeignKey<MemberProfile>(x => x.WorkspaceMembershipId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.Property(x => x.WorkspaceId).IsRequired();
        builder.HasIndex(x => x.WorkspaceId);
        builder.HasIndex(x => new { x.WorkspaceId, x.MemberNumber }).IsUnique().HasFilter("\"MemberNumber\" IS NOT NULL");

        builder.Property(x => x.MemberNumber).HasMaxLength(50);
        builder.Property(x => x.Bio).HasMaxLength(2000);
        builder.Property(x => x.Goals).HasMaxLength(2000);
        builder.Property(x => x.ExperienceLevel).HasConversion<string>().HasMaxLength(20);
        builder.Property(x => x.PreferredTimes).HasColumnType("jsonb");
        builder.Property(x => x.LookingForPartner).IsRequired().HasDefaultValue(false);
        builder.Property(x => x.ShowOnLeaderboard).IsRequired().HasDefaultValue(true);
        builder.Property(x => x.PushEnabled).IsRequired().HasDefaultValue(true);
        builder.Property(x => x.InAppEnabled).IsRequired().HasDefaultValue(true);

        builder.Property(x => x.InviteCode).HasMaxLength(MemberProfile.InviteCodeLength);
        builder.HasIndex(x => x.InviteCode).IsUnique().HasFilter("\"InviteCode\" IS NOT NULL");
    }
}
