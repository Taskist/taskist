using Taskist.Core.Common.Import;

namespace Taskist.Tests.Import;

public class SpreadsheetCellEscaperTests
{
    [Theory]
    [InlineData("=HYPERLINK(\"x\")", "'=HYPERLINK(\"x\")")]
    [InlineData("+1", "'+1")]
    [InlineData("-cmd", "'-cmd")]
    [InlineData("@SUM(A1)", "'@SUM(A1)")]
    [InlineData("plain", "plain")]
    [InlineData("", "")]
    public void Escape_PrefixesFormulaStarters(string value, string expected)
    {
        Assert.Equal(expected, SpreadsheetCellEscaper.Escape(value));
    }
}
