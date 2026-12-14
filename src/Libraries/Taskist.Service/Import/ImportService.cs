using Hangfire;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Newtonsoft.Json;
using Newtonsoft.Json.Converters;
using Taskist.Core.Common.Import;
using Taskist.Core.Configuration;
using Taskist.Core.Domain.Import;
using Taskist.Core.Domain.Masters;
using Taskist.Core.Domain.WorkItems;
using Taskist.Core.Enums;
using Taskist.Data.Repository;
using Taskist.Service.Masters;

namespace Taskist.Service.Import;

public class ImportService : IImportService
{
    #region Fields

    private const int MaxFileNameLength = 260;
    private const string GenericPreset = "generic";
    public const int StaleRunHours = 6;

    private static readonly JsonSerializerSettings JsonSettings = new()
    {
        Converters = [new StringEnumConverter()],
        NullValueHandling = NullValueHandling.Ignore
    };

    protected readonly IRepository<ImportBatch> _batchRepository;
    protected readonly IRepository<BacklogExternalKey> _externalKeyRepository;
    protected readonly IRepository<Backlog> _backlogRepository;
    protected readonly IDocumentService _documentService;
    protected readonly IImportFileReader _fileReader;
    protected readonly IImportPresetProvider _presetProvider;
    protected readonly IImportLookupService _lookupService;
    protected readonly IBackgroundJobClient _backgroundJobClient;
    protected readonly BackgroundJobMode _backgroundJobMode;
    protected readonly IServiceProvider _serviceProvider;
    protected readonly ImportOptions _options;

    #endregion

    #region Ctor

    public ImportService(IRepository<ImportBatch> batchRepository,
        IRepository<BacklogExternalKey> externalKeyRepository,
        IRepository<Backlog> backlogRepository,
        IDocumentService documentService,
        IImportFileReader fileReader,
        IImportPresetProvider presetProvider,
        IImportLookupService lookupService,
        IBackgroundJobClient backgroundJobClient,
        BackgroundJobMode backgroundJobMode,
        IServiceProvider serviceProvider,
        ImportOptions options)
    {
        _batchRepository = batchRepository;
        _externalKeyRepository = externalKeyRepository;
        _backlogRepository = backlogRepository;
        _documentService = documentService;
        _fileReader = fileReader;
        _presetProvider = presetProvider;
        _lookupService = lookupService;
        _backgroundJobClient = backgroundJobClient;
        _backgroundJobMode = backgroundJobMode;
        _serviceProvider = serviceProvider;
        _options = options;
    }

    #endregion

    #region Methods

    public async Task<(ImportBatch? Batch, string? ErrorCode)> CreateAsync(int projectId, string fileName, byte[] data, int userId)
    {
        var safeName = Path.GetFileName(fileName ?? "");
        if (safeName.Length > MaxFileNameLength)
            safeName = safeName[^MaxFileNameLength..];

        var file = _fileReader.Read(data, safeName);
        if (file.Table == null)
            return (null, file.ErrorCode);

        var preset = file.Kind == ImportFileReader.Trello
            ? _presetProvider.Get("trello")
            : ImportPresetDetector.Detect(_presetProvider.GetAll().Where(x => x.FileType != "trello"), file.Table.Headers);

        var signature = file.Table.Signature;
        var mapping = await PreviousMappingAsync(projectId, signature) ?? new ImportMapping
        {
            Source = preset?.Source ?? "csv",
            DateFormat = preset?.DateFormat,
            Columns = SuggestColumns(preset, file.Table.Headers)
        };
        mapping.Sheet = 0;

        var document = await _documentService.InsertAsync(data, safeName, ContentType(safeName));
        var batch = new ImportBatch
        {
            ProjectId = projectId,
            FileName = safeName,
            FileDocumentId = document.Id,
            Preset = preset?.Name,
            Source = mapping.Source,
            MappingJson = Serialize(mapping),
            HeaderSignature = signature,
            Status = (int)ImportBatchStatus.Draft,
            TotalRows = file.Table.Rows.Count,
            CreatedById = userId,
            CreatedOn = DateTime.Now
        };
        await _batchRepository.InsertAsync(batch);

        return (batch, null);
    }

    public async Task<ImportBatch?> GetAsync(int id)
    {
        return id <= 0 ? null : await _batchRepository.GetByIdAsync(id);
    }

