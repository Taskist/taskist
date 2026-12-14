using Taskist.Core.Common.Import;
using Taskist.Core.Enums;

namespace Taskist.Tests.Import;

public class ImportRowBuilderTests
{
    #region Helpers

    private const int Bug = 3;
    private const int Story = 2;
    private const int Major = 20;
    private const int New = 30;
    private const int Done = 31;

    private static ImportTable Table(params string[][] records) => ImportTable.FromRecords(records);

    private static ImportMapping Map(params (int Column, ImportField Field)[] columns) => new()
    {
        Columns = columns.Select(c => new ImportColumnMapping { Column = c.Column, Field = c.Field }).ToList()
    };

    private static ImportLookups Lookups()
    {
        var lookups = new ImportLookups { DefaultTaskTypeId = Bug, DefaultSeverityId = Major, DefaultStatusId = New };
        lookups.ReportableTaskTypeIds.UnionWith([Bug, Story]);
        lookups.Set(ImportField.TaskType, "Bug", Bug);
        lookups.Set(ImportField.TaskType, "Story", Story);
        lookups.Set(ImportField.TaskType, "Epic", 99);
        lookups.Set(ImportField.Status, "Done", Done);
        lookups.Set(ImportField.Status, "Weird", null);
        lookups.ProjectMemberIds.Add(7);
        return lookups;
    }

    private static ImportRow Single(ImportTable table, ImportMapping mapping, ImportLookups? lookups = null) =>
        Assert.Single(ImportRowBuilder.Build(table, mapping, lookups ?? Lookups()));

    #endregion

    #region Title and required lookups

    [Fact]
    public void Build_MissingTitle_IsAnError()
    {
        var row = Single(Table(["Title", "Type"], [" ", "Bug"]), Map((0, ImportField.Title), (1, ImportField.TaskType)));

        Assert.Contains(row.Issues, x => x.Code == ImportIssueCode.TitleRequired && x.Level == ImportIssueLevel.Error);
    }

    [Fact]
    public void Build_LongTitle_IsCutWithAWarning()
    {
        var row = Single(Table(["Title"], [new string('a', 600)]), Map((0, ImportField.Title)));

        Assert.Equal(ImportRowBuilder.MaxTitleLength, row.Title.Length);
        Assert.False(row.HasErrors);
        Assert.Contains(row.Issues, x => x.Code == ImportIssueCode.TitleTruncated);
    }

    [Fact]
    public void Build_UnmappedOrLeftEmptyLookups_UseTheDefaults()
    {
        var row = Single(Table(["Title", "Status"], ["a", "Weird"]), Map((0, ImportField.Title), (1, ImportField.Status)));

        Assert.Equal(Bug, row.TaskTypeId);
        Assert.Equal(Major, row.SeverityId);
        Assert.Equal(New, row.StatusId);
        Assert.False(row.HasErrors);
    }

    [Fact]
    public void Build_MappedLookup_WinsOverTheDefault()
    {
        var row = Single(Table(["Title", "Type", "Status"], ["a", "story", "DONE"]),
            Map((0, ImportField.Title), (1, ImportField.TaskType), (2, ImportField.Status)));

        Assert.Equal(Story, row.TaskTypeId);
        Assert.Equal(Done, row.StatusId);
    }

    [Fact]
    public void Build_NoDefaultAndNoMapping_IsAnError()
    {
        var lookups = Lookups();
        lookups.DefaultSeverityId = null;

        var row = Single(Table(["Title"], ["a"]), Map((0, ImportField.Title)), lookups);

        Assert.Contains(row.Issues, x => x.Code == ImportIssueCode.SeverityMissing);
    }

    [Fact]
    public void Build_TaskTypeTheUserCannotReport_IsAnError()
    {
        var row = Single(Table(["Title", "Type"], ["a", "Epic"]), Map((0, ImportField.Title), (1, ImportField.TaskType)));

        Assert.Contains(row.Issues, x => x.Code == ImportIssueCode.TaskTypeNotAllowed && x.Value == "Epic");
    }

    #endregion

    #region Modules, users, tags

