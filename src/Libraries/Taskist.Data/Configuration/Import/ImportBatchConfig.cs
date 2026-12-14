using Taskist.Core.Domain.Import;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Taskist.Data.Configuration.Import;

public class ImportBatchConfig : EntityTypeConfiguration<ImportBatch>
{
    public override void Configure(EntityTypeBuilder<ImportBatch> builder)
    {
        builder.ToTable(nameof(ImportBatch));

        builder.HasKey(x => x.Id);

        builder.Property(p => p.FileName)
            .HasMaxLength(260)
            .IsRequired();

        builder.Property(p => p.Preset)
            .HasMaxLength(50);

        builder.Property(p => p.Source)
            .HasMaxLength(50)
            .IsRequired();

        builder.Property(p => p.HeaderSignature)
            .HasMaxLength(64);

        builder.Property(p => p.LastError)
            .HasMaxLength(1000);

        builder.HasOne(f => f.Project)
            .WithMany()
            .HasForeignKey(p => p.ProjectId)
            .OnDelete(DeleteBehavior.NoAction)
            .IsRequired();

        builder.HasOne(f => f.CreatedBy)
            .WithMany()
            .HasForeignKey(p => p.CreatedById)
            .OnDelete(DeleteBehavior.NoAction)
            .IsRequired();

        builder.HasIndex(p => new { p.CreatedById, p.CreatedOn });

        builder.HasIndex(p => new { p.ProjectId, p.HeaderSignature });

        base.Configure(builder);
    }
}
