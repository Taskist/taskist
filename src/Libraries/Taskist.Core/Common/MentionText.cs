using System.Net;
using System.Text;
using System.Text.RegularExpressions;

namespace Taskist.Core.Common;

public static partial class MentionText
{
    #region Fields

    public const string UnknownName = "unknown user";

    #endregion

    #region Methods

    public static string Token(int userId) => $"@[{userId}]";

    public static IReadOnlyList<int> ParseUserIds(string? text)
    {
        if (string.IsNullOrEmpty(text))
            return [];

        var ids = new List<int>();
        foreach (Match match in TokenRegex().Matches(text))
        {
            if (int.TryParse(match.Groups[1].Value, out var id) && id > 0 && !ids.Contains(id))
                ids.Add(id);
        }

        return ids;
    }

    public static string ToPlainText(string? text, IReadOnlyDictionary<int, string> names)
    {
        if (string.IsNullOrEmpty(text))
            return string.Empty;

        return TokenRegex().Replace(text, match => "@" + NameOf(match, names));
    }

    public static string ToHtml(string? text, IReadOnlyDictionary<int, string> names)
    {
        if (string.IsNullOrEmpty(text))
            return string.Empty;

        var html = new StringBuilder();
        var position = 0;
        foreach (Match match in TokenRegex().Matches(text))
        {
            html.Append(WebUtility.HtmlEncode(text[position..match.Index]));

            var known = int.TryParse(match.Groups[1].Value, out var id) && names.ContainsKey(id);
            html.Append(known
                ? $"<span class=\"mention\" data-user-id=\"{id}\">@{WebUtility.HtmlEncode(names[id])}</span>"
                : $"<span class=\"mention mention--unknown\">@{UnknownName}</span>");

            position = match.Index + match.Length;
        }

        html.Append(WebUtility.HtmlEncode(text[position..]));
        return html.ToString();
    }

    #endregion

    #region Utilities

    private static string NameOf(Match match, IReadOnlyDictionary<int, string> names)
    {
        return int.TryParse(match.Groups[1].Value, out var id) && names.TryGetValue(id, out var name)
            ? name
            : UnknownName;
    }

    [GeneratedRegex(@"@\[(\d{1,9})\]")]
    private static partial Regex TokenRegex();

    #endregion
}
