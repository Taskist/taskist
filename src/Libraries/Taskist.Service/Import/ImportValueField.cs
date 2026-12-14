using Taskist.Core.Enums;

namespace Taskist.Service.Import;

public sealed class ImportValueField
{
    public ImportField Field { get; set; }

    public bool Required { get; set; }

    public bool CanCreate { get; set; }

    public IReadOnlyList<ImportOption> Options { get; set; } = [];

    public List<ImportValueChoice> Values { get; set; } = [];
}
