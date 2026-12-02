using Microsoft.EntityFrameworkCore;
using Taskist.Core.Common;
using Taskist.Core.Domain.Masters;
using Taskist.Core.Extensions;
using Taskist.Data.Repository;

namespace Taskist.Service.Masters;

public class TaskTemplateService : ITaskTemplateService
{
    #region Fields

    protected readonly IRepository<TaskTemplate> _taskTemplateRepository;

    #endregion

    #region Ctor

    public TaskTemplateService(IRepository<TaskTemplate> taskTemplateRepository)
    {
        _taskTemplateRepository = taskTemplateRepository;
    }

    #endregion

    #region Methods

    public async Task<IPagedList<TaskTemplate>> GetPagedListAsync(string search = "", int pageIndex = 0,
        int pageSize = int.MaxValue, string sortColumn = "", string sortDirection = "")
    {
        return await _taskTemplateRepository.GetAllPagedAsync(query =>
        {
            query = query.Where(x => !x.Deleted);
            query = query.ApplySafeSort(sortColumn, sortDirection);

            if (!string.IsNullOrWhiteSpace(search))
                query = query.Where(c => c.Name.Contains(search));

            return query;
        }, pageIndex, pageSize);
    }

    public async Task<TaskTemplate> GetByIdAsync(int id)
    {
        return id == 0 ? null : await _taskTemplateRepository.GetByIdAsync(id);
    }

    public async Task<bool> NameExistsAsync(string name, int? projectId, int excludeId = 0)
    {
        if (string.IsNullOrWhiteSpace(name))
            return false;

        var trimmed = name.Trim();
        return await _taskTemplateRepository.Table
            .AnyAsync(x => !x.Deleted && x.Id != excludeId && x.Name == trimmed && x.ProjectId == projectId);
    }

    public async Task<IReadOnlyList<TaskTemplate>> GetAvailableAsync(int projectId)
    {
        var templates = await _taskTemplateRepository.Table
            .Where(x => x.Active && !x.Deleted && (x.ProjectId == null || x.ProjectId == projectId))
            .ToListAsync();

        return TaskTemplateRules.AvailableFor(templates, projectId);
    }

    public async Task InsertAsync(TaskTemplate entity)
    {
        ArgumentNullException.ThrowIfNull(entity);
        await _taskTemplateRepository.InsertAsync(entity);
    }

    public async Task UpdateAsync(TaskTemplate entity)
    {
        ArgumentNullException.ThrowIfNull(entity);
        await _taskTemplateRepository.UpdateAsync(entity);
    }

    public async Task DeleteAsync(TaskTemplate entity)
    {
        ArgumentNullException.ThrowIfNull(entity);
        await _taskTemplateRepository.DeleteAsync(entity);
    }

    #endregion
}
