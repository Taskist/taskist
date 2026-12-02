using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Taskist.Core.Common;
using Taskist.Core.Domain.Masters;
using Taskist.Core.Enums;
using Taskist.Service.Localization;
using Taskist.Service.Masters;
using Taskist.Service.Messages;
using Taskist.Service.Security;
using Taskist.Service.Users;
using Taskist.Web.Controllers.Common;
using Taskist.Web.Helpers.Attributes;
using Taskist.Web.Models.Common;
using Taskist.Web.Models.Datatable;
using Taskist.Web.Models.Masters;

namespace Taskist.Web.Controllers.Masters;

[CheckPermission(nameof(PermissionProvider.ManageTaskTemplate))]
public class TaskTemplateController : BaseController
{
    #region Fields

    protected readonly ITaskTemplateService _taskTemplateService;
    protected readonly ITaskTypeService _taskTypeService;
    protected readonly ISeverityService _severityService;
    protected readonly IModuleService _moduleService;
    protected readonly ITagService _tagService;
    protected readonly IUserService _userService;
    protected readonly ILocalizationService _localizationService;
    protected readonly INotificationService _notificationService;

    #endregion

    #region Ctor

    public TaskTemplateController(ITaskTemplateService taskTemplateService,
        ITaskTypeService taskTypeService,
        ISeverityService severityService,
        IModuleService moduleService,
        ITagService tagService,
        IUserService userService,
        ILocalizationService localizationService,
        INotificationService notificationService)
    {
        _taskTemplateService = taskTemplateService;
        _taskTypeService = taskTypeService;
        _severityService = severityService;
        _moduleService = moduleService;
        _tagService = tagService;
        _userService = userService;
        _localizationService = localizationService;
        _notificationService = notificationService;
    }

    #endregion

    #region Actions

    public IActionResult Index()
    {
        return View();
    }

    public async Task<IActionResult> Create()
    {
        var model = new TaskTemplateModel { Active = true };
        await InitModelAsync(model, null);

        return View(model);
    }

    [HttpPost]
    public async Task<IActionResult> Create(TaskTemplateModel model)
    {
        if (ModelState.IsValid)
        {
            var entity = new TaskTemplate();
            Apply(model, entity);
            await _taskTemplateService.InsertAsync(entity);

            _notificationService.SuccessNotification(await _localizationService.GetResourceAsync("Message.SaveSuccess"));
            return RedirectToAction("Index");
        }

        await InitModelAsync(model, null);
        return View(model);
    }

    public async Task<IActionResult> Edit(int id)
    {
        var entity = await _taskTemplateService.GetByIdAsync(id);
        if (entity == null || entity.Deleted)
            return NoData();

        var model = ToModel(entity);
        await InitModelAsync(model, entity);

        return View(model);
    }

    [HttpPost]
    public async Task<IActionResult> Edit(TaskTemplateModel model)
    {
        var entity = await _taskTemplateService.GetByIdAsync(model.Id);
        if (entity == null || entity.Deleted)
            return NoData();

        if (ModelState.IsValid)
        {
            Apply(model, entity);
            await _taskTemplateService.UpdateAsync(entity);

            _notificationService.SuccessNotification(await _localizationService.GetResourceAsync("Message.UpdateSuccess"));
            return RedirectToAction("Index");
        }

        await InitModelAsync(model, entity);
        return View(model);
    }

    [HttpPost]
    public async Task<IActionResult> Delete(int id)
    {
        var entity = await _taskTemplateService.GetByIdAsync(id);
        if (entity == null)
            return Json(new JsonResponseModel
            {
                Status = HttpStatusCode.NoData,
                Message = await _localizationService.GetResourceAsync("FormNoData.Description")
            });

        await _taskTemplateService.DeleteAsync(entity);

        return Json(new JsonResponseModel
        {
            Status = HttpStatusCode.Success,
            Message = await _localizationService.GetResourceAsync("Message.DeleteSuccess")
        });
    }

    #endregion

    #region Data

    [HttpPost]
    public async Task<IActionResult> DataRead(DataTableRequest request)
    {
        var data = await _taskTemplateService.GetPagedListAsync(request.SearchValue, request.Start,
            request.Length, request.SortColumn, request.SortDirection);
        var allProjects = await _localizationService.GetResourceAsync("TaskTemplateModel.AllProjects");

        return Json(new
        {
            request.Draw,
            data = data.Select(x => new
            {
                x.Id,
                x.Name,
                TaskType = x.TaskType?.Name,
                Project = x.Project?.Name ?? allProjects,
                x.Active
            }),
            recordsFiltered = data.TotalCount,
            recordsTotal = data.TotalCount
        });
    }

