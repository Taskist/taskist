using System.Globalization;

namespace Taskist.Core.Common.Import;

public static class ImportValueParser
{
    #region Fields

    private static readonly string[] IsoFormats =
    [
        "yyyy-MM-dd",
        "yyyy-MM-dd HH:mm",
        "yyyy-MM-dd HH:mm:ss",
        "yyyy-MM-ddTHH:mm",
        "yyyy-MM-ddTHH:mm:ss",
        "yyyy-MM-ddTHH:mm:ss.FFFFFFF",
        "yyyy/MM/dd",
        "yyyy/MM/dd HH:mm"
    ];

    private static readonly string[] OffsetFormats =
    [
        "yyyy-MM-ddTHH:mm:ssK",
        "yyyy-MM-ddTHH:mm:ss.FFFFFFFK"
    ];

    private static readonly string[] TrueValues = ["true", "yes", "y", "1", "x", "checked", "on"];

    private static readonly string[] FalseValues = ["false", "no", "n", "0", "unchecked", "off"];

    #endregion

    #region Methods

    public static bool TryParseDate(string? value, string? format, out DateTime result)
    {
        result = default;
        if (string.IsNullOrWhiteSpace(value))
            return false;

        var text = value.Trim();
        const DateTimeStyles styles = DateTimeStyles.AllowWhiteSpaces;

        if (!string.IsNullOrWhiteSpace(format)
            && DateTime.TryParseExact(text, format, CultureInfo.InvariantCulture, styles, out result))
            return true;

        if (DateTimeOffset.TryParseExact(text, OffsetFormats, CultureInfo.InvariantCulture, styles, out var offset))
        {
            result = offset.LocalDateTime;
            return true;
        }

        if (DateTime.TryParseExact(text, IsoFormats, CultureInfo.InvariantCulture, styles, out result))
            return true;

        return DateTime.TryParse(text, CultureInfo.InvariantCulture, styles, out result);
    }

    public static IReadOnlyList<string> SplitValues(string? value, string? separator)
    {
        if (string.IsNullOrWhiteSpace(value))
            return [];

        if (string.IsNullOrEmpty(separator))
            return [value.Trim()];

        var parts = separator == " "
            ? value.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            : value.Split(separator, StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);

        return parts.Distinct(StringComparer.OrdinalIgnoreCase).ToList();
    }

    public static bool? ParseBool(string? value)
    {
        var key = (value ?? "").Trim().ToLowerInvariant();
        if (key.Length == 0)
            return null;
        if (TrueValues.Contains(key))
            return true;
        if (FalseValues.Contains(key))
            return false;
        return null;
    }

    public static bool TryParseNumber(string? value, out decimal result)
    {
        result = 0;
        if (string.IsNullOrWhiteSpace(value))
            return false;

        return decimal.TryParse(value.Trim(), NumberStyles.Number, CultureInfo.InvariantCulture, out result);
    }

    #endregion
}
