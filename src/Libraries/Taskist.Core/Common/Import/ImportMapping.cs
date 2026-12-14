using Taskist.Core.Enums;

namespace Taskist.Core.Common.Import;

public sealed class ImportMapping
{
    #region Properties

    public string Source { get; set; } = "csv";

    public string? DateFormat { get; set; }

    public int Sheet { get; set; }

    public List<ImportColumnMapping> Columns { get; set; } = [];

    public List<ImportValueMapping> Values { get; set; } = [];

    public int? DefaultTaskTypeId { get; set; }

    public int? DefaultSeverityId { get; set; }

    public int? DefaultStatusId { get; set; }

    public bool TagImported { get; set; }

    public string? ImportTag { get; set; }

    #endregion

    #region Methods

    public IReadOnlyList<ImportColumnMapping> ColumnsFor(ImportField field)
    {
        return Columns.Where(x => x.Field == field).OrderBy(x => x.Column).ToList();
    }

    public bool Has(ImportField field)
    {
        return Columns.Any(x => x.Field == field);
    }

    #endregion
}