    #endregion

    #region Helper

    private static TaskTemplateModel ToModel(TaskTemplate entity) => new()
    {
        Id = entity.Id,
        Name = entity.Name,
        TaskTypeId = entity.TaskTypeId,
        Description = entity.Description,
        SeverityId = entity.SeverityId,
        ModuleId = entity.ModuleId,
        TagIds = TaskTemplateRules.ParseTagIds(entity.DefaultTagIds).ToArray(),
        ProjectId = entity.ProjectId,
        Active = entity.Active
    };

    private static void Apply(TaskTemplateModel model, TaskTemplate entity)
    {
        entity.Name = model.Name!.Trim();
        entity.TaskTypeId = model.TaskTypeId ?? 0;
        entity.Description = model.Description;
        entity.SeverityId = model.SeverityId > 0 ? model.SeverityId : null;
        entity.ProjectId = model.ProjectId > 0 ? model.ProjectId : null;
        entity.ModuleId = model.ModuleId > 0 && entity.ProjectId > 0 ? model.ModuleId : null;
        entity.DefaultTagIds = TaskTemplateRules.FormatTagIds(model.TagIds);
        entity.Active = model.Active == true;
    }

    private async Task InitModelAsync(TaskTemplateModel model, TaskTemplate? current)
    {
        foreach (var type in await _taskTypeService.GetAllActiveAsync())
            model.AvailableTaskTypes.Add(new SelectListItem(type.Name, type.Id.ToString(), type.Id == model.TaskTypeId));
        if (current?.TaskType != null && model.AvailableTaskTypes.All(x => x.Value != current.TaskTypeId.ToString()))
            model.AvailableTaskTypes.Add(new SelectListItem(current.TaskType.Name, current.TaskTypeId.ToString(), current.TaskTypeId == model.TaskTypeId));

        model.AvailableSeverities.Add(new SelectListItem(await _localizationService.GetResourceAsync("TaskTemplateModel.None"), ""));
        foreach (var severity in await _severityService.GetAllActiveAsync())
            model.AvailableSeverities.Add(new SelectListItem(severity.Name, severity.Id.ToString(), severity.Id == model.SeverityId));
        if (current?.Severity != null && model.AvailableSeverities.All(x => x.Value != current.SeverityId.ToString()))
            model.AvailableSeverities.Add(new SelectListItem(current.Severity.Name, current.SeverityId.ToString(), current.SeverityId == model.SeverityId));

        model.AvailableProjects.Add(new SelectListItem(await _localizationService.GetResourceAsync("TaskTemplateModel.AllProjects"), ""));
        foreach (var project in await _userService.GetAllAccessibleProjects(UserId))
            model.AvailableProjects.Add(new SelectListItem(project.Name, project.Id.ToString(), project.Id == model.ProjectId));
        if (current?.Project != null && model.AvailableProjects.All(x => x.Value != current.ProjectId.ToString()))
            model.AvailableProjects.Add(new SelectListItem(current.Project.Name, current.ProjectId.ToString(), current.ProjectId == model.ProjectId));

        model.AvailableModules.Add(new SelectListItem(await _localizationService.GetResourceAsync("TaskTemplateModel.None"), ""));
        if (model.ProjectId > 0)
        {
            foreach (var module in await _moduleService.GetAllActiveByProjectAsync(model.ProjectId.Value))
                model.AvailableModules.Add(new SelectListItem(module.Name, module.Id.ToString(), module.Id == model.ModuleId));
        }
        if (current?.Module != null && model.AvailableModules.All(x => x.Value != current.ModuleId.ToString()))
            model.AvailableModules.Add(new SelectListItem(current.Module.Name, current.ModuleId.ToString(), current.ModuleId == model.ModuleId));

        var selectedTags = (model.TagIds ?? []).ToHashSet();
        foreach (var tag in await _tagService.GetAllActiveAsync())
            model.AvailableTags.Add(new SelectListItem(tag.Name, tag.Id.ToString(), selectedTags.Contains(tag.Id)));
    }

    #endregion
}
