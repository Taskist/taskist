using System.Security.Cryptography;
using System.Text;

namespace Taskist.Core.Common.Import;

public sealed class ImportTable
{
    #region Ctor

    public ImportTable(IReadOnlyList<string> headers, IReadOnlyList<IReadOnlyList<string>> rows)
    {
        Headers = headers;
        Rows = rows;
    }

    #endregion

    #region Properties

    public IReadOnlyList<string> Headers { get; }

    public IReadOnlyList<IReadOnlyList<string>> Rows { get; }

    public string Signature
    {
        get
        {
            var joined = string.Join("\u001f", Headers.Select(ImportNameMatcher.Normalize));
            var hash = SHA256.HashData(Encoding.UTF8.GetBytes(joined));
            return Convert.ToHexString(hash, 0, 16);
        }
    }

    #endregion

    #region Methods

    public string Cell(int row, int column)
    {
        if (row < 0 || row >= Rows.Count || column < 0)
            return "";

        var cells = Rows[row];
        return column < cells.Count ? cells[column] ?? "" : "";
    }

    public static ImportTable FromRecords(IReadOnlyList<IReadOnlyList<string>> records)
    {
        if (records.Count == 0)
            return new ImportTable([], []);

        var headers = records[0]
            .Select((h, i) => string.IsNullOrWhiteSpace(h) ? $"Column {i + 1}" : h.Trim())
            .ToList();

        var rows = records
            .Skip(1)
            .Where(r => r.Any(c => !string.IsNullOrWhiteSpace(c)))
            .ToList();

        return new ImportTable(headers, rows);
    }

    #endregion
}
