namespace Taskist.Core.Common.Import;

public static class ImportParentResolver
{
    #region Methods

    public static void Resolve(IReadOnlyList<ImportRow> rows, ImportLookups lookups)
    {
        var byKey = new Dictionary<string, ImportRow>(StringComparer.OrdinalIgnoreCase);
        foreach (var row in rows.Where(x => x.ExternalKey != null))
            byKey.TryAdd(row.ExternalKey!, row);

        foreach (var row in rows.Where(x => x.ParentKey != null))
        {
            var key = row.ParentKey!.Trim();
            if (byKey.TryGetValue(key, out var parentRow))
            {
                if (ReferenceEquals(parentRow, row))
                    row.Error(ImportIssueCode.ParentLoop, null, key);
                else
                    row.ParentRowNumber = parentRow.RowNumber;
            }
            else if (lookups.ExistingExternalKeys.TryGetValue(key, out var existingId))
            {
                row.ParentTaskId = existingId;
            }
            else if (TryTaskNumber(key, out var taskId) && lookups.ExistingTaskIds.Contains(taskId))
            {
                row.ParentTaskId = taskId;
            }
            else
            {
                row.Warn(ImportIssueCode.ParentNotFound, null, key);
            }
        }

        var byNumber = rows.ToDictionary(x => x.RowNumber);
        var looped = rows.Where(x => x.ParentRowNumber != null && InLoop(x, byNumber)).ToList();
        foreach (var row in looped)
        {
            row.Error(ImportIssueCode.ParentLoop, null, row.ParentKey);
            row.ParentRowNumber = null;
        }

        foreach (var row in rows.Where(x => x.ParentRowNumber != null))
        {
            var parent = byNumber[row.ParentRowNumber!.Value];
            if (parent.AlreadyImported)
            {
                row.ParentTaskId = parent.ExistingTaskId;
                row.ParentRowNumber = null;
            }
            else if (parent.HasErrors)
            {
                row.Warn(ImportIssueCode.ParentSkipped, null, row.ParentKey);
                row.ParentRowNumber = null;
            }
        }
    }

    public static bool TryTaskNumber(string value, out int taskId)
    {
        var text = value.Trim().TrimStart('#');
        return int.TryParse(text, System.Globalization.NumberStyles.None, System.Globalization.CultureInfo.InvariantCulture, out taskId) && taskId > 0;
    }

    #endregion

    #region Utilities

    private static bool InLoop(ImportRow start, IReadOnlyDictionary<int, ImportRow> byNumber)
    {
        var current = start;
        for (var steps = 0; steps <= byNumber.Count; steps++)
        {
            if (current.ParentRowNumber is not int next || !byNumber.TryGetValue(next, out var parent))
                return false;
            if (ReferenceEquals(parent, start))
                return true;
            current = parent;
        }

        return false;
    }

    #endregion
}
