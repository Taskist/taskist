using Taskist.Core.Common.Import;
using Taskist.Core.Enums;

namespace Taskist.Service.Import;

public sealed class ImportCatalog
{
    #region Fields

    public static readonly ImportField[] LookupFields =
    [
        ImportField.TaskType, ImportField.Severity, ImportField.Status, ImportField.Module, ImportField.SubModule,
        ImportField.Reporter, ImportField.Release, ImportField.Assignee, ImportField.Tester, ImportField.Tags
    ];

    public static readonly ImportField[] RequiredFields = [ImportField.TaskType, ImportField.Severity, ImportField.Status];

    public static readonly ImportField[] CreatableFields = [ImportField.Module, ImportField.Reporter, ImportField.Tags];

    #endregion

    #region Properties

    public int ProjectId { get; init; }

    public Dictionary<ImportField, List<ImportOption>> Options { get; } = [];

    public HashSet<int> ReportableTaskTypeIds { get; } = [];

    public int? DefaultTaskTypeId { get; set; }

    public int? DefaultSeverityId { get; set; }

    public int? DefaultStatusId { get; set; }

    public Dictionary<int, int> SubModuleModules { get; } = [];

    public List<ImportCustomFieldSpec> CustomFields { get; } = [];

    public HashSet<int> MemberIds { get; } = [];

    public List<ImportUserCandidate> Users { get; } = [];

    #endregion

    #region Methods

    public IReadOnlyList<ImportOption> OptionsFor(ImportField field)
    {
        var key = field == ImportField.Tester ? ImportField.Assignee : field;
        return Options.TryGetValue(key, out var list) ? list : [];
    }

    public bool IsValidTarget(ImportField field, int id)
    {
        return OptionsFor(field).Any(x => x.Id == id);
    }

    public string? NameOf(ImportField field, int? id)
    {
        return id == null ? null : OptionsFor(field).FirstOrDefault(x => x.Id == id)?.Name;
    }

    #endregion
}
