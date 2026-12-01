using Taskist.Core.Enums;

namespace Taskist.Core.Dtos.WorkItems;

public class TaskWatchNotice
{
    public NotificationType Type { get; set; }

    public string Detail { get; set; } = string.Empty;

    public int? ActorId { get; set; }

    public string? ActorName { get; set; }

    public List<int> AlsoNotify { get; set; } = [];

    public List<int> Skip { get; set; } = [];
}
