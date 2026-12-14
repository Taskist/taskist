using Taskist.Core.Common.Import;

namespace Taskist.Tests.Import;

public class JiraWikiConverterTests
{
    [Theory]
    [InlineData("h1. Title", "# Title")]
    [InlineData("h3. Steps", "### Steps")]
    [InlineData("* one", "- one")]
    [InlineData("** nested", "  - nested")]
    [InlineData("# first", "1. first")]
    [InlineData("## second", "  1. second")]
    [InlineData("bq. quoted", "> quoted")]
    [InlineData("----", "---")]
    [InlineData("*bold* and _italic_", "**bold** and *italic*")]
    [InlineData("use {{npm ci}} first", "use `npm ci` first")]
    [InlineData("see [docs|https://example.test/a]", "see [docs](https://example.test/a)")]
    [InlineData("see [https://example.test]", "see <https://example.test>")]
    [InlineData("ping [~kiran]", "ping @kiran")]
    [InlineData("{color:red}alert{color}", "alert")]
    [InlineData("2*3*4 = 24 and snake_case_name", "2*3*4 = 24 and snake_case_name")]
    public void ToMarkdown_ConvertsCommonMarkup(string jira, string markdown)
    {
        Assert.Equal(markdown, JiraWikiConverter.ToMarkdown(jira));
    }

    [Fact]
    public void ToMarkdown_CodeBlocksAreLeftAlone()
    {
        var result = JiraWikiConverter.ToMarkdown("Run:\n{code:bash}\nh1. not a heading\n*x*\n{code}\ndone");

        Assert.Equal("Run:\n\n```\nh1. not a heading\n*x*\n```\n\ndone", result);
    }

    [Fact]
    public void ToMarkdown_TablesGetAHeaderSeparator()
    {
        var result = JiraWikiConverter.ToMarkdown("||Name||Value||\n|a|*b*|");

        Assert.Equal("| Name | Value |\n| --- | --- |\n| a | **b** |", result);
    }

    [Fact]
    public void ToMarkdown_QuoteBlock_BecomesQuotedLines()
    {
        Assert.Equal("> line one\n> line two", JiraWikiConverter.ToMarkdown("{quote}line one\nline two{quote}"));
    }
}
