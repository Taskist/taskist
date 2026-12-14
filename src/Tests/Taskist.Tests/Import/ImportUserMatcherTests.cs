using Taskist.Core.Common.Import;

namespace Taskist.Tests.Import;

public class ImportUserMatcherTests
{
    #region Helpers

    private static readonly ImportUserCandidate[] Users =
    [
        new(1, "ana@acme.test", "Ana Gómez", "ana-g"),
        new(2, "kiran@acme.test", "Kiran Rao", "kiran"),
        new(3, "k2@acme.test", "Sam Lee", null),
        new(4, "k3@acme.test", "Sam Lee", null)
    ];

    #endregion

    [Theory]
    [InlineData("Ana Gomez <ANA@acme.test>", 1)]
    [InlineData("kiran@acme.test", 2)]
    [InlineData("ana gomez", 1)]
    [InlineData("  Kiran   Rao ", 2)]
    [InlineData("@kiran", 2)]
    [InlineData("ana-g", 1)]
    public void Match_ByEmailThenNameThenGitUserName(string value, int expected)
    {
        Assert.Equal(expected, ImportUserMatcher.Match(value, Users));
    }

    [Theory]
    [InlineData("Sam Lee")]
    [InlineData("Nobody")]
    [InlineData("")]
    public void Match_AmbiguousOrUnknown_ReturnsNull(string value)
    {
        Assert.Null(ImportUserMatcher.Match(value, Users));
    }

    [Fact]
    public void ParseIdentity_SplitsNameAndEmail()
    {
        Assert.Equal(("Kiran Rao", "kiran@acme.test"), ImportUserMatcher.ParseIdentity("\"Kiran Rao\" <kiran@acme.test>"));
        Assert.Equal((null, "kiran@acme.test"), ImportUserMatcher.ParseIdentity("kiran@acme.test"));
        Assert.Equal(("Kiran Rao", null), ImportUserMatcher.ParseIdentity("Kiran Rao"));
    }
}
