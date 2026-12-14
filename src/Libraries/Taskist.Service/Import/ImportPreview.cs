using Taskist.Core.Common.Import;

namespace Taskist.Service.Import;

public sealed class ImportPreview
{
    public IReadOnlyList<ImportRow> Rows { get; init; } = [];

    public int WillCreate => Rows.Count(x => x.WillImport);

    public int AlreadyImported => Rows.Count(x => x.AlreadyImported && !x.HasErrors);

    public int WithErrors => Rows.Count(x => x.HasErrors);

    public int WithWarnings => Rows.Count(x => !x.HasErrors && x.Issues.Count > 0);
}
