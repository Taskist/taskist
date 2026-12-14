using Taskist.Core.Enums;

namespace Taskist.Core.Common.Import;

public sealed record ImportCustomFieldSpec(int Id, string Label, FieldType Type, IReadOnlyList<string> Options);
