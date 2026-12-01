using Taskist.Core.Domain.WorkItems;
using Taskist.Core.Dtos.WorkItems;
using Taskist.Core.Enums;

namespace Taskist.Service.WorkItems;

public interface IBacklogWatcherService
{
    bool Enabled { get; }

    Task<TaskWatchState> GetStateAsync(Backlog backlog, int userId);

    Task WatchAsync(int backlogId, int userId);

    Task UnwatchAsync(int backlogId, int userId);

    Task AutoWatchAsync(int backlogId, int userId, WatchSource source);

    Task NotifyAsync(Backlog backlog, TaskWatchNotice notice);
}
