using FluentValidation;
using Taskist.Core.Common;
using Taskist.Service.Localization;
using Taskist.Service.Masters;
using Taskist.Web.Helpers.Extensions;
using Taskist.Web.Models.Masters;

namespace Taskist.Web.Helpers.Validators.Masters;

public class TaskTemplateValidator : AbstractValidator<TaskTemplateModel>
{
    public TaskTemplateValidator(ILocalizationService localizationService,
        ITaskTemplateService taskTemplateService,
        IModuleService moduleService)
    {
        RuleFor(r => r.Name)
            .NotEmpty().WithMessage(localizationService.GetResource("TaskTemplateModel.Name.RequiredMsg"))
            .MaximumLength(100).WithMessage(localizationService.GetResource("TaskTemplateModel.Name.MaxLengthMsg"))
            .MustAwait(async (x, name) => !await taskTemplateService.NameExistsAsync(name, x.ProjectId, x.Id))
            .WithMessage(localizationService.GetResource("TaskTemplateModel.Name.UniqueMsg"));

        RuleFor(r => r.TaskTypeId)
            .NotNull().WithMessage(localizationService.GetResource("TaskTemplateModel.TaskType.RequiredMsg"))
            .GreaterThan(0).WithMessage(localizationService.GetResource("TaskTemplateModel.TaskType.RequiredMsg"));

        RuleFor(r => r.Description)
            .MaximumLength(20000).WithMessage(localizationService.GetResource("TaskTemplateModel.Description.MaxLengthMsg"));

        RuleFor(r => r.ModuleId)
            .MustAwait(async (x, moduleId) =>
            {
                if (!(moduleId > 0))
                    return true;

                var module = await moduleService.GetByIdAsync(moduleId.Value);
                return module != null && TaskTemplateRules.ModuleFits(module.ProjectId, x.ProjectId);
            })
            .WithMessage(localizationService.GetResource("TaskTemplateModel.Module.ProjectMsg"));
    }
}
