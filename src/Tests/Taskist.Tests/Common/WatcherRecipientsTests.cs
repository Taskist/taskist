using Taskist.Core.Common;
using Taskist.Core.Domain.WorkItems;

namespace Taskist.Tests.Common;

public class WatcherRecipientsTests
{
    #region Helpers

    private static BacklogWatcher Row(int userId, bool watching) => new() { UserId = userId, Watching = watching };

    #endregion

    #region Implicit

    [Fact]
    public void Implicit_IsCreatorAssigneeAndTester_WithoutBlanksOrDuplicates()
    {
        Assert.Equal([1, 2, 3], WatcherRecipients.Implicit(1, 2, 3));
        Assert.Equal([1], WatcherRecipients.Implicit(1, null, 1));
        Assert.Equal([4], WatcherRecipients.Implicit(4, 0, null));
    }

    #endregion

    #region IsWatching

    [Fact]
    public void IsWatching_ImplicitWatcherWithoutRow_IsWatching()
    {
        Assert.True(WatcherRecipients.IsWatching(2, [1, 2], []));
    }

    [Fact]
    public void IsWatching_OptOutRow_WinsOverImplicit()
    {
        Assert.False(WatcherRecipients.IsWatching(2, [1, 2], [Row(2, false)]));
    }

    [Fact]
    public void IsWatching_ExplicitRow_WatchesWithoutBeingImplicit()
    {
        Assert.True(WatcherRecipients.IsWatching(9, [1], [Row(9, true)]));
        Assert.False(WatcherRecipients.IsWatching(8, [1], [Row(9, true)]));
    }

    #endregion

    #region Watchers

    [Fact]
    public void Watchers_CombinesImplicitAndExplicit_MinusOptOuts()
    {
        var list = WatcherRecipients.Watchers([1, 2, 3], [Row(5, true), Row(2, false), Row(6, false)]);

        Assert.Equal([1, 3, 5], list);
    }

    #endregion

    #region Resolve

    [Fact]
    public void Resolve_NeverIncludesTheActor()
    {
        var ids = WatcherRecipients.Resolve([1, 2], [Row(3, true)], actorId: 2);

        Assert.Equal([1, 3], ids);
    }

    [Fact]
    public void Resolve_AlsoNotify_AddsPreviousAssignee_ButRespectsOptOut()
    {
        Assert.Equal([1, 7], WatcherRecipients.Resolve([1], [], actorId: null, alsoNotify: [7]));
        Assert.Equal([1], WatcherRecipients.Resolve([1], [Row(7, false)], actorId: null, alsoNotify: [7]));
    }

    [Fact]
    public void Resolve_Skip_RemovesNewAssignee()
    {
        var ids = WatcherRecipients.Resolve([1, 4], [], actorId: 9, skip: [4]);

        Assert.Equal([1], ids);
    }

    [Fact]
    public void Resolve_OnlyTheActorWatching_ReturnsNobody()
    {
        Assert.Empty(WatcherRecipients.Resolve([5], [Row(5, true)], actorId: 5));
    }

    [Fact]
    public void Resolve_IgnoresInvalidIdsAndDuplicates()
    {
        var ids = WatcherRecipients.Resolve([0, 3, 3], [Row(3, true), Row(-1, true)], actorId: null, alsoNotify: [3, 0]);

        Assert.Equal([3], ids);
    }

    #endregion
}
