using Taskist.Core.Common;
using Taskist.Core.Domain.WorkItems;

namespace Taskist.Tests.Common;

public class TaskVisibilityTests
{
    #region Helpers

    private static readonly HashSet<int> Member = [1];
    private static readonly HashSet<int> ViewAll = [1];
    private static readonly HashSet<int> None = [];

    private static Backlog Task(int projectId = 1, int? assignee = null, int? tester = null, bool deleted = false) =>
        new() { ProjectId = projectId, AssigneeId = assignee, TesterId = tester, Deleted = deleted };

    #endregion

    #region CanSee

    [Fact]
    public void MemberWhoCanViewOthers_SeesAnyTaskInTheProject()
    {
        Assert.True(TaskVisibility.CanSee(Task(), 7, Member, ViewAll));
    }

    [Fact]
    public void MemberWithoutViewOthers_SeesOnlyTasksTheyAreAssignedOrTesting()
    {
        Assert.False(TaskVisibility.CanSee(Task(), 7, Member, None));
        Assert.True(TaskVisibility.CanSee(Task(assignee: 7), 7, Member, None));
        Assert.True(TaskVisibility.CanSee(Task(tester: 7), 7, Member, None));
    }

    [Fact]
    public void NonMember_SeesNothing_EvenWhenAssigned()
    {
        Assert.False(TaskVisibility.CanSee(Task(projectId: 2, assignee: 7), 7, Member, ViewAll));
    }

    [Fact]
    public void DeletedOrMissingTask_IsHidden()
    {
        Assert.False(TaskVisibility.CanSee(Task(deleted: true), 7, Member, ViewAll));
        Assert.False(TaskVisibility.CanSee(null!, 7, Member, ViewAll));
    }

    [Fact]
    public void AnonymousUser_SeesNothing()
    {
        Assert.False(TaskVisibility.CanSee(Task(assignee: 0), 0, Member, ViewAll));
    }

    #endregion
}
