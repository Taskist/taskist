using Taskist.Core.Enums;

namespace Taskist.Web.Models.WorkItems;

public class TaskLinkRowModel
{
    public int LinkId { get; set; }

    public TaskLinkRelation Relation { get; set; }

    public int OtherId { get; set; }

    public string OtherTitle { get; set; }

    public string? StatusName { get; set; }

    public string? StatusColor { get; set; }

    public string? StatusTextColor { get; set; }

    public bool IsOpen { get; set; }

    public bool BlocksThisTask => Relation == TaskLinkRelation.BlockedBy && IsOpen;
}
