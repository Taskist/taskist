using Taskist.Core.Common.Import;
using Taskist.Core.Domain.Import;
using Taskist.Core.Domain.Masters;
using Taskist.Core.Enums;

namespace Taskist.Service.Import;

public interface IImportService
{
    Task<(ImportBatch? Batch, string? ErrorCode)> CreateAsync(int projectId, string fileName, byte[] data, int userId);

    Task<ImportBatch?> GetAsync(int id);

    Task<IList<ImportBatch>> GetHistoryAsync(int? userId, int take = 100);

    ImportMapping GetMapping(ImportBatch batch);

    ImportPreset? GetPreset(ImportBatch batch);

    Task SaveMappingAsync(ImportBatch batch, ImportMapping mapping, ImportBatchStatus status);

    Task UpdateAsync(ImportBatch batch);

    Task<ImportFileResult> ReadAsync(ImportBatch batch);

    Task<ImportFileResult> ChangeSheetAsync(ImportBatch batch, int sheet);

    Task<ImportPreview> PreviewAsync(ImportCatalog catalog, ImportTable table, ImportMapping mapping);

    Task QueueAsync(ImportBatch batch);

    bool CanUndo(ImportBatch batch);

    Task<int> CountChangedSinceImportAsync(ImportBatch batch);

    Task<int> UndoAsync(ImportBatch batch);

    Task CancelAsync(ImportBatch batch);

    Task<Document?> GetErrorReportAsync(ImportBatch batch);

    Task CleanupAsync();
}
