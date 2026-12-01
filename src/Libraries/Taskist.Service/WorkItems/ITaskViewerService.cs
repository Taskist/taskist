using Taskist.Core.Domain.Users;
using Taskist.Core.Domain.WorkItems;

namespace Taskist.Service.WorkItems;

public interface ITaskViewerService
{
    Task<List<User>> FilterViewersAsync(Backlog backlog, IEnumerable<int> userIds);

    Task<List<User>> GetViewersAsync(Backlog backlog);
}
