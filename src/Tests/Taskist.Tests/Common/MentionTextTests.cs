using Taskist.Core.Common;

namespace Taskist.Tests.Common;

public class MentionTextTests
{
    #region Helpers

    private static readonly Dictionary<int, string> Names = new() { [4] = "Bob Tester", [7] = "Cara <Ops>" };

    #endregion

    #region ParseUserIds

    [Fact]
    public void ParseUserIds_ReturnsEachMentionOnce_InOrder()
    {
        Assert.Equal([7, 4], MentionText.ParseUserIds("@[7] please check, @[4] and @[7] again"));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("no mentions here")]
    [InlineData("email bob@[example] or @[] or @[abc] or @[0]")]
    [InlineData("@ [4] and @[ 4]")]
    public void ParseUserIds_IgnoresTextThatIsNotAToken(string? text)
    {
        Assert.Empty(MentionText.ParseUserIds(text));
    }

    [Fact]
    public void ParseUserIds_IgnoresOverlongIds()
    {
        Assert.Empty(MentionText.ParseUserIds("@[12345678901]"));
    }

    [Fact]
    public void Token_RoundTripsThroughTheParser()
    {
        Assert.Equal([42], MentionText.ParseUserIds("hi " + MentionText.Token(42)));
    }

    #endregion

    #region ToPlainText

    [Fact]
    public void ToPlainText_ReplacesTokensWithNames()
    {
        Assert.Equal("@Bob Tester can you look?", MentionText.ToPlainText("@[4] can you look?", Names));
    }

    [Fact]
    public void ToPlainText_UnknownUser_IsNamedGenerically()
    {
        Assert.Equal("ping @unknown user", MentionText.ToPlainText("ping @[99]", Names));
    }

    #endregion

    #region ToHtml

    [Fact]
    public void ToHtml_EncodesTextAndHighlightsMentions()
    {
        var html = MentionText.ToHtml("<b>hi</b> @[4] & @[7]", Names);

        Assert.Equal("&lt;b&gt;hi&lt;/b&gt; <span class=\"mention\" data-user-id=\"4\">@Bob Tester</span> &amp; "
                     + "<span class=\"mention\" data-user-id=\"7\">@Cara &lt;Ops&gt;</span>", html);
    }

    [Fact]
    public void ToHtml_UnknownUser_IsMarked_WithoutLeakingTheId()
    {
        var html = MentionText.ToHtml("@[99]", Names);

        Assert.Contains("mention--unknown", html);
        Assert.DoesNotContain("99", html);
    }

    [Fact]
    public void ToHtml_KeepsNewlines_ForPreWrapDisplay()
    {
        Assert.Equal("a\nb", MentionText.ToHtml("a\nb", Names));
    }

    #endregion
}
