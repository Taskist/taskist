using Taskist.Core.Enums;

namespace Taskist.Core.Common.Import;

public sealed class ImportValueMapping
{
    public ImportField Field { get; set; }

    public string Value { get; set; } = "";

    public int? TargetId { get; set; }

    public bool Create { get; set; }
}
