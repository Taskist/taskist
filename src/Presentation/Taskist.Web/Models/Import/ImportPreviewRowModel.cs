namespace Taskist.Web.Models.Import;

public class ImportPreviewRowModel
{
    public int Row { get; set; }

    public string Title { get; set; } = "";

    public string? ExternalKey { get; set; }

    public string? TaskType { get; set; }

    public string? Status { get; set; }

    public string? Assignee { get; set; }

    public string State { get; set; } = "";

    public List<ImportPreviewIssueModel> Issues { get; set; } = [];
}
