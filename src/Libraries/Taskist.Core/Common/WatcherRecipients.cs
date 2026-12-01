using Taskist.Core.Domain.WorkItems;

namespace Taskist.Core.Common;

public static class WatcherRecipients
{
    #region Methods

    public static IReadOnlyList<int> Implicit(int createdById, int? assigneeId, int? testerId)
    {
        return new[] { createdById, assigneeId ?? 0, testerId ?? 0 }
            .Where(x => x > 0)
            .Distinct()
            .ToList();
    }

    public static bool IsWatching(int userId, IEnumerable<int> implicitWatchers, IEnumerable<BacklogWatcher> rows)
    {
        var row = rows.FirstOrDefault(x => x.UserId == userId);
        if (row != null)
            return row.Watching;

        return implicitWatchers.Contains(userId);
    }

    public static IReadOnlyList<int> Watchers(IEnumerable<int> implicitWatchers, IEnumerable<BacklogWatcher> rows)
    {
        var list = rows.ToList();
        var optedOut = list.Where(x => !x.Watching).Select(x => x.UserId).ToHashSet();

        return implicitWatchers
            .Concat(list.Where(x => x.Watching).Select(x => x.UserId))
            .Where(x => x > 0 && !optedOut.Contains(x))
            .Distinct()
            .OrderBy(x => x)
            .ToList();
    }

    public static IReadOnlyList<int> Resolve(IEnumerable<int> implicitWatchers, IEnumerable<BacklogWatcher> rows, int? actorId,
        IEnumerable<int>? alsoNotify = null, IEnumerable<int>? skip = null)
    {
        var list = rows.ToList();
        var optedOut = list.Where(x => !x.Watching).Select(x => x.UserId).ToHashSet();
        var skipped = (skip ?? []).ToHashSet();

        return implicitWatchers
            .Concat(list.Where(x => x.Watching).Select(x => x.UserId))
            .Concat(alsoNotify ?? [])
            .Where(x => x > 0 && x != actorId && !optedOut.Contains(x) && !skipped.Contains(x))
            .Distinct()
            .OrderBy(x => x)
            .ToList();
    }

    #endregion
}
