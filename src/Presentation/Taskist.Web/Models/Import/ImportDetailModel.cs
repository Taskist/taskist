namespace Taskist.Web.Models.Import;

public class ImportDetailModel
{
    public ImportBatchHeaderModel Batch { get; set; } = new();

    public int Status { get; set; }

    public string StatusText { get; set; } = "";

    public bool Active { get; set; }

    public int ProcessedRows { get; set; }

    public int CreatedCount { get; set; }

    public int SkippedCount { get; set; }

    public int ErrorCount { get; set; }

    public string? LastError { get; set; }

    public string CreatedBy { get; set; } = "";

    public DateTime CreatedOn { get; set; }

    public DateTime? CompletedOn { get; set; }

    public DateTime? UndoneOn { get; set; }

    public bool HasErrorReport { get; set; }

    public bool CanUndo { get; set; }

    public DateTime? UndoUntil { get; set; }

    public int ChangedSinceImport { get; set; }

    public bool CanCancel { get; set; }

    public string? ResumeUrl { get; set; }

    public string? BacklogUrl { get; set; }
}
