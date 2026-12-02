using Taskist.Core.Domain.Common;
using Taskist.Core.Domain.Users;

namespace Taskist.Core.Domain.WorkItems;

public class BacklogLink : BaseEntity
{
    public int SourceId { get; set; }

    public int TargetId { get; set; }

    public int LinkType { get; set; }

    public int CreatedById { get; set; }

    public DateTime CreatedOn { get; set; }

    public virtual Backlog Source { get; set; }

    public virtual Backlog Target { get; set; }

    public virtual User CreatedBy { get; set; }
}
