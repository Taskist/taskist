namespace Taskist.Core.Common.Import;

public sealed record ImportUserCandidate(int Id, string? Email, string? FullName, string? GitUserName);
