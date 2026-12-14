using Taskist.Core.Enums;

namespace Taskist.Core.Common.Import;

public sealed record ImportIssue(int RowNumber, ImportIssueLevel Level, string Code, string? Column = null, string? Value = null);
