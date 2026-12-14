using Taskist.Core.Domain.Common;
using Taskist.Core.Domain.WorkItems;

namespace Taskist.Core.Domain.Import;

public class BacklogExternalKey : BaseEntity
{
    public int BacklogId { get; set; }

    public int ProjectId { get; set; }

    public string Source { get; set; }

    public string ExternalKey { get; set; }

    public string? Url { get; set; }

    public int? ImportBatchId { get; set; }

    public DateTime CreatedOn { get; set; }

    public virtual Backlog Backlog { get; set; }

    public virtual ImportBatch? ImportBatch { get; set; }
}
