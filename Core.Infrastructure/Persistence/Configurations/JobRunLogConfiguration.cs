using Core.Domain.Jobs;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Core.Infrastructure.Persistence.Configurations;

public sealed class JobRunLogConfiguration : IEntityTypeConfiguration<JobRunLog>
{
    public void Configure(EntityTypeBuilder<JobRunLog> builder)
    {
        builder.ToTable("JobRunLogs");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Id).ValueGeneratedNever();
        builder.Property(x => x.Sequence).IsRequired();
        builder.Property(x => x.Timestamp).IsRequired();
        builder.Property(x => x.ElapsedMs).IsRequired();
        builder.Property(x => x.Level).IsRequired();
        builder.Property(x => x.Message).IsRequired();
        builder.Property(x => x.Source).HasMaxLength(200);
        builder.Property(x => x.Data).HasColumnType("jsonb");
        builder.Property(x => x.Exception).HasColumnType("text");
        builder.HasOne(x => x.JobRun)
            .WithMany()
            .HasForeignKey(x => x.JobRunId)
            .OnDelete(DeleteBehavior.Cascade);
        builder.HasIndex(x => new { x.JobRunId, x.Sequence }).IsUnique();
        builder.HasIndex(x => new { x.JobRunId, x.Level, x.Sequence });
    }
}
