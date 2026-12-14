namespace Taskist.Service.Import;

public sealed class ImportValueChoice
{
    public string Value { get; set; } = "";

    public int Count { get; set; }

    public int? TargetId { get; set; }

    public bool Create { get; set; }

    public bool Matched { get; set; }
}
