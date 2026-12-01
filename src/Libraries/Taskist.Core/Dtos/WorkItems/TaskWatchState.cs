namespace Taskist.Core.Dtos.WorkItems;

public class TaskWatchState
{
    public bool Enabled { get; set; }

    public bool Watching { get; set; }

    public List<string> Watchers { get; set; } = [];
}
