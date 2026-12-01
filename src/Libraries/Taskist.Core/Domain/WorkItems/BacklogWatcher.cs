using Taskist.Core.Domain.Common;
using Taskist.Core.Domain.Users;

namespace Taskist.Core.Domain.WorkItems;

public class BacklogWatcher : BaseEntity
{
    public int BacklogId { get; set; }

    public int UserId { get; set; }

    public bool Watching { get; set; }

    public int Source { get; set; }

    public DateTime CreatedOn { get; set; }

    public virtual Backlog Backlog { get; set; }

    public virtual User User { get; set; }
}
