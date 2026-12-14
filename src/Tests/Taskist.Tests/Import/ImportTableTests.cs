using Taskist.Core.Common.Import;

namespace Taskist.Tests.Import;

public class ImportTableTests
{
    [Fact]
    public void FromRecords_NamesBlankHeadersAndDropsEmptyRows()
    {
        var table = ImportTable.FromRecords([["Key", " ", "Title "], ["1", "", "a"], ["", " ", ""], ["2", "x", "b"]]);

        Assert.Equal(["Key", "Column 2", "Title"], table.Headers);
        Assert.Equal(2, table.Rows.Count);
    }

    [Fact]
    public void Cell_OutOfRange_ReturnsEmpty()
    {
        var table = ImportTable.FromRecords([["A", "B"], ["1"]]);

        Assert.Equal("1", table.Cell(0, 0));
        Assert.Equal("", table.Cell(0, 1));
        Assert.Equal("", table.Cell(5, 0));
    }

    [Fact]
    public void Signature_IgnoresCaseAndSpacingButNotOrder()
    {
        var a = new ImportTable(["Issue key", "Summary"], []);
        var b = new ImportTable(["issue  KEY", "summary "], []);
        var c = new ImportTable(["Summary", "Issue key"], []);

        Assert.Equal(a.Signature, b.Signature);
        Assert.NotEqual(a.Signature, c.Signature);
    }
}
