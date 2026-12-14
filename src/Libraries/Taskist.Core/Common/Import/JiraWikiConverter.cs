using System.Text;
using System.Text.RegularExpressions;

namespace Taskist.Core.Common.Import;

public static partial class JiraWikiConverter
{
    #region Methods

    public static string ToMarkdown(string? text)
    {
        if (string.IsNullOrWhiteSpace(text))
            return "";

        var blocks = new List<string>();
        var source = text.Replace("\r\n", "\n").Replace('\r', '\n');

        source = CodeBlock().Replace(source, m =>
        {
            blocks.Add("```\n" + m.Groups["body"].Value.Trim('\n') + "\n```");
            return $"\n\u0000B{blocks.Count - 1}\u0000\n";
        });

        source = QuoteBlock().Replace(source, m =>
            "\n" + string.Join("\n", m.Groups["body"].Value.Trim('\n').Split('\n').Select(l => "bq. " + l)) + "\n");

        var output = new List<string>();
        var lines = source.Split('\n');
        for (var i = 0; i < lines.Length; i++)
        {
            var line = lines[i];

            if (HorizontalRule().IsMatch(line))
            {
                output.Add("---");
                continue;
            }

            var heading = Heading().Match(line);
            if (heading.Success)
            {
                output.Add(new string('#', int.Parse(heading.Groups["level"].Value)) + " " + Inline(heading.Groups["text"].Value, blocks));
                continue;
            }

            var quote = QuoteLine().Match(line);
            if (quote.Success)
            {
                output.Add("> " + Inline(quote.Groups["text"].Value, blocks));
                continue;
            }

            var list = ListItem().Match(line);
            if (list.Success)
            {
                var markers = list.Groups["markers"].Value;
                var bullet = markers[^1] == '#' ? "1. " : "- ";
                output.Add(new string(' ', (markers.Length - 1) * 2) + bullet + Inline(list.Groups["text"].Value, blocks));
                continue;
            }

            if (line.StartsWith("||", StringComparison.Ordinal))
            {
                var cells = line.Trim().Trim('|').Split("||").Select(c => Inline(c.Trim(), blocks)).ToList();
                output.Add("| " + string.Join(" | ", cells) + " |");
                output.Add("|" + string.Concat(cells.Select(_ => " --- |")));
                continue;
            }

            if (line.StartsWith('|'))
            {
                var cells = line.Trim().Trim('|').Split('|').Select(c => Inline(c.Trim(), blocks));
                output.Add("| " + string.Join(" | ", cells) + " |");
                continue;
            }

            output.Add(Inline(line, blocks));
        }

        var result = string.Join("\n", output);
        for (var b = 0; b < blocks.Count; b++)
            result = result.Replace($"\u0000B{b}\u0000", blocks[b]);

        return result.Trim('\n');
    }

    #endregion

    #region Utilities

    private static string Inline(string text, List<string> blocks)
    {
        if (text.Length == 0)
            return text;

        var codes = new List<string>();
        var result = Monospace().Replace(text, m =>
        {
            codes.Add("`" + m.Groups["text"].Value + "`");
            return $"\u0000C{codes.Count - 1}\u0000";
        });

        result = ColorTag().Replace(result, "");
        result = Mention().Replace(result, m => "@" + m.Groups["user"].Value);
        result = NamedLink().Replace(result, m => $"[{m.Groups["text"].Value}]({m.Groups["url"].Value})");
        result = BareLink().Replace(result, m => $"<{m.Groups["url"].Value}>");
        result = Bold().Replace(result, m => "**" + m.Groups["text"].Value + "**");
        result = Italic().Replace(result, m => "*" + m.Groups["text"].Value + "*");

        var builder = new StringBuilder(result);
        for (var c = 0; c < codes.Count; c++)
            builder.Replace($"\u0000C{c}\u0000", codes[c]);

        return builder.ToString();
    }

    [GeneratedRegex(@"\{(?<tag>code|noformat)(?::[^}]*)?\}(?<body>.*?)\{\k<tag>\}", RegexOptions.Singleline)]
    private static partial Regex CodeBlock();

    [GeneratedRegex(@"\{quote\}(?<body>.*?)\{quote\}", RegexOptions.Singleline)]
    private static partial Regex QuoteBlock();

    [GeneratedRegex(@"^\s*-{4,}\s*$")]
    private static partial Regex HorizontalRule();

    [GeneratedRegex(@"^\s*h(?<level>[1-6])\.\s+(?<text>.*)$")]
    private static partial Regex Heading();

    [GeneratedRegex(@"^\s*bq\.\s+(?<text>.*)$")]
    private static partial Regex QuoteLine();

    [GeneratedRegex(@"^\s*(?<markers>[*#-]+)\s+(?<text>.*)$")]
    private static partial Regex ListItem();

    [GeneratedRegex(@"\{\{(?<text>.+?)\}\}")]
    private static partial Regex Monospace();

    [GeneratedRegex(@"\{color(?::[^}]*)?\}")]
    private static partial Regex ColorTag();

    [GeneratedRegex(@"\[~(?<user>[^\]]+)\]")]
    private static partial Regex Mention();

    [GeneratedRegex(@"\[(?<text>[^\[\]|]+)\|(?<url>[^\[\]|]+)\]")]
    private static partial Regex NamedLink();

    [GeneratedRegex(@"\[(?<url>(?:https?|mailto):[^\[\]|\s]+)\]")]
    private static partial Regex BareLink();

    [GeneratedRegex(@"(?<![\w*\\])\*(?![\s*])(?<text>.+?)(?<![\s*\\])\*(?![\w*])")]
    private static partial Regex Bold();

    [GeneratedRegex(@"(?<![\w_\\])_(?![\s_])(?<text>.+?)(?<![\s_\\])_(?![\w_])")]
    private static partial Regex Italic();

    #endregion
}
