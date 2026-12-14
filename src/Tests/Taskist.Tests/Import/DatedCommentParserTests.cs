using Taskist.Core.Common.Import;

namespace Taskist.Tests.Import;

public class DatedCommentParserTests
{
    [Fact]
    public void Parse_IsoDateAuthorAndTextWithSemicolons()
    {
        var comment = DatedCommentParser.Parse("2026-12-13T09:30:00;Ana Gómez;first; second", null);

        Assert.Equal(new ImportComment("first; second", "Ana Gómez", new DateTime(2026, 12, 13, 9, 30, 0)), comment);
    }

    [Fact]
    public void Parse_NoDatePrefix_KeepsTheWholeText()
    {
        Assert.Equal(new ImportComment("just; text; here", null, null), DatedCommentParser.Parse("just; text; here", null));
    }

    [Fact]
    public void Parse_Empty_ReturnsNull()
    {
        Assert.Null(DatedCommentParser.Parse("  ", null));
    }
}
