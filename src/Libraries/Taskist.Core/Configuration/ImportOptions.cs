namespace Taskist.Core.Configuration;

public class ImportOptions
{
    #region Fields

    public const string SectionName = "Import";

    public const int UploadLimitMegabytes = 50;

    public const long RequestLimitBytes = (UploadLimitMegabytes + 1) * 1024L * 1024L;

    #endregion

    #region Properties

    public int MaxFileMegabytes { get; set; } = 10;

    public int MaxRows { get; set; } = 20000;

    public int MaxColumns { get; set; } = 300;

    public int UndoDays { get; set; } = 30;

    public int DraftRetentionDays { get; set; } = 7;

    #endregion

    #region Methods

    public ImportOptions Normalize()
    {
        MaxFileMegabytes = Math.Clamp(MaxFileMegabytes, 1, UploadLimitMegabytes);
        MaxRows = Math.Clamp(MaxRows, 1, 100000);
        MaxColumns = Math.Clamp(MaxColumns, 1, 1000);
        UndoDays = Math.Clamp(UndoDays, 0, 365);
        DraftRetentionDays = Math.Clamp(DraftRetentionDays, 1, 365);
        return this;
    }

    #endregion
}
