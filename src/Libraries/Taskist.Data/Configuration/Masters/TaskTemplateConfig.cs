using Taskist.Core.Domain.Masters;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Taskist.Data.Configuration.Masters;

public class TaskTemplateConfig : EntityTypeConfiguration<TaskTemplate>
{
    public override void Configure(EntityTypeBuilder<TaskTemplate> builder)
    {
        builder.ToTable(nameof(TaskTemplate));

        builder.HasKey(x => x.Id);

        builder.Property(p => p.Name)
            .HasMaxLength(100)
            .IsRequired();

        builder.Property(p => p.DefaultTagIds)
            .HasMaxLength(500);

        builder.HasOne(f => f.TaskType)
            .WithMany()
            .HasForeignKey(p => p.TaskTypeId)
            .OnDelete(DeleteBehavior.NoAction)
            .IsRequired();

        builder.HasOne(f => f.Severity)
            .WithMany()
            .HasForeignKey(p => p.SeverityId)
            .OnDelete(DeleteBehavior.NoAction)
            .IsRequired(false);

        builder.HasOne(f => f.Module)
            .WithMany()
            .HasForeignKey(p => p.ModuleId)
            .OnDelete(DeleteBehavior.NoAction)
            .IsRequired(false);

        builder.HasOne(f => f.Project)
            .WithMany()
            .HasForeignKey(p => p.ProjectId)
            .OnDelete(DeleteBehavior.NoAction)
            .IsRequired(false);

        builder.HasIndex(p => new { p.ProjectId, p.TaskTypeId });

        base.Configure(builder);
    }
}
