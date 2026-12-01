using Microsoft.EntityFrameworkCore;
using Taskist.Core.Domain.Users;
using Taskist.Core.Domain.WorkItems;
using Taskist.Core.Enums;
using Taskist.Data.Repository;

namespace Taskist.Service.WorkItems;

public class TaskViewerService : ITaskViewerService
{
    #region Fields

    protected readonly IRepository<User> _userRepository;
    protected readonly IRepository<UserProjectMap> _userProjectMapRepository;

    #endregion

    #region Ctor

    public TaskViewerService(IRepository<User> userRepository,
        IRepository<UserProjectMap> userProjectMapRepository)
    {
        _userRepository = userRepository;
        _userProjectMapRepository = userProjectMapRepository;
    }

    #endregion

    #region Methods

    public async Task<List<User>> FilterViewersAsync(Backlog backlog, IEnumerable<int> userIds)
    {
        var ids = (userIds ?? []).Where(x => x > 0).Distinct().ToList();
        if (backlog == null || backlog.Deleted || ids.Count == 0)
            return [];

        return await ViewersQuery(backlog)
            .Where(x => ids.Contains(x.Id))
            .ToListAsync();
    }

    public async Task<List<User>> GetViewersAsync(Backlog backlog)
    {
        if (backlog == null || backlog.Deleted)
            return [];

        return await ViewersQuery(backlog).ToListAsync();
    }

    #endregion

    #region Utilities

    private IQueryable<User> ViewersQuery(Backlog backlog)
    {
        var projectId = backlog.ProjectId;
        var assigneeId = backlog.AssigneeId;
        var testerId = backlog.TesterId;

        var viewerIds = _userProjectMapRepository.Table
            .Where(m => m.ProjectId == projectId && m.Project.Active && !m.Project.Deleted
                        && (m.CanViewOthersTask || m.UserId == assigneeId || m.UserId == testerId))
            .Select(m => m.UserId);

        return _userRepository.Table
            .Where(u => !u.Deleted && !u.Locked && !u.SystemAccount && u.Status == (int)UserStatus.Active
                        && viewerIds.Contains(u.Id));
    }

    #endregion
}
