using Core.Domain.Jobs;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Core.Infrastructure.Persistence.Configurations;

public sealed class JobRunConfiguration : IEntityTypeConfiguration<JobRun>
{
    public void Configure(EntityTypeBuilder<JobRun> builder)
    {
        builder.ToTable("JobRuns");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Id).ValueGeneratedNever();
        builder.Property(x => x.Status).IsRequired();
        builder.Property(x => x.ScheduledAt).IsRequired();
        builder.Property(x => x.Error).HasMaxLength(2000);
        builder.Property(x => x.ProgressMessage).HasMaxLength(500);
        builder.Property(x => x.LogCount).HasDefaultValue(0);
        builder.HasOne(x => x.JobDefinition).WithMany().HasForeignKey(x => x.JobDefinitionId).OnDelete(DeleteBehavior.Restrict);
        builder.HasIndex(x => new { x.JobDefinitionId, x.ScheduledAt });
        builder.HasIndex(x => new { x.JobDefinitionId, x.Status });
    }
}
