using Taskist.Core.Domain.Common;

namespace Taskist.Core.Domain.Masters;

public class TaskTemplate : BaseEntity, ISoftDeletedEntity, IAuditableEntity
{
    public string Name { get; set; }

    public int TaskTypeId { get; set; }

    public string? Description { get; set; }

    public int? SeverityId { get; set; }

    public int? ModuleId { get; set; }

    public string? DefaultTagIds { get; set; }

    public int? ProjectId { get; set; }

    public bool Active { get; set; }

    public bool Deleted { get; set; }

    public virtual TaskType TaskType { get; set; }

    public virtual Severity Severity { get; set; }

    public virtual Module Module { get; set; }

    public virtual Project Project { get; set; }
}
