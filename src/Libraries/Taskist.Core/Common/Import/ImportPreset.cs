using Taskist.Core.Enums;

namespace Taskist.Core.Common.Import;

public sealed class ImportPreset
{
    #region Properties

    public string Name { get; set; } = "";

    public string DisplayName { get; set; } = "";

    public string Source { get; set; } = "csv";

    public string FileType { get; set; } = "table";

    public List<string> Detect { get; set; } = [];

    public string? DateFormat { get; set; }

    public Dictionary<string, Column> Columns { get; set; } = [];

    public Dictionary<ImportField, Dictionary<string, string>> Values { get; set; } = [];

    #endregion

    #region Nested

    public sealed class Column
    {
        public ImportField Field { get; set; }

        public ImportTextFormat? Format { get; set; }

        public string? Separator { get; set; }

        public string? DateFormat { get; set; }

        public string? Pattern { get; set; }
    }

    #endregion
}
