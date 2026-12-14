using Taskist.Core.Domain.Common;
using Taskist.Core.Domain.Masters;
using Taskist.Core.Domain.Users;

namespace Taskist.Core.Domain.Import;

public class ImportBatch : BaseEntity
{
    public int ProjectId { get; set; }

    public string FileName { get; set; }

    public int? FileDocumentId { get; set; }

    public string? Preset { get; set; }

    public string Source { get; set; }

    public string? MappingJson { get; set; }

    public string? HeaderSignature { get; set; }

    public int Status { get; set; }

    public int TotalRows { get; set; }

    public int ProcessedRows { get; set; }

    public int CreatedCount { get; set; }

    public int SkippedCount { get; set; }

    public int ErrorCount { get; set; }

    public int? ErrorReportDocumentId { get; set; }

    public string? LastError { get; set; }

    public int CreatedById { get; set; }

    public DateTime CreatedOn { get; set; }

    public DateTime? StartedOn { get; set; }

    public DateTime? CompletedOn { get; set; }

    public DateTime? UndoneOn { get; set; }

    public virtual Project Project { get; set; }

    public virtual User CreatedBy { get; set; }
}
