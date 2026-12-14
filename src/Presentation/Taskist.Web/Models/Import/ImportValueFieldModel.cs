using Microsoft.AspNetCore.Mvc.Rendering;

namespace Taskist.Web.Models.Import;

public class ImportValueFieldModel
{
    public string Field { get; set; } = "";

    public string Label { get; set; } = "";

    public bool Required { get; set; }

    public bool CanCreate { get; set; }

    public int Unmatched { get; set; }

    public List<SelectListItem> Options { get; set; } = [];

    public List<ImportValueRowModel> Values { get; set; } = [];
}
