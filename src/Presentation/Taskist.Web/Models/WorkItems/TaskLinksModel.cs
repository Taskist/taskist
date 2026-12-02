namespace Taskist.Web.Models.WorkItems;

public class TaskLinksModel
{
    public int TaskId { get; set; }

    public List<TaskLinkRowModel> Rows { get; set; } = [];
}
