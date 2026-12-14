using Taskist.Core.Common.Import;
using Taskist.Core.Enums;

namespace Taskist.Tests.Import;

public class ImportParentResolverTests
{
    #region Helpers

    private static ImportRow Row(int number, string? key, string? parent) =>
        new() { RowNumber = number, Title = "t", ExternalKey = key, ParentKey = parent };

    #endregion

    [Fact]
    public void Resolve_KeyInTheSameFile_PointsAtThatRow()
    {
        var rows = new[] { Row(1, "E-1", null), Row(2, "S-1", "e-1") };

        ImportParentResolver.Resolve(rows, new ImportLookups());

        Assert.Equal(1, rows[1].ParentRowNumber);
        Assert.Empty(rows[1].Issues);
    }

    [Fact]
    public void Resolve_KeyImportedEarlier_OrATaskNumber_PointsAtTheTask()
    {
        var lookups = new ImportLookups();
        lookups.ExistingExternalKeys["E-9"] = 90;
        lookups.ExistingTaskIds.Add(42);
        var rows = new[] { Row(1, null, "E-9"), Row(2, null, "#42"), Row(3, null, "43") };

        ImportParentResolver.Resolve(rows, lookups);

        Assert.Equal(90, rows[0].ParentTaskId);
        Assert.Equal(42, rows[1].ParentTaskId);
        Assert.Null(rows[2].ParentTaskId);
        Assert.Contains(rows[2].Issues, x => x.Code == ImportIssueCode.ParentNotFound);
    }

    [Fact]
    public void Resolve_Loop_IsAnErrorOnEveryRowInIt()
    {
        var rows = new[] { Row(1, "A", "B"), Row(2, "B", "C"), Row(3, "C", "A"), Row(4, "D", "A") };

        ImportParentResolver.Resolve(rows, new ImportLookups());

        Assert.All(rows.Take(3), r => Assert.Contains(r.Issues, x => x.Code == ImportIssueCode.ParentLoop && x.Level == ImportIssueLevel.Error));
        Assert.All(rows.Take(3), r => Assert.Null(r.ParentRowNumber));
        Assert.Null(rows[3].ParentRowNumber);
        Assert.Contains(rows[3].Issues, x => x.Code == ImportIssueCode.ParentSkipped);
    }

    [Fact]
    public void Resolve_ParentOfItself_IsAnError()
    {
        var rows = new[] { Row(1, "A", "A") };

        ImportParentResolver.Resolve(rows, new ImportLookups());

        Assert.True(rows[0].HasErrors);
    }

    [Fact]
    public void Resolve_ParentAlreadyImported_UsesItsTask()
    {
        var rows = new[] { Row(1, "A", null), Row(2, "B", "A") };
        rows[0].ExistingTaskId = 77;

        ImportParentResolver.Resolve(rows, new ImportLookups());

        Assert.Equal(77, rows[1].ParentTaskId);
        Assert.Null(rows[1].ParentRowNumber);
    }
}
