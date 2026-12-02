using Taskist.Core.Common;
using Taskist.Core.Domain.Masters;

namespace Taskist.Tests.Common;

public class TaskTemplateRulesTests
{
    #region Helpers

    private const int Bug = 3;
    private const int ToDo = 1;

    private static TaskTemplate T(int id, string name, int type, int? project = null, bool active = true, bool deleted = false) =>
        new() { Id = id, Name = name, TaskTypeId = type, ProjectId = project, Active = active, Deleted = deleted };

    #endregion

    #region AvailableFor

    [Fact]
    public void AvailableFor_KeepsSharedAndOwnProject_DropsOtherProjectsInactiveAndDeleted()
    {
        var list = TaskTemplateRules.AvailableFor([
            T(1, "Shared bug", Bug),
            T(2, "Other project", ToDo, project: 9),
            T(3, "Inactive", ToDo, active: false),
            T(4, "Deleted", ToDo, deleted: true),
            T(5, "Own todo", ToDo, project: 1)
        ], projectId: 1);

        Assert.Equal([5, 1], list.Select(x => x.Id));
    }

    [Fact]
    public void AvailableFor_ProjectTemplate_HidesSharedOnesOfTheSameType()
    {
        var list = TaskTemplateRules.AvailableFor([
            T(1, "Shared bug", Bug),
            T(2, "Shared todo", ToDo),
            T(3, "Project bug", Bug, project: 1)
        ], projectId: 1);

        Assert.Equal([3, 2], list.Select(x => x.Id));
    }

    [Fact]
    public void AvailableFor_OtherProjectsOverride_DoesNotHideShared()
    {
        var list = TaskTemplateRules.AvailableFor([T(1, "Shared bug", Bug), T(2, "P2 bug", Bug, project: 2)], projectId: 1);

        Assert.Equal([1], list.Select(x => x.Id));
    }

    #endregion

    #region DefaultFor

    [Fact]
    public void DefaultFor_PrefersProjectTemplate_ThenName()
    {
        var available = new[] { T(1, "B shared", Bug), T(2, "Z project", Bug, project: 1), T(3, "A project", Bug, project: 1) };

        Assert.Equal(3, TaskTemplateRules.DefaultFor(available, Bug)!.Id);
    }

    [Fact]
    public void DefaultFor_NoTemplateForType_IsNull()
    {
        Assert.Null(TaskTemplateRules.DefaultFor([T(1, "Bug", Bug)], ToDo));
    }

    #endregion

    #region Tags and modules

    [Theory]
    [InlineData(null, new int[0])]
    [InlineData("", new int[0])]
    [InlineData("3, 1,3,x,0,-2", new[] { 3, 1 })]
    public void ParseTagIds_IgnoresJunkAndDuplicates(string? value, int[] expected)
    {
        Assert.Equal(expected, TaskTemplateRules.ParseTagIds(value));
    }

    [Fact]
    public void FormatTagIds_RoundTrips_AndEmptyIsNull()
    {
        Assert.Equal("4,2", TaskTemplateRules.FormatTagIds([4, 2, 4, 0]));
        Assert.Null(TaskTemplateRules.FormatTagIds([]));
        Assert.Equal([4, 2], TaskTemplateRules.ParseTagIds(TaskTemplateRules.FormatTagIds([4, 2])));
    }

    [Theory]
    [InlineData(null, 1, true)]
    [InlineData(1, 1, true)]
    [InlineData(2, 1, false)]
    [InlineData(null, null, false)]
    [InlineData(1, null, false)]
    public void ModuleFits_OnlyOnProjectTemplates_WithSharedOrSameProjectModule(int? moduleProject, int? templateProject, bool fits)
    {
        Assert.Equal(fits, TaskTemplateRules.ModuleFits(moduleProject, templateProject));
    }

    #endregion
}