    [Fact]
    public void Build_SubModuleWithoutModule_FillsTheModule()
    {
        var lookups = Lookups();
        lookups.Set(ImportField.SubModule, "Push", 50);
        lookups.SubModuleModules[50] = 5;

        var row = Single(Table(["Title", "Sub"], ["a", "Push"]), Map((0, ImportField.Title), (1, ImportField.SubModule)), lookups);

        Assert.Equal(5, row.ModuleId);
        Assert.Equal(50, row.SubModuleId);
    }

    [Fact]
    public void Build_SubModuleOfAnotherModule_IsAnError()
    {
        var lookups = Lookups();
        lookups.Set(ImportField.Module, "Billing", 6);
        lookups.Set(ImportField.SubModule, "Push", 50);
        lookups.SubModuleModules[50] = 5;

        var row = Single(Table(["Title", "Module", "Sub"], ["a", "Billing", "Push"]),
            Map((0, ImportField.Title), (1, ImportField.Module), (2, ImportField.SubModule)), lookups);

        Assert.Contains(row.Issues, x => x.Code == ImportIssueCode.SubModuleNotInModule);
    }

    [Fact]
    public void Build_UserWhoIsNotAProjectMember_IsLeftEmptyWithAWarning()
    {
        var lookups = Lookups();
        lookups.Set(ImportField.Assignee, "Kiran", 7);
        lookups.Set(ImportField.Tester, "Sara", 8);

        var row = Single(Table(["Title", "Dev", "QA"], ["a", "Kiran", "Sara"]),
            Map((0, ImportField.Title), (1, ImportField.Assignee), (2, ImportField.Tester)), lookups);

        Assert.Equal(7, row.AssigneeId);
        Assert.Null(row.TesterId);
        var warning = Assert.Single(row.Issues);
        Assert.Equal(ImportIssueCode.UserNotMember, warning.Code);
        Assert.Equal("Sara", warning.Value);
    }

    [Fact]
    public void Build_UnmatchedPerson_IsLeftEmptyWithAWarning()
    {
        var row = Single(Table(["Title", "Dev"], ["a", "Somebody Else"]),
            Map((0, ImportField.Title), (1, ImportField.Assignee)));

        Assert.Null(row.AssigneeId);
        var warning = Assert.Single(row.Issues);
        Assert.Equal(ImportIssueCode.UserNotMatched, warning.Code);
        Assert.False(row.HasErrors);
    }

    [Fact]
    public void Build_TagsFromSeveralColumns_AreCombinedOnce()
    {
        var lookups = Lookups();
        lookups.Set(ImportField.Tags, "ui", 1);
        lookups.Set(ImportField.Tags, "api", 2);
        var mapping = Map((0, ImportField.Title));
        mapping.Columns.Add(new ImportColumnMapping { Column = 1, Field = ImportField.Tags, Separator = " " });
        mapping.Columns.Add(new ImportColumnMapping { Column = 2, Field = ImportField.Tags, Separator = " " });

        var row = Single(Table(["Title", "Labels", "Labels"], ["a", "ui api", "UI unknown"]), mapping, lookups);

        Assert.Equal([1, 2], row.TagIds);
    }

    #endregion

    #region Dates, text, comments, custom fields

    [Fact]
    public void Build_Dates_UseTheColumnFormatAndWarnWhenUnreadable()
    {
        var mapping = Map((0, ImportField.Title));
        mapping.Columns.Add(new ImportColumnMapping { Column = 1, Field = ImportField.CreatedOn, DateFormat = "dd/MMM/yy h:mm tt" });
        mapping.Columns.Add(new ImportColumnMapping { Column = 2, Field = ImportField.DueDate });

        var row = Single(Table(["Title", "Created", "Due"], ["a", "13/Dec/26 2:05 PM", "soon"]), mapping);

        Assert.Equal(new DateTime(2026, 12, 13, 14, 5, 0), row.CreatedOn);
        Assert.Null(row.DueDate);
        Assert.Contains(row.Issues, x => x.Code == ImportIssueCode.InvalidDate && x.Value == "soon");
    }

    [Fact]
    public void Build_Description_KeepsTheColumnFormat()
    {
        var mapping = Map((0, ImportField.Title));
        mapping.Columns.Add(new ImportColumnMapping { Column = 1, Field = ImportField.Description, Format = ImportTextFormat.JiraWiki });

        var row = Single(Table(["Title", "Description"], ["a", "*bold*"]), mapping);

        Assert.Equal(new ImportRichText("*bold*", ImportTextFormat.JiraWiki), row.Description);
    }

