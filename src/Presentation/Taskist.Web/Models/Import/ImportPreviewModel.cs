namespace Taskist.Web.Models.Import;

public class ImportPreviewModel
{
    public ImportBatchHeaderModel Batch { get; set; } = new();

    public ImportStepsModel Steps { get; set; } = new();

    public int WillCreate { get; set; }

    public int AlreadyImported { get; set; }

    public int WithErrors { get; set; }

    public int WithWarnings { get; set; }

    public int Shown { get; set; }

    public List<ImportPreviewRowModel> Rows { get; set; } = [];
}
