using System.Globalization;
using System.Text;
using System.Text.Json;

namespace Taskist.Core.Common.Import;

public static class TrelloBoardReader
{
    #region Fields

    public const string CardId = "Card ID";
    public const string CardUrl = "Card URL";
    public const string Title = "Title";
    public const string Description = "Description";
    public const string List = "List";
    public const string Labels = "Labels";
    public const string Member = "Member";
    public const string DueDate = "Due date";
    public const string StartDate = "Start date";
    public const string Created = "Created";
    public const string Comment = "Comment";

    #endregion

    #region Methods

    public static bool LooksLikeBoard(string text)
    {
        if (string.IsNullOrWhiteSpace(text) || text.TrimStart()[0] != '{')
            return false;

        try
        {
            using var document = JsonDocument.Parse(text);
            var root = document.RootElement;
            return root.ValueKind == JsonValueKind.Object
                && root.TryGetProperty("cards", out var cards) && cards.ValueKind == JsonValueKind.Array
                && root.TryGetProperty("lists", out var lists) && lists.ValueKind == JsonValueKind.Array;
        }
        catch (JsonException)
        {
            return false;
        }
    }

    public static ImportTable Read(string json, bool includeArchived = false)
    {
        using var document = JsonDocument.Parse(json, new JsonDocumentOptions { MaxDepth = 64 });
        var root = document.RootElement;

        var lists = Array(root, "lists").ToDictionary(x => Text(x, "id"), x => (Name: Text(x, "name"), Closed: Bool(x, "closed")));
        var labels = Array(root, "labels").ToDictionary(x => Text(x, "id"), x => Text(x, "name") is { Length: > 0 } name ? name : Text(x, "color"));
        var members = Array(root, "members").ToDictionary(x => Text(x, "id"), x => Text(x, "fullName") is { Length: > 0 } name ? name : Text(x, "username"));

        var checklists = Array(root, "checklists")
            .GroupBy(x => Text(x, "idCard"))
            .ToDictionary(g => g.Key, g => g.OrderBy(x => Number(x, "pos")).ToList());

        var comments = Array(root, "actions")
            .Where(x => Text(x, "type") == "commentCard" && x.TryGetProperty("data", out _))
            .Select(x => (
                Card: x.GetProperty("data").TryGetProperty("card", out var card) ? Text(card, "id") : "",
                Date: Text(x, "date"),
                Author: x.TryGetProperty("memberCreator", out var creator) ? Text(creator, "fullName") : "",
                Text: x.GetProperty("data").TryGetProperty("text", out var body) && body.ValueKind == JsonValueKind.String ? body.GetString() ?? "" : ""))
            .Where(x => x.Card.Length > 0 && x.Text.Length > 0)
            .GroupBy(x => x.Card)
            .ToDictionary(g => g.Key, g => g.OrderBy(x => x.Date, StringComparer.Ordinal).ToList());

        var records = new List<IReadOnlyList<string>>();
        foreach (var card in Array(root, "cards"))
        {
            var id = Text(card, "id");
            var list = lists.GetValueOrDefault(Text(card, "idList"));
            if (!includeArchived && (Bool(card, "closed") || list.Closed))
                continue;

            var cardLabels = Ids(card, "idLabels").Select(x => labels.GetValueOrDefault(x) ?? "").Where(x => x.Length > 0);
            var firstMember = Ids(card, "idMembers").Select(x => members.GetValueOrDefault(x) ?? "").FirstOrDefault(x => x.Length > 0) ?? "";

            var record = new List<string>
            {
                id,
                Text(card, "shortUrl") is { Length: > 0 } shortUrl ? shortUrl : Text(card, "url"),
                Text(card, "name"),
                DescriptionWithChecklists(Text(card, "desc"), checklists.GetValueOrDefault(id)),
                list.Name ?? "",
                string.Join(", ", cardLabels),
                firstMember,
                Text(card, "due"),
                Text(card, "start"),
                CreatedFromId(id)
            };

            foreach (var comment in comments.GetValueOrDefault(id) ?? [])
                record.Add($"{comment.Date};{comment.Author};{comment.Text}");

            records.Add(record);
        }

        var commentColumns = records.Count == 0 ? 0 : records.Max(r => r.Count) - 10;
        var headers = new List<string> { CardId, CardUrl, Title, Description, List, Labels, Member, DueDate, StartDate, Created };
        headers.AddRange(Enumerable.Repeat(Comment, Math.Max(0, commentColumns)));

        return new ImportTable(headers, records);
    }

    public static string CreatedFromId(string? id)
    {
        if (id == null || id.Length < 8
            || !long.TryParse(id[..8], NumberStyles.HexNumber, CultureInfo.InvariantCulture, out var seconds))
            return "";

        return DateTimeOffset.FromUnixTimeSeconds(seconds).UtcDateTime.ToString("yyyy-MM-ddTHH:mm:ssZ", CultureInfo.InvariantCulture);
    }

    #endregion

    #region Utilities

    private static string DescriptionWithChecklists(string description, List<JsonElement>? checklists)
    {
        if (checklists == null || checklists.Count == 0)
            return description;

        var builder = new StringBuilder(description.TrimEnd());
        foreach (var checklist in checklists)
        {
            if (builder.Length > 0)
                builder.Append("\n\n");
            builder.Append("### ").Append(Text(checklist, "name")).Append('\n');
            foreach (var item in Array(checklist, "checkItems").OrderBy(x => Number(x, "pos")))
                builder.Append(Text(item, "state") == "complete" ? "- [x] " : "- [ ] ").Append(Text(item, "name")).Append('\n');
        }

        return builder.ToString().TrimEnd();
    }

    private static IEnumerable<JsonElement> Array(JsonElement element, string name)
    {
        return element.TryGetProperty(name, out var value) && value.ValueKind == JsonValueKind.Array
            ? value.EnumerateArray()
            : [];
    }

    private static IEnumerable<string> Ids(JsonElement element, string name)
    {
        return Array(element, name).Where(x => x.ValueKind == JsonValueKind.String).Select(x => x.GetString() ?? "");
    }

    private static string Text(JsonElement element, string name)
    {
        return element.TryGetProperty(name, out var value) && value.ValueKind == JsonValueKind.String ? value.GetString() ?? "" : "";
    }

    private static bool Bool(JsonElement element, string name)
    {
        return element.TryGetProperty(name, out var value) && value.ValueKind == JsonValueKind.True;
    }

    private static double Number(JsonElement element, string name)
    {
        return element.TryGetProperty(name, out var value) && value.ValueKind == JsonValueKind.Number ? value.GetDouble() : 0;
    }

    #endregion
}
