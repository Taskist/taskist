using Taskist.Core.Common.Import;

namespace Taskist.Tests.Import;

public class CsvParserTests
{
    #region Parse

    [Fact]
    public void Parse_HandlesQuotesEscapedQuotesAndLineBreaksInsideQuotes()
    {
        var records = CsvParser.Parse("Key,Summary,Description\r\nA-1,\"Hello, world\",\"He said \"\"hi\"\"\nsecond line\"\r\n", ',');

        Assert.Equal(2, records.Count);
        Assert.Equal(["A-1", "Hello, world", "He said \"hi\"\nsecond line"], records[1]);
    }

    [Fact]
    public void Parse_KeepsEmptyFieldsAndHandlesMissingTrailingNewline()
    {
        var records = CsvParser.Parse("a,,c\n,,", ',');

        Assert.Equal(["a", "", "c"], records[0]);
        Assert.Equal(["", "", ""], records[1]);
    }

    [Fact]
    public void Parse_StripsByteOrderMarkCharacter()
    {
        var records = CsvParser.Parse("﻿Key;Title\n1;x", ';');

        Assert.Equal("Key", records[0][0]);
        Assert.Equal(["1", "x"], records[1]);
    }

    [Fact]
    public void Parse_EmptyText_ReturnsNoRecords()
    {
        Assert.Empty(CsvParser.Parse("", ','));
    }

    #endregion

    #region DetectDelimiter

    [Theory]
    [InlineData("a,b,c\n1,2,3", ',')]
    [InlineData("a;b;c\n1;2;3", ';')]
    [InlineData("a\tb\tc", '\t')]
    [InlineData("\"x,y,z\";b;c", ';')]
    [InlineData("single", ',')]
    public void DetectDelimiter_UsesTheHeaderLineOutsideQuotes(string text, char expected)
    {
        Assert.Equal(expected, CsvParser.DetectDelimiter(text));
    }

    #endregion
}
