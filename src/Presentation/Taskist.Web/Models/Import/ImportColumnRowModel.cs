namespace Taskist.Web.Models.Import;

public class ImportColumnRowModel
{
    public int Index { get; set; }

    public string Header { get; set; } = "";

    public List<string> Samples { get; set; } = [];

    public string Target { get; set; } = "";

    public string? Format { get; set; }

    public string? Separator { get; set; }

    public string? DateFormat { get; set; }

    public string? Pattern { get; set; }
}
