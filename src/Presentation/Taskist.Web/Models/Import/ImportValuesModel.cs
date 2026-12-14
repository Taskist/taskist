using Microsoft.AspNetCore.Mvc.Rendering;

namespace Taskist.Web.Models.Import;

public class ImportValuesModel
{
    public ImportBatchHeaderModel Batch { get; set; } = new();

    public ImportStepsModel Steps { get; set; } = new();

    public List<ImportValueFieldModel> Fields { get; set; } = [];

    public List<SelectListItem> AvailableTaskTypes { get; set; } = [];

    public List<SelectListItem> AvailableSeverities { get; set; } = [];

    public List<SelectListItem> AvailableStatuses { get; set; } = [];

    public bool TagImported { get; set; }

    public string? ImportTag { get; set; }

    public string? ErrorMessage { get; set; }
}
