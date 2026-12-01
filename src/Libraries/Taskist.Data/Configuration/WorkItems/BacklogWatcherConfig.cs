using Taskist.Core.Domain.WorkItems;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Taskist.Data.Configuration.WorkItems;

public class BacklogWatcherConfig : EntityTypeConfiguration<BacklogWatcher>
{
    public override void Configure(EntityTypeBuilder<BacklogWatcher> builder)
    {
        builder.ToTable(nameof(BacklogWatcher));

        builder.HasKey(x => x.Id);

        builder.HasOne(f => f.Backlog)
            .WithMany()
            .HasForeignKey(p => p.BacklogId)
            .OnDelete(DeleteBehavior.NoAction)
            .IsRequired();

        builder.HasOne(f => f.User)
            .WithMany()
            .HasForeignKey(p => p.UserId)
            .OnDelete(DeleteBehavior.NoAction)
            .IsRequired();

        builder.HasIndex(p => new { p.BacklogId, p.UserId })
            .IsUnique();

        builder.HasIndex(p => new { p.UserId, p.Watching });

        base.Configure(builder);
    }
}