    [Fact]
    public void Build_DatedComments_AreParsedAndEmptyCellsSkipped()
    {
        var mapping = Map((0, ImportField.Title));
        mapping.Columns.Add(new ImportColumnMapping { Column = 1, Field = ImportField.Comments, Pattern = "dated", DateFormat = "dd/MMM/yy h:mm tt" });
        mapping.Columns.Add(new ImportColumnMapping { Column = 2, Field = ImportField.Comments, Pattern = "dated" });
        mapping.Columns.Add(new ImportColumnMapping { Column = 3, Field = ImportField.Comments });

        var row = Single(Table(["Title", "Comment", "Comment", "Comment"], ["a", "13/Dec/26 2:05 PM;kiran;Looks good; ship it", "", "plain note"]), mapping);

        Assert.Equal(2, row.Comments.Count);
        Assert.Equal(new ImportComment("Looks good; ship it", "kiran", new DateTime(2026, 12, 13, 14, 5, 0)), row.Comments[0]);
        Assert.Equal(new ImportComment("plain note", null, null), row.Comments[1]);
    }

    [Theory]
    [InlineData(FieldType.Dropdown, "high", "High")]
    [InlineData(FieldType.Radio, "LOW", "Low")]
    [InlineData(FieldType.Checkbox, "yes", "true")]
    [InlineData(FieldType.DatePicker, "2026-12-13", "13-Dec-2026")]
    [InlineData(FieldType.RangeSlider, "7.5", "7.5")]
    [InlineData(FieldType.TextBox, " any text ", "any text")]
    public void Build_CustomFieldValues_AreStoredInTheFormsFormat(FieldType type, string raw, string expected)
    {
        var lookups = Lookups();
        lookups.CustomFields[9] = new ImportCustomFieldSpec(9, "Impact", type, ["High", "Low"]);
        var mapping = Map((0, ImportField.Title));
        mapping.Columns.Add(new ImportColumnMapping { Column = 1, Field = ImportField.CustomField, CustomFieldId = 9 });

        var row = Single(Table(["Title", "Impact"], ["a", raw]), mapping, lookups);

        Assert.Equal(expected, row.CustomValues[9]);
        Assert.Empty(row.Issues);
    }

    [Fact]
    public void Build_InvalidCustomValue_IsDroppedWithAWarning()
    {
        var lookups = Lookups();
        lookups.CustomFields[9] = new ImportCustomFieldSpec(9, "Impact", FieldType.Dropdown, ["High", "Low"]);
        var mapping = Map((0, ImportField.Title));
        mapping.Columns.Add(new ImportColumnMapping { Column = 1, Field = ImportField.CustomField, CustomFieldId = 9 });

        var row = Single(Table(["Title", "Impact"], ["a", "Medium"]), mapping, lookups);

        Assert.Empty(row.CustomValues);
        Assert.False(row.HasErrors);
        Assert.Contains(row.Issues, x => x.Code == ImportIssueCode.InvalidCustomValue);
    }

    #endregion

    #region Duplicates

    [Fact]
    public void Build_KeyImportedBefore_IsMarkedAlreadyImported()
    {
        var lookups = Lookups();
        lookups.ExistingExternalKeys["PROJ-1"] = 500;

        var rows = ImportRowBuilder.Build(Table(["Key", "Title"], ["proj-1", "a"], ["PROJ-2", "b"]),
            Map((0, ImportField.ExternalKey), (1, ImportField.Title)), lookups);

        Assert.True(rows[0].AlreadyImported);
        Assert.Equal(500, rows[0].ExistingTaskId);
        Assert.False(rows[0].WillImport);
        Assert.True(rows[1].WillImport);
    }

    [Fact]
    public void Build_SameKeyTwiceInTheFile_FlagsTheSecondRow()
    {
        var rows = ImportRowBuilder.Build(Table(["Key", "Title"], ["A-1", "a"], ["a-1", "b"]),
            Map((0, ImportField.ExternalKey), (1, ImportField.Title)), Lookups());

        Assert.False(rows[0].HasErrors);
        Assert.Contains(rows[1].Issues, x => x.Code == ImportIssueCode.DuplicateKeyInFile);
    }

    #endregion
}
