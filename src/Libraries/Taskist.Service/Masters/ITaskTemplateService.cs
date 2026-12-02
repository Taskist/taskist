using Taskist.Core.Common;
using Taskist.Core.Domain.Masters;

namespace Taskist.Service.Masters;

public interface ITaskTemplateService
{
    Task<IPagedList<TaskTemplate>> GetPagedListAsync(string search = "", int pageIndex = 0, int pageSize = int.MaxValue,
        string sortColumn = "", string sortDirection = "");

    Task<TaskTemplate> GetByIdAsync(int id);

    Task<bool> NameExistsAsync(string name, int? projectId, int excludeId = 0);

    Task<IReadOnlyList<TaskTemplate>> GetAvailableAsync(int projectId);

    Task InsertAsync(TaskTemplate entity);

    Task UpdateAsync(TaskTemplate entity);

    Task DeleteAsync(TaskTemplate entity);
}
