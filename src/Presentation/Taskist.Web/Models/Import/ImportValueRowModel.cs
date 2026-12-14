namespace Taskist.Web.Models.Import;

public class ImportValueRowModel
{
    public string Value { get; set; } = "";

    public int Count { get; set; }

    public string Selected { get; set; } = "";

    public bool Matched { get; set; }
}
