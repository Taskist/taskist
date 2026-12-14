using Taskist.Core.Common.Import;

namespace Taskist.Service.Import;

public interface IImportErrorReportBuilder
{
    Task<byte[]> BuildAsync(ImportTable table, IReadOnlyList<ImportRow> rows, int languageId);
}
