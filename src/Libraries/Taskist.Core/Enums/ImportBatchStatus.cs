namespace Taskist.Core.Enums;

public enum ImportBatchStatus
{
    Draft = 1,
    Validated,
    Queued,
    Running,
    Completed,
    Failed,
    Cancelled,
    Undone
}
