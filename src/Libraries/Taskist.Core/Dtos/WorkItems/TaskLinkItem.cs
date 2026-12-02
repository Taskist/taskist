using Taskist.Core.Domain.WorkItems;
using Taskist.Core.Enums;

namespace Taskist.Core.Dtos.WorkItems;

public class TaskLinkItem
{
    public int LinkId { get; set; }

    public TaskLinkRelation Relation { get; set; }

    public Backlog Other { get; set; }
}
