using Taskist.Core.Enums;

namespace Taskist.Core.Common.Import;

public sealed class ImportLookups
{
    #region Properties

    public Dictionary<ImportField, Dictionary<string, int?>> Values { get; } = [];

    public int? DefaultTaskTypeId { get; set; }

    public int? DefaultSeverityId { get; set; }

    public int? DefaultStatusId { get; set; }

    public HashSet<int> ReportableTaskTypeIds { get; } = [];

    public Dictionary<int, int> SubModuleModules { get; } = [];

    public Dictionary<int, ImportCustomFieldSpec> CustomFields { get; } = [];

    public Dictionary<string, int> ExistingExternalKeys { get; } = new(StringComparer.OrdinalIgnoreCase);

    public HashSet<int> ExistingTaskIds { get; } = [];

    public HashSet<int> ProjectMemberIds { get; } = [];

    #endregion

    #region Methods

    public void Set(ImportField field, string sourceValue, int? targetId)
    {
        if (!Values.TryGetValue(field, out var map))
        {
            map = [];
            Values[field] = map;
        }

        map[ImportNameMatcher.Normalize(sourceValue)] = targetId;
    }

    public int? Resolve(ImportField field, string? sourceValue)
    {
        var key = ImportNameMatcher.Normalize(sourceValue);
        if (key.Length == 0 || !Values.TryGetValue(field, out var map))
            return null;

        return map.GetValueOrDefault(key);
    }

    #endregion
}
