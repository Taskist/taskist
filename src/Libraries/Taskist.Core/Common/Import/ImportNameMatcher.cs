using System.Globalization;
using System.Text;

namespace Taskist.Core.Common.Import;

public static class ImportNameMatcher
{
    #region Methods

    public static string Normalize(string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
            return "";

        var decomposed = value.Trim().Normalize(NormalizationForm.FormD);
        var builder = new StringBuilder(decomposed.Length);
        var lastWasSpace = false;
        foreach (var c in decomposed)
        {
            if (CharUnicodeInfo.GetUnicodeCategory(c) == UnicodeCategory.NonSpacingMark)
                continue;

            if (char.IsWhiteSpace(c))
            {
                if (!lastWasSpace)
                    builder.Append(' ');
                lastWasSpace = true;
                continue;
            }

            builder.Append(char.ToLowerInvariant(c));
            lastWasSpace = false;
        }

        return builder.ToString().Normalize(NormalizationForm.FormC);
    }

    public static T? Find<T>(IEnumerable<T> items, Func<T, string?> name, string? value) where T : class
    {
        var key = Normalize(value);
        if (key.Length == 0)
            return null;

        var matches = items.Where(x => Normalize(name(x)) == key).Take(2).ToList();
        return matches.Count == 1 ? matches[0] : null;
    }

    #endregion
}
