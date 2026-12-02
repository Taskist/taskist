using Microsoft.AspNetCore.Mvc.ModelBinding;
using Microsoft.AspNetCore.Mvc.Rendering;
using Taskist.Web.Helpers.Attributes;
using Taskist.Web.Models.Common;

namespace Taskist.Web.Models.Masters;

public class TaskTemplateModel : BaseModel
{
    [LocalizedDisplayName("TaskTemplateModel.Name")]
    public string? Name { get; set; }

    [LocalizedDisplayName("TaskTemplateModel.TaskType")]
    public int? TaskTypeId { get; set; }

    [LocalizedDisplayName("TaskTemplateModel.Description")]
    public string? Description { get; set; }

    [LocalizedDisplayName("TaskTemplateModel.Severity")]
    public int? SeverityId { get; set; }

    [LocalizedDisplayName("TaskTemplateModel.Module")]
    public int? ModuleId { get; set; }

    [LocalizedDisplayName("TaskTemplateModel.Tags")]
    public int[]? TagIds { get; set; }

    [LocalizedDisplayName("TaskTemplateModel.Project")]
    public int? ProjectId { get; set; }

    [LocalizedDisplayName("TaskTemplateModel.Active")]
    public bool? Active { get; set; }

    [BindNever]
    public IList<SelectListItem> AvailableTaskTypes { get; set; } = [];

    [BindNever]
    public IList<SelectListItem> AvailableSeverities { get; set; } = [];

    [BindNever]
    public IList<SelectListItem> AvailableModules { get; set; } = [];

    [BindNever]
    public IList<SelectListItem> AvailableTags { get; set; } = [];

    [BindNever]
    public IList<SelectListItem> AvailableProjects { get; set; } = [];
}
