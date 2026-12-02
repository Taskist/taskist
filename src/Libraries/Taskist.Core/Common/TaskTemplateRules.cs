using Taskist.Core.Domain.Masters;

namespace Taskist.Core.Common;

public static class TaskTemplateRules
{
    #region Methods

    public static IReadOnlyList<TaskTemplate> AvailableFor(IEnumerable<TaskTemplate> templates, int projectId)
    {
        var usable = templates
            .Where(x => x.Active && !x.Deleted && (x.ProjectId == null || x.ProjectId == projectId))
            .ToList();
        var overridden = usable.Where(x => x.ProjectId != null).Select(x => x.TaskTypeId).ToHashSet();

        return usable
            .Where(x => x.ProjectId != null || !overridden.Contains(x.TaskTypeId))
            .OrderBy(x => x.ProjectId == null ? 1 : 0)
            .ThenBy(x => x.Name, StringComparer.OrdinalIgnoreCase)
            .ThenBy(x => x.Id)
            .ToList();
    }

    public static TaskTemplate? DefaultFor(IEnumerable<TaskTemplate> available, int taskTypeId)
    {
        return available
            .Where(x => x.TaskTypeId == taskTypeId)
            .OrderBy(x => x.ProjectId == null ? 1 : 0)
            .ThenBy(x => x.Name, StringComparer.OrdinalIgnoreCase)
            .ThenBy(x => x.Id)
            .FirstOrDefault();
    }

    public static IReadOnlyList<int> ParseTagIds(string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
            return [];

        return value.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Select(x => int.TryParse(x, out var id) ? id : 0)
            .Where(x => x > 0)
            .Distinct()
            .ToList();
    }

    public static string? FormatTagIds(IEnumerable<int>? ids)
    {
        var list = (ids ?? []).Where(x => x > 0).Distinct().ToList();
        return list.Count == 0 ? null : string.Join(",", list);
    }

    public static bool ModuleFits(int? moduleProjectId, int? templateProjectId)
    {
        return templateProjectId > 0 && (moduleProjectId == null || moduleProjectId == templateProjectId);
    }

    #endregion
}
