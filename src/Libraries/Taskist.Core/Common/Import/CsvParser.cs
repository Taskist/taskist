using System.Text;

namespace Taskist.Core.Common.Import;

public static class CsvParser
{
    #region Fields

    private static readonly char[] Candidates = [',', ';', '\t'];

    #endregion

    #region Methods

    public static char DetectDelimiter(string text)
    {
        if (string.IsNullOrEmpty(text))
            return ',';

        var counts = new Dictionary<char, int>();
        var inQuotes = false;
        foreach (var c in text)
        {
            if (c == '"')
                inQuotes = !inQuotes;
            else if (!inQuotes && (c == '\n' || c == '\r'))
                break;
            else if (!inQuotes && Candidates.Contains(c))
                counts[c] = counts.GetValueOrDefault(c) + 1;
        }

        return counts.Count == 0 ? ',' : counts.OrderByDescending(x => x.Value).ThenBy(x => Array.IndexOf(Candidates, x.Key)).First().Key;
    }

    public static IReadOnlyList<IReadOnlyList<string>> Parse(string text, char delimiter)
    {
        var records = new List<IReadOnlyList<string>>();
        if (string.IsNullOrEmpty(text))
            return records;

        var start = text[0] == '﻿' ? 1 : 0;
        var record = new List<string>();
        var field = new StringBuilder();
        var inQuotes = false;
        var fieldStarted = false;

        for (var i = start; i < text.Length; i++)
        {
            var c = text[i];

            if (inQuotes)
            {
                if (c == '"')
                {
                    if (i + 1 < text.Length && text[i + 1] == '"')
                    {
                        field.Append('"');
                        i++;
                    }
                    else
                    {
                        inQuotes = false;
                    }
                }
                else
                {
                    field.Append(c);
                }

                continue;
            }

            if (c == '"' && field.Length == 0 && !fieldStarted)
            {
                inQuotes = true;
                fieldStarted = true;
            }
            else if (c == delimiter)
            {
                record.Add(field.ToString());
                field.Clear();
                fieldStarted = false;
            }
            else if (c == '\r' || c == '\n')
            {
                if (c == '\r' && i + 1 < text.Length && text[i + 1] == '\n')
                    i++;

                record.Add(field.ToString());
                records.Add(record);
                record = [];
                field.Clear();
                fieldStarted = false;
            }
            else
            {
                field.Append(c);
                fieldStarted = true;
            }
        }

        if (field.Length > 0 || fieldStarted || record.Count > 0)
        {
            record.Add(field.ToString());
            records.Add(record);
        }

        return records;
    }

    #endregion
}
