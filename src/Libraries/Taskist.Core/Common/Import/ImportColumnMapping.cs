using Taskist.Core.Enums;

namespace Taskist.Core.Common.Import;

public sealed class ImportColumnMapping
{
    public int Column { get; set; }

    public ImportField? Field { get; set; }

    public int? CustomFieldId { get; set; }

    public ImportTextFormat? Format { get; set; }

    public string? Separator { get; set; }

    public string? DateFormat { get; set; }

    public string? Pattern { get; set; }
}
