namespace Taskist.Service.Import;

public static class ImportErrorCode
{
    public const string FileType = "Import.Error.FileType";
    public const string FileTooLarge = "Import.Error.FileTooLarge";
    public const string Empty = "Import.Error.Empty";
    public const string TooManyRows = "Import.Error.TooManyRows";
    public const string TooManyColumns = "Import.Error.TooManyColumns";
    public const string Unreadable = "Import.Error.Unreadable";
    public const string NotTrelloBoard = "Import.Error.NotTrelloBoard";
    public const string Unexpected = "Import.Error.Unexpected";
    public const string Interrupted = "Import.Error.Interrupted";
}
