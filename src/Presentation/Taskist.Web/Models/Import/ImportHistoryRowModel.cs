namespace Taskist.Web.Models.Import;

public class ImportHistoryRowModel
{
    public int Id { get; set; }

    public string FileName { get; set; } = "";

    public string ProjectName { get; set; } = "";

    public string? SourceName { get; set; }

    public int Status { get; set; }

    public string StatusText { get; set; } = "";

    public string CreatedBy { get; set; } = "";

    public DateTime CreatedOn { get; set; }

    public int TotalRows { get; set; }

    public int CreatedCount { get; set; }

    public int ErrorCount { get; set; }

    public string Url { get; set; } = "";
}
