namespace Taskist.Core.Common.Import;

public static class ImportPresetDetector
{
    #region Methods

    public static ImportPreset? Detect(IEnumerable<ImportPreset> presets, IReadOnlyList<string> headers)
    {
        var available = headers.Select(ImportNameMatcher.Normalize).ToHashSet();

        return presets
            .Where(p => p.Detect.Count > 0 && p.Detect.All(h => available.Contains(ImportNameMatcher.Normalize(h))))
            .OrderByDescending(p => p.Detect.Count)
            .ThenBy(p => p.Name, StringComparer.Ordinal)
            .FirstOrDefault();
    }

    public static List<ImportColumnMapping> SuggestColumns(ImportPreset? preset, IReadOnlyList<string> headers)
    {
        var columns = preset?.Columns
            .GroupBy(x => ImportNameMatcher.Normalize(x.Key))
            .ToDictionary(g => g.Key, g => g.First().Value) ?? [];

        var result = new List<ImportColumnMapping>(headers.Count);
        for (var i = 0; i < headers.Count; i++)
        {
            var mapping = new ImportColumnMapping { Column = i };
            if (columns.TryGetValue(ImportNameMatcher.Normalize(headers[i]), out var column))
            {
                mapping.Field = column.Field;
                mapping.Format = column.Format;
                mapping.Separator = column.Separator;
                mapping.DateFormat = column.DateFormat;
                mapping.Pattern = column.Pattern;
            }

            result.Add(mapping);
        }

        return result;
    }

    public static string? SuggestValue(ImportPreset? preset, Enums.ImportField field, string sourceValue)
    {
        if (preset == null || !preset.Values.TryGetValue(field, out var hints))
            return null;

        var key = ImportNameMatcher.Normalize(sourceValue);
        return hints.FirstOrDefault(x => ImportNameMatcher.Normalize(x.Key) == key).Value;
    }

    #endregion
}
