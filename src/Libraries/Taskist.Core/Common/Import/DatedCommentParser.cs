namespace Taskist.Core.Common.Import;

public static class DatedCommentParser
{
    #region Methods

    public static ImportComment? Parse(string? cell, string? dateFormat)
    {
        if (string.IsNullOrWhiteSpace(cell))
            return null;

        var text = cell.Trim();
        var first = text.IndexOf(';');
        var second = first < 0 ? -1 : text.IndexOf(';', first + 1);
        if (second > first && ImportValueParser.TryParseDate(text[..first], dateFormat, out var date))
        {
            var author = text[(first + 1)..second].Trim();
            var body = text[(second + 1)..].Trim();
            if (body.Length > 0)
                return new ImportComment(body, author.Length == 0 ? null : author, date);
        }

        return new ImportComment(text, null, null);
    }

    #endregion
}
