using Taskist.Core.Common.Import;
using Taskist.Core.Enums;
using Taskist.Service.Import;

namespace Taskist.Tests.Import;

public class ImportPresetProviderTests
{
    #region Tests

    [Fact]
    public void Load_ReadsEveryEmbeddedPreset()
    {
        var names = ImportPresetProvider.Load().Select(x => x.Name).ToList();

        Assert.Contains("jira", names);
        Assert.Contains("redmine", names);
        Assert.Contains("azure-devops", names);
        Assert.Contains("trello", names);
        Assert.Contains("generic", names);
    }

    [Fact]
    public void GenericPreset_IsNeverDetected()
    {
        var presets = ImportPresetProvider.Load().Where(x => x.Name == "generic").ToList();

        Assert.Null(ImportPresetDetector.Detect(presets, ["Title", "Priority", "Status"]));
    }

    [Fact]
    public void GenericPreset_MapsCommonHeaders()
    {
        var generic = ImportPresetProvider.Load().Single(x => x.Name == "generic");

        var columns = ImportPresetDetector.SuggestColumns(generic, ["summary", "Assigned To", "Labels", "Unknown"]);

        Assert.Equal(ImportField.Title, columns[0].Field);
        Assert.Equal(ImportField.Assignee, columns[1].Field);
        Assert.Equal(ImportField.Tags, columns[2].Field);
        Assert.Equal(",", columns[2].Separator);
        Assert.Null(columns[3].Field);
    }

    [Fact]
    public void PresetValueHints_UseSeededNames()
    {
        var seeded = new Dictionary<ImportField, string[]>
        {
            [ImportField.TaskType] = ["To Do", "Change Request", "Bug"],
            [ImportField.Severity] = ["Minor", "Major", "Critical", "Show Stopper"],
            [ImportField.Status] = ["New", "In Progress", "Reopened", "Resolved", "Closed"]
        };

        foreach (var preset in ImportPresetProvider.Load())
            foreach (var (field, hints) in preset.Values.Where(x => seeded.ContainsKey(x.Key)))
                foreach (var target in hints.Values)
                    Assert.Contains(target, seeded[field]);
    }

    #endregion
}
