using Taskist.Core.Domain.WorkItems;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Taskist.Data.Configuration.WorkItems;

public class BacklogLinkConfig : EntityTypeConfiguration<BacklogLink>
{
    public override void Configure(EntityTypeBuilder<BacklogLink> builder)
    {
        builder.ToTable(nameof(BacklogLink));

        builder.HasKey(x => x.Id);

        builder.HasOne(f => f.Source)
            .WithMany()
            .HasForeignKey(p => p.SourceId)
            .OnDelete(DeleteBehavior.NoAction)
            .IsRequired();

        builder.HasOne(f => f.Target)
            .WithMany()
            .HasForeignKey(p => p.TargetId)
            .OnDelete(DeleteBehavior.NoAction)
            .IsRequired();

        builder.HasOne(f => f.CreatedBy)
            .WithMany()
            .HasForeignKey(p => p.CreatedById)
            .OnDelete(DeleteBehavior.NoAction)
            .IsRequired();

        builder.HasIndex(p => new { p.SourceId, p.TargetId })
            .IsUnique();

        builder.HasIndex(p => new { p.TargetId, p.LinkType });

        base.Configure(builder);
    }
}
