using Taskist.Core.Common.Import;
using Taskist.Core.Enums;

namespace Taskist.Tests.Import;

public class ImportPresetDetectorTests
{
    #region Helpers

    private static readonly ImportPreset Jira = new()
    {
        Name = "jira",
        Detect = ["Issue key", "Summary", "Issue Type"],
        Columns = new()
        {
            ["Summary"] = new ImportPreset.Column { Field = ImportField.Title },
            ["Labels"] = new ImportPreset.Column { Field = ImportField.Tags, Separator = " " },
            ["Issue key"] = new ImportPreset.Column { Field = ImportField.ExternalKey }
        },
        Values = new() { [ImportField.Severity] = new() { ["Highest"] = "Critical" } }
    };

    private static readonly ImportPreset Generic = new() { Name = "generic", Detect = ["Summary"] };

    #endregion

    [Fact]
    public void Detect_PicksThePresetWhoseHeadersAreAllPresent_MostSpecificFirst()
    {
        Assert.Same(Jira, ImportPresetDetector.Detect([Generic, Jira], ["Summary", "issue key", "Issue Type", "Labels"]));
        Assert.Same(Generic, ImportPresetDetector.Detect([Generic, Jira], ["Summary", "Other"]));
        Assert.Null(ImportPresetDetector.Detect([Jira], ["Title"]));
    }

    [Fact]
    public void SuggestColumns_MapsKnownHeadersIncludingRepeats()
    {
        var columns = ImportPresetDetector.SuggestColumns(Jira, ["Issue key", "Summary", "Labels", "Labels", "Sprint"]);

        Assert.Equal([ImportField.ExternalKey, ImportField.Title, ImportField.Tags, ImportField.Tags, null], columns.Select(x => x.Field));
        Assert.Equal(" ", columns[3].Separator);
        Assert.Equal([0, 1, 2, 3, 4], columns.Select(x => x.Column));
    }

    [Fact]
    public void SuggestValue_IgnoresCase()
    {
        Assert.Equal("Critical", ImportPresetDetector.SuggestValue(Jira, ImportField.Severity, "HIGHEST"));
        Assert.Null(ImportPresetDetector.SuggestValue(Jira, ImportField.Severity, "Low"));
        Assert.Null(ImportPresetDetector.SuggestValue(null, ImportField.Severity, "Highest"));
    }
}
