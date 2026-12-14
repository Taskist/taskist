using System.Net;
using System.Text;
using Taskist.Core.Common.Import;
using Taskist.Core.Enums;
using Taskist.Service.Git.Issues;
using Taskist.Service.Security;

namespace Taskist.Service.Import;

public class ImportTextConverter : IImportTextConverter
{
    #region Fields

    protected readonly IGitMarkdownConverter _markdownConverter;
    protected readonly IHtmlSanitizerService _htmlSanitizerService;

    #endregion

    #region Ctor

    public ImportTextConverter(IGitMarkdownConverter markdownConverter, IHtmlSanitizerService htmlSanitizerService)
    {
        _markdownConverter = markdownConverter;
        _htmlSanitizerService = htmlSanitizerService;
    }

    #endregion

    #region Methods

    public string? ToHtml(ImportRichText? text)
    {
        if (text == null || string.IsNullOrWhiteSpace(text.Text))
            return null;

        var html = text.Format switch
        {
            ImportTextFormat.Markdown => _markdownConverter.ToHtml(text.Text),
            ImportTextFormat.JiraWiki => _markdownConverter.ToHtml(JiraWikiConverter.ToMarkdown(text.Text)),
            ImportTextFormat.Html => _htmlSanitizerService.Sanitize(text.Text),
            _ => PlainToHtml(text.Text)
        };

        return string.IsNullOrWhiteSpace(html) ? null : html;
    }

    public static string PlainToHtml(string text)
    {
        var paragraphs = text.Replace("\r\n", "\n").Replace('\r', '\n')
            .Split("\n\n", StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);

        var builder = new StringBuilder();
        foreach (var paragraph in paragraphs)
        {
            builder.Append("<p>")
                .Append(string.Join("<br>", paragraph.Split('\n').Select(WebUtility.HtmlEncode)))
                .Append("</p>");
        }

        return builder.ToString();
    }

    #endregion
}
