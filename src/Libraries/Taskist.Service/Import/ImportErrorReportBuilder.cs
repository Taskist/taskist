using ClosedXML.Excel;
using Taskist.Core.Common.Import;
using Taskist.Core.Enums;
using Taskist.Service.Localization;

namespace Taskist.Service.Import;

public class ImportErrorReportBuilder : IImportErrorReportBuilder
{
    #region Fields

    protected readonly ILocalizationService _localizationService;

    #endregion

    #region Ctor

    public ImportErrorReportBuilder(ILocalizationService localizationService)
    {
        _localizationService = localizationService;
    }

    #endregion

    #region Methods

    public async Task<byte[]> BuildAsync(ImportTable table, IReadOnlyList<ImportRow> rows, int languageId)
    {
        async Task<string> Text(string key, string fallback)
        {
            var value = languageId > 0 ? await _localizationService.GetResourceAsync(languageId, key) : null;
            return string.IsNullOrWhiteSpace(value) || value == key ? fallback : value;
        }

        var headers = new List<string>
        {
            await Text("Import.Report.Row", "Row"),
            await Text("Import.Report.Level", "Level"),
            await Text("Import.Report.Issue", "Issue"),
            await Text("Import.Report.Column", "Column"),
            await Text("Import.Report.Value", "Value")
        };
        headers.AddRange(table.Headers);

        var errorText = await Text("Import.Report.Error", "Error");
        var warningText = await Text("Import.Report.Warning", "Warning");
        var messages = new Dictionary<string, string>();

        using var workbook = new XLWorkbook();
        var sheet = workbook.Worksheets.Add("Issues");
        for (var c = 0; c < headers.Count; c++)
            sheet.Cell(1, c + 1).Value = SpreadsheetCellEscaper.Escape(headers[c]);
        sheet.Row(1).Style.Font.Bold = true;

        var line = 2;
        foreach (var row in rows.Where(x => x.Issues.Count > 0))
        {
            foreach (var issue in row.Issues.OrderByDescending(x => x.Level))
            {
                if (!messages.TryGetValue(issue.Code, out var message))
                    messages[issue.Code] = message = await Text("Import.Issue." + issue.Code, issue.Code);

                sheet.Cell(line, 1).Value = row.RowNumber + 1;
                sheet.Cell(line, 2).Value = issue.Level == ImportIssueLevel.Error ? errorText : warningText;
                sheet.Cell(line, 3).Value = SpreadsheetCellEscaper.Escape(message);
                sheet.Cell(line, 4).Value = SpreadsheetCellEscaper.Escape(issue.Column);
                sheet.Cell(line, 5).Value = SpreadsheetCellEscaper.Escape(issue.Value);
                for (var c = 0; c < table.Headers.Count; c++)
                    sheet.Cell(line, 6 + c).Value = SpreadsheetCellEscaper.Escape(Limit(table.Cell(row.RowNumber - 1, c)));

                if (issue.Level == ImportIssueLevel.Error)
                    sheet.Cell(line, 2).Style.Font.FontColor = XLColor.Red;
                line++;
            }
        }

        sheet.SheetView.FreezeRows(1);
        sheet.Columns(1, 5).AdjustToContents(1, Math.Min(line, 200), 8, 60);

        using var stream = new MemoryStream();
        workbook.SaveAs(stream);
        return stream.ToArray();
    }

    #endregion

    #region Utilities

    private static string Limit(string value) => value.Length > 32000 ? value[..32000] : value;

    #endregion
}
