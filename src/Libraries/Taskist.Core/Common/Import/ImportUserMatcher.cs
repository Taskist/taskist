using System.Text.RegularExpressions;

namespace Taskist.Core.Common.Import;

public static partial class ImportUserMatcher
{
    #region Methods

    public static (string? Name, string? Email) ParseIdentity(string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
            return (null, null);

        var text = value.Trim();
        var match = NameWithEmail().Match(text);
        if (match.Success)
        {
            var name = match.Groups["name"].Value.Trim().Trim('"');
            return (name.Length == 0 ? null : name, match.Groups["email"].Value.Trim());
        }

        if (!text.Contains(' ') && text.Contains('@') && text.IndexOf('@') > 0)
            return (null, text);

        return (text, null);
    }

    public static int? Match(string? value, IReadOnlyCollection<ImportUserCandidate> candidates)
    {
        var (name, email) = ParseIdentity(value);

        if (email != null)
        {
            var byEmail = candidates.Where(x => string.Equals(x.Email?.Trim(), email, StringComparison.OrdinalIgnoreCase)).Take(2).ToList();
            if (byEmail.Count == 1)
                return byEmail[0].Id;
        }

        if (name != null)
        {
            var byName = ImportNameMatcher.Find(candidates, x => x.FullName, name);
            if (byName != null)
                return byName.Id;

            var byGit = candidates.Where(x => string.Equals(x.GitUserName?.Trim(), name.TrimStart('@'), StringComparison.OrdinalIgnoreCase)).Take(2).ToList();
            if (byGit.Count == 1)
                return byGit[0].Id;
        }

        return null;
    }

    [GeneratedRegex(@"^(?<name>[^<]*)<(?<email>[^<>\s]+@[^<>\s]+)>$")]
    private static partial Regex NameWithEmail();

    #endregion
}
