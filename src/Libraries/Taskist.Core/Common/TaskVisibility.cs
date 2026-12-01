using Taskist.Core.Domain.WorkItems;

namespace Taskist.Core.Common;

public static class TaskVisibility
{
    #region Methods

    public static bool CanSee(Backlog task, int userId, IReadOnlySet<int> accessibleProjectIds, IReadOnlySet<int> viewAllProjectIds)
    {
        if (task == null || task.Deleted || userId <= 0)
            return false;

        if (!accessibleProjectIds.Contains(task.ProjectId))
            return false;

        return viewAllProjectIds.Contains(task.ProjectId) || task.AssigneeId == userId || task.TesterId == userId;
    }

    #endregion
}
