using Taskist.Core.Domain.WorkItems;
using Taskist.Core.Dtos.WorkItems;
using Taskist.Core.Enums;

namespace Taskist.Service.WorkItems;

public interface ITaskLinkService
{
    Task<IList<TaskLinkItem>> GetLinksAsync(int taskId);

    Task<BacklogLink?> GetByIdAsync(int linkId);

    Task<TaskLinkError?> AddAsync(Backlog task, Backlog other, TaskLinkRelation relation, int userId);

    Task<bool> RemoveAsync(BacklogLink link, int taskId, int userId);

    Task<IList<(int TaskId, Backlog Blocker)>> GetOpenBlockersAsync(IList<int> taskIds);

    Task<IList<Backlog>> GetOpenBlockedTasksAsync(int taskId);
}
