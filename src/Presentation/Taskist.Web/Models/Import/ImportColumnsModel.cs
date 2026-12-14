using Microsoft.AspNetCore.Mvc.Rendering;

namespace Taskist.Web.Models.Import;

public class ImportColumnsModel
{
    public ImportBatchHeaderModel Batch { get; set; } = new();

    public ImportStepsModel Steps { get; set; } = new();

    public List<ImportColumnRowModel> Columns { get; set; } = [];

    public List<SelectListItem> AvailableTargets { get; set; } = [];

    public List<SelectListItem> AvailableFormats { get; set; } = [];

    public List<SelectListItem> AvailableSheets { get; set; } = [];

    public string? DateFormat { get; set; }

    public string? ErrorMessage { get; set; }
}
