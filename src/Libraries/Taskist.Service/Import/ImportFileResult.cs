using Taskist.Core.Common.Import;

namespace Taskist.Service.Import;

public sealed record ImportFileResult(ImportTable? Table, string Kind, IReadOnlyList<string> Sheets, string? ErrorCode)
{
    public static ImportFileResult Fail(string errorCode) => new(null, "", [], errorCode);
}
