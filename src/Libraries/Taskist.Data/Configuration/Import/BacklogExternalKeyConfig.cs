using Taskist.Core.Domain.Import;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Taskist.Data.Configuration.Import;

public class BacklogExternalKeyConfig : EntityTypeConfiguration<BacklogExternalKey>
{
    public override void Configure(EntityTypeBuilder<BacklogExternalKey> builder)
    {
        builder.ToTable(nameof(BacklogExternalKey));

        builder.HasKey(x => x.Id);

        builder.Property(p => p.Source)
            .HasMaxLength(50)
            .IsRequired();

        builder.Property(p => p.ExternalKey)
            .HasMaxLength(200)
            .IsRequired();

        builder.Property(p => p.Url)
            .HasMaxLength(1000);

        builder.HasOne(f => f.Backlog)
            .WithMany()
            .HasForeignKey(p => p.BacklogId)
            .OnDelete(DeleteBehavior.NoAction)
            .IsRequired();

        builder.HasOne(f => f.ImportBatch)
            .WithMany()
            .HasForeignKey(p => p.ImportBatchId)
            .OnDelete(DeleteBehavior.NoAction)
            .IsRequired(false);

        builder.HasIndex(p => new { p.ProjectId, p.Source, p.ExternalKey })
            .IsUnique();

        builder.HasIndex(p => p.BacklogId);

        builder.HasIndex(p => p.ImportBatchId);

        base.Configure(builder);
    }
}
