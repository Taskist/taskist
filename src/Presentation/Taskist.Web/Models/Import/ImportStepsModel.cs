namespace Taskist.Web.Models.Import;

public class ImportStepsModel
{
    public int Current { get; set; }

    public int? BatchId { get; set; }

    public int Reached { get; set; }
}