    public async Task<IList<ImportBatch>> GetHistoryAsync(int? userId, int take = 100)
    {
        return await _batchRepository.Table
            .Where(x => userId == null || x.CreatedById == userId)
            .OrderByDescending(x => x.Id)
            .Take(take)
            .ToListAsync();
    }

    public ImportMapping GetMapping(ImportBatch batch)
    {
        if (string.IsNullOrWhiteSpace(batch.MappingJson))
            return new ImportMapping { Source = batch.Source };

        return JsonConvert.DeserializeObject<ImportMapping>(batch.MappingJson, JsonSettings) ?? new ImportMapping { Source = batch.Source };
    }

    public ImportPreset? GetPreset(ImportBatch batch) => _presetProvider.Get(batch.Preset);

    public async Task SaveMappingAsync(ImportBatch batch, ImportMapping mapping, ImportBatchStatus status)
    {
        batch.MappingJson = Serialize(mapping);
        batch.Source = mapping.Source;
        batch.Status = (int)status;
        await _batchRepository.UpdateAsync(batch);
    }

    public async Task UpdateAsync(ImportBatch batch)
    {
        await _batchRepository.UpdateAsync(batch);
    }

    public async Task<ImportFileResult> ReadAsync(ImportBatch batch)
    {
        var document = batch.FileDocumentId is int id ? await _documentService.GetByIdAsync(id) : null;
        if (document?.FileData == null)
            return ImportFileResult.Fail(ImportErrorCode.Unreadable);

        return _fileReader.Read(document.FileData, batch.FileName, GetMapping(batch).Sheet);
    }

    public async Task<ImportFileResult> ChangeSheetAsync(ImportBatch batch, int sheet)
    {
        var document = batch.FileDocumentId is int id ? await _documentService.GetByIdAsync(id) : null;
        if (document?.FileData == null)
            return ImportFileResult.Fail(ImportErrorCode.Unreadable);

        var file = _fileReader.Read(document.FileData, batch.FileName, sheet);
        if (file.Table == null)
            return file;

        var preset = ImportPresetDetector.Detect(_presetProvider.GetAll().Where(x => x.FileType != "trello"), file.Table.Headers);
        var mapping = new ImportMapping
        {
            Sheet = Math.Clamp(sheet, 0, Math.Max(0, file.Sheets.Count - 1)),
            Source = preset?.Source ?? "csv",
            DateFormat = preset?.DateFormat,
            Columns = SuggestColumns(preset, file.Table.Headers)
        };
        batch.Preset = preset?.Name;
        batch.HeaderSignature = file.Table.Signature;
        batch.TotalRows = file.Table.Rows.Count;
        await SaveMappingAsync(batch, mapping, ImportBatchStatus.Draft);

        return file;
    }

    public async Task<ImportPreview> PreviewAsync(ImportCatalog catalog, ImportTable table, ImportMapping mapping)
    {
        var lookups = await _lookupService.BuildLookupsAsync(catalog, table, mapping);
        return new ImportPreview { Rows = ImportRowBuilder.Build(table, mapping, lookups) };
    }

    public async Task QueueAsync(ImportBatch batch)
    {
        batch.Status = (int)ImportBatchStatus.Queued;
        batch.LastError = null;
        await _batchRepository.UpdateAsync(batch);

        if (_backgroundJobMode.ServerEnabled)
        {
            _backgroundJobClient.Enqueue<IImportRunner>(runner => runner.RunAsync(batch.Id));
            return;
        }

        await _serviceProvider.GetRequiredService<IImportRunner>().RunAsync(batch.Id);
    }

    public bool CanUndo(ImportBatch batch)
    {
        return batch.Status is (int)ImportBatchStatus.Completed or (int)ImportBatchStatus.Failed
            && batch.CreatedCount > 0
            && batch.CompletedOn is DateTime completed
            && completed.AddDays(_options.UndoDays) > DateTime.Now;
    }

    public async Task<int> CountChangedSinceImportAsync(ImportBatch batch)
    {
        var completed = batch.CompletedOn ?? DateTime.Now;
        return await _externalKeyRepository.Table
            .Where(x => x.ImportBatchId == batch.Id)
            .Join(_backlogRepository.Table, k => k.BacklogId, b => b.Id, (k, b) => b)
            .CountAsync(b => !b.Deleted && b.ModifiedOn != null && b.ModifiedOn > completed);
    }

