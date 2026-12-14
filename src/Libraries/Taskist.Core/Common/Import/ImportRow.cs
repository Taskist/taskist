using Taskist.Core.Enums;

namespace Taskist.Core.Common.Import;

public sealed class ImportRow
{
    #region Properties

    public int RowNumber { get; init; }

    public string Title { get; set; } = "";

    public ImportRichText? Description { get; set; }

    public ImportRichText? RootCause { get; set; }

    public ImportRichText? Resolution { get; set; }

    public int TaskTypeId { get; set; }

    public int SeverityId { get; set; }

    public int StatusId { get; set; }

    public int? ModuleId { get; set; }

    public int? SubModuleId { get; set; }

    public int? ReporterId { get; set; }

    public int? ReleaseId { get; set; }

    public int? AssigneeId { get; set; }

    public int? TesterId { get; set; }

    public List<int> TagIds { get; } = [];

    public DateOnly? DueDate { get; set; }

    public DateOnly? PlannedStartDate { get; set; }

    public DateTime? CreatedOn { get; set; }

    public string? ParentKey { get; set; }

    public int? ParentTaskId { get; set; }

    public int? ParentRowNumber { get; set; }

    public string? ExternalKey { get; set; }

    public string? ExternalUrl { get; set; }

    public List<ImportComment> Comments { get; } = [];

    public Dictionary<int, string> CustomValues { get; } = [];

    public List<ImportIssue> Issues { get; } = [];

    public int? ExistingTaskId { get; set; }

    public bool AlreadyImported => ExistingTaskId != null;

    public bool HasErrors => Issues.Any(x => x.Level == ImportIssueLevel.Error);

    public bool WillImport => !HasErrors && !AlreadyImported;

    #endregion

    #region Methods

    public void Error(string code, string? column = null, string? value = null)
    {
        Issues.Add(new ImportIssue(RowNumber, ImportIssueLevel.Error, code, column, value));
    }

    public void Warn(string code, string? column = null, string? value = null)
    {
        Issues.Add(new ImportIssue(RowNumber, ImportIssueLevel.Warning, code, column, value));
    }

    #endregion
}
