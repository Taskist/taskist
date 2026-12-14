namespace Taskist.Web.Models.Import;

public class ImportBatchHeaderModel
{
    public int Id { get; set; }

    public string FileName { get; set; } = "";

    public string ProjectName { get; set; } = "";

    public string? SourceName { get; set; }

    public int TotalRows { get; set; }
}
