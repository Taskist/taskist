using Microsoft.AspNetCore.Mvc.Rendering;

namespace Taskist.Web.Models.Import;

public class ImportUploadModel
{
    public int? ProjectId { get; set; }

    public List<SelectListItem> AvailableProjects { get; set; } = [];

    public int? MaxFileMegabytes { get; set; }

    public int? MaxRows { get; set; }

    public List<string> Presets { get; set; } = [];

    public string? ErrorMessage { get; set; }
}
