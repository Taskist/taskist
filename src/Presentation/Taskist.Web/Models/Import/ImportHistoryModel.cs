namespace Taskist.Web.Models.Import;

public class ImportHistoryModel
{
    public bool ShowAll { get; set; }

    public List<ImportHistoryRowModel> Rows { get; set; } = [];
}
