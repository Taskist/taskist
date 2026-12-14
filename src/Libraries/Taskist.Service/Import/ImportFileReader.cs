using System.Globalization;
using ClosedXML.Excel;
using Microsoft.Extensions.Logging;
using Taskist.Core.Common.Import;
using Taskist.Core.Configuration;

namespace Taskist.Service.Import;

public class ImportFileReader : IImportFileReader
{
    #region Fields

    public const string Csv = "csv";
    public const string Excel = "xlsx";
    public const string Trello = "trello";

    protected readonly ImportOptions _options;
    protected readonly ILogger<ImportFileReader> _logger;

    #endregion

    #region Ctor

    public ImportFileReader(ImportOptions options, ILogger<ImportFileReader> logger)
    {
        _options = options;
        _logger = logger;
    }

    #endregion

    #region Methods

    public ImportFileResult Read(byte[] data, string fileName, int sheet = 0)
    {
        ArgumentNullException.ThrowIfNull(data);

        if (data.Length == 0)
            return ImportFileResult.Fail(ImportErrorCode.Empty);

        if (data.Length > _options.MaxFileMegabytes * 1024L * 1024L)
            return ImportFileResult.Fail(ImportErrorCode.FileTooLarge);

        var extension = Path.GetExtension(fileName ?? "").ToLowerInvariant();
        try
        {
            var result = extension switch
            {
                ".csv" or ".txt" or ".tsv" => ReadCsv(data),
                ".xlsx" => IsZip(data) ? ReadExcel(data, sheet) : ImportFileResult.Fail(ImportErrorCode.FileType),
                ".json" => ReadTrello(data),
                _ => ImportFileResult.Fail(ImportErrorCode.FileType)
            };

            return result.Table == null ? result : CheckLimits(result);
        }
        catch (Exception ex) when (ex is not OutOfMemoryException)
        {
            _logger.LogWarning(ex, "Import file {FileName} could not be read.", fileName);
            return ImportFileResult.Fail(ImportErrorCode.Unreadable);
        }
    }

    #endregion

    #region Utilities

    private ImportFileResult CheckLimits(ImportFileResult result)
    {
        var table = result.Table!;
        if (table.Headers.Count == 0 || table.Rows.Count == 0)
            return ImportFileResult.Fail(ImportErrorCode.Empty);
        if (table.Rows.Count > _options.MaxRows)
            return ImportFileResult.Fail(ImportErrorCode.TooManyRows);
        if (table.Headers.Count > _options.MaxColumns)
            return ImportFileResult.Fail(ImportErrorCode.TooManyColumns);

        return result;
    }

    private static ImportFileResult ReadCsv(byte[] data)
    {
        var text = ImportTextDecoder.Decode(data);
        var records = CsvParser.Parse(text, CsvParser.DetectDelimiter(text));
        return new ImportFileResult(ImportTable.FromRecords(records), Csv, [], null);
    }

    private static ImportFileResult ReadTrello(byte[] data)
    {
        var text = ImportTextDecoder.Decode(data);
        if (!TrelloBoardReader.LooksLikeBoard(text))
            return ImportFileResult.Fail(ImportErrorCode.NotTrelloBoard);

        return new ImportFileResult(TrelloBoardReader.Read(text), Trello, [], null);
    }

    private ImportFileResult ReadExcel(byte[] data, int sheet)
    {
        using var stream = new MemoryStream(data, false);
        using var workbook = new XLWorkbook(stream);

        var sheets = workbook.Worksheets.Select(x => x.Name).ToList();
        if (sheets.Count == 0)
            return ImportFileResult.Fail(ImportErrorCode.Empty);

        var worksheet = workbook.Worksheet(Math.Clamp(sheet, 0, sheets.Count - 1) + 1);
        var range = worksheet.RangeUsed();
        if (range == null)
            return ImportFileResult.Fail(ImportErrorCode.Empty);

        var rowCount = range.RowCount();
        var columnCount = range.ColumnCount();
        if (rowCount - 1 > _options.MaxRows)
            return ImportFileResult.Fail(ImportErrorCode.TooManyRows);
        if (columnCount > _options.MaxColumns)
            return ImportFileResult.Fail(ImportErrorCode.TooManyColumns);

        var records = new List<IReadOnlyList<string>>(rowCount);
        foreach (var row in range.Rows())
        {
            var cells = new List<string>(columnCount);
            for (var c = 1; c <= columnCount; c++)
                cells.Add(CellText(row.Cell(c)));
            records.Add(cells);
        }

        return new ImportFileResult(ImportTable.FromRecords(records), Excel, sheets, null);
    }

    private static string CellText(IXLCell cell)
    {
        if (cell.IsEmpty())
            return "";

        var value = cell.Value;
        if (value.IsDateTime)
        {
            var date = value.GetDateTime();
            return date.TimeOfDay == TimeSpan.Zero
                ? date.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture)
                : date.ToString("yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture);
        }

        if (value.IsNumber)
            return value.GetNumber().ToString(CultureInfo.InvariantCulture);

        if (value.IsBoolean)
            return value.GetBoolean() ? "true" : "false";

        return value.IsError ? "" : cell.GetString();
    }

    private static bool IsZip(byte[] data) => data.Length > 4 && data[0] == 0x50 && data[1] == 0x4B && data[2] == 0x03 && data[3] == 0x04;

    #endregion
}
