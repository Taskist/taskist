using Taskist.Core.Domain.Users;
using Taskist.Core.Domain.WorkItems;

namespace Taskist.Service.WorkItems;

public interface IMentionService
{
    Task<IList<User>> GetCandidatesAsync(Backlog backlog, int currentUserId, string? term, int take = 8);

    Task<IList<User>> ResolveAsync(Backlog backlog, string? comment, int authorId);

    Task<IReadOnlyDictionary<int, string>> GetNamesAsync(IEnumerable<string?> texts);

    Task NotifyAsync(Backlog backlog, IList<User> mentioned, int authorId, string authorName, string excerpt);
}
