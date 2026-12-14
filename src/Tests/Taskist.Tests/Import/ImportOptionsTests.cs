using Taskist.Core.Configuration;

namespace Taskist.Tests.Import;

public class ImportOptionsTests
{
    #region Tests

    [Fact]
    public void Normalize_ClampsToSafeLimits()
    {
        var options = new ImportOptions { MaxFileMegabytes = 500, MaxRows = 0, MaxColumns = -1, UndoDays = 9999, DraftRetentionDays = 0 }.Normalize();

        Assert.Equal(ImportOptions.UploadLimitMegabytes, options.MaxFileMegabytes);
        Assert.Equal(1, options.MaxRows);
        Assert.Equal(1, options.MaxColumns);
        Assert.Equal(365, options.UndoDays);
        Assert.Equal(1, options.DraftRetentionDays);
    }

    [Fact]
    public void Normalize_KeepsDefaults()
    {
        var options = new ImportOptions().Normalize();

        Assert.Equal(10, options.MaxFileMegabytes);
        Assert.Equal(20000, options.MaxRows);
        Assert.Equal(300, options.MaxColumns);
        Assert.Equal(30, options.UndoDays);
        Assert.Equal(7, options.DraftRetentionDays);
    }

    [Fact]
    public void RequestLimit_CoversTheLargestUpload()
    {
        Assert.True(ImportOptions.RequestLimitBytes > ImportOptions.UploadLimitMegabytes * 1024L * 1024L);
    }

    #endregion
}