    public async Task<int> UndoAsync(ImportBatch batch)
    {
        if (!CanUndo(batch))
            return 0;

        var taskIds = await _externalKeyRepository.Table
            .Where(x => x.ImportBatchId == batch.Id)
            .Select(x => x.BacklogId)
            .ToListAsync();

        var removed = 0;
        foreach (var chunk in taskIds.Chunk(500))
        {
            var ids = chunk.ToList();
            var tasks = await _backlogRepository.Table.Where(x => ids.Contains(x.Id) && !x.Deleted).ToListAsync();
            foreach (var task in tasks)
                task.Deleted = true;
            if (tasks.Count > 0)
                await _backlogRepository.UpdateAsync(tasks);
            removed += tasks.Count;
        }

        await _externalKeyRepository.DeleteAsync(x => x.ImportBatchId == batch.Id);

        batch.Status = (int)ImportBatchStatus.Undone;
        batch.UndoneOn = DateTime.Now;
        await _batchRepository.UpdateAsync(batch);

        return removed;
    }

    public async Task CancelAsync(ImportBatch batch)
    {
        if (batch.Status is not ((int)ImportBatchStatus.Draft or (int)ImportBatchStatus.Validated or (int)ImportBatchStatus.Failed))
            return;

        await DeleteFileAsync(batch);
        batch.Status = (int)ImportBatchStatus.Cancelled;
        await _batchRepository.UpdateAsync(batch);
    }

    public async Task<Document?> GetErrorReportAsync(ImportBatch batch)
    {
        return batch.ErrorReportDocumentId is int id ? await _documentService.GetByIdAsync(id) : null;
    }

    public async Task CleanupAsync()
    {
        var cutoff = DateTime.Now.AddDays(-_options.DraftRetentionDays);
        var stale = await _batchRepository.Table
            .Where(x => x.FileDocumentId != null && x.CreatedOn < cutoff
                && (x.Status == (int)ImportBatchStatus.Draft || x.Status == (int)ImportBatchStatus.Validated || x.Status == (int)ImportBatchStatus.Failed))
            .ToListAsync();

        foreach (var batch in stale)
        {
            await DeleteFileAsync(batch);
            batch.Status = (int)ImportBatchStatus.Cancelled;
            await _batchRepository.UpdateAsync(batch);
        }

        var runCutoff = DateTime.Now.AddHours(-StaleRunHours);
        var stuck = await _batchRepository.Table
            .Where(x => (x.Status == (int)ImportBatchStatus.Queued || x.Status == (int)ImportBatchStatus.Running)
                && (x.StartedOn ?? x.CreatedOn) < runCutoff)
            .ToListAsync();

        foreach (var batch in stuck)
        {
            batch.Status = (int)ImportBatchStatus.Failed;
            batch.LastError = ImportErrorCode.Interrupted;
            batch.CompletedOn = DateTime.Now;
            await _batchRepository.UpdateAsync(batch);
        }
    }

    #endregion

    #region Utilities

    private async Task<ImportMapping?> PreviousMappingAsync(int projectId, string signature)
    {
        var previous = await _batchRepository.Table
            .Where(x => x.ProjectId == projectId && x.HeaderSignature == signature && x.MappingJson != null
                && x.Status != (int)ImportBatchStatus.Draft && x.Status != (int)ImportBatchStatus.Cancelled)
            .OrderByDescending(x => x.Id)
            .Select(x => x.MappingJson)
            .FirstOrDefaultAsync();

        return previous == null ? null : JsonConvert.DeserializeObject<ImportMapping>(previous, JsonSettings);
    }

    private List<ImportColumnMapping> SuggestColumns(ImportPreset? preset, IReadOnlyList<string> headers)
    {
        return ImportPresetDetector.SuggestColumns(preset ?? _presetProvider.Get(GenericPreset), headers);
    }

    private async Task DeleteFileAsync(ImportBatch batch)
    {
        if (batch.FileDocumentId is not int id)
            return;

        var document = await _documentService.GetByIdAsync(id);
        if (document != null)
            await _documentService.DeleteAsync(document);
        batch.FileDocumentId = null;
    }

    private static string ContentType(string fileName)
    {
        return Path.GetExtension(fileName).ToLowerInvariant() switch
        {
            ".xlsx" => "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
            ".json" => "application/json",
            _ => "text/csv"
        };
    }

    public static string Serialize(ImportMapping mapping) => JsonConvert.SerializeObject(mapping, JsonSettings);

    #endregion
}
