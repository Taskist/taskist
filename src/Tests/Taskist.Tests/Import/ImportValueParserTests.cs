using Taskist.Core.Common.Import;

namespace Taskist.Tests.Import;

public class ImportValueParserTests
{
    #region TryParseDate

    [Fact]
    public void TryParseDate_UsesTheGivenFormatFirst()
    {
        Assert.True(ImportValueParser.TryParseDate("13/Dec/26 2:05 PM", "dd/MMM/yy h:mm tt", out var date));
        Assert.Equal(new DateTime(2026, 12, 13, 14, 5, 0), date);
    }

    [Theory]
    [InlineData("2026-12-13")]
    [InlineData("2026-12-13 09:30")]
    [InlineData("2026-12-13T09:30:00")]
    public void TryParseDate_FallsBackToIso(string value)
    {
        Assert.True(ImportValueParser.TryParseDate(value, null, out var date));
        Assert.Equal(new DateOnly(2026, 12, 13), DateOnly.FromDateTime(date));
    }

    [Fact]
    public void TryParseDate_WithOffset_ConvertsToLocalTime()
    {
        Assert.True(ImportValueParser.TryParseDate("2026-12-13T09:30:00Z", null, out var date));
        Assert.Equal(new DateTimeOffset(2026, 12, 13, 9, 30, 0, TimeSpan.Zero).LocalDateTime, date);
    }

    [Theory]
    [InlineData("")]
    [InlineData("not a date")]
    [InlineData("31/31/2026")]
    public void TryParseDate_Invalid_ReturnsFalse(string value)
    {
        Assert.False(ImportValueParser.TryParseDate(value, "dd/MM/yyyy", out _));
    }

    #endregion

    #region SplitValues

    [Fact]
    public void SplitValues_TrimsDropsEmptiesAndDuplicates()
    {
        Assert.Equal(["ui", "backend"], ImportValueParser.SplitValues(" ui ; backend;;UI ", ";"));
    }

    [Fact]
    public void SplitValues_SpaceSeparator_SplitsOnAnyWhitespace()
    {
        Assert.Equal(["a", "b", "c"], ImportValueParser.SplitValues("a  b\tc", " "));
    }

    #endregion

    #region ParseBool

    [Theory]
    [InlineData("Yes", true)]
    [InlineData("1", true)]
    [InlineData("x", true)]
    [InlineData("no", false)]
    [InlineData("0", false)]
    [InlineData("maybe", null)]
    [InlineData("", null)]
    public void ParseBool_ReadsCommonSpellings(string value, bool? expected)
    {
        Assert.Equal(expected, ImportValueParser.ParseBool(value));
    }

    #endregion
}
