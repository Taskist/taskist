using System.Net;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Taskist.Core.Common.Import;
using Taskist.Core.Domain.Import;
using Taskist.Core.Domain.Users;
using Taskist.Core.Domain.WorkItems;
using Taskist.Core.Enums;
using Taskist.Data.Repository;
using Taskist.Service.Masters;
using Taskist.Service.WorkItems;

namespace Taskist.Service.Import;

public class ImportRunner : IImportRunner
{
    #region Fields

    public const int ChunkSize = 200;
    public const string KeylessSource = "taskist-import";
    private const int MaxTagLength = 100;
    private const int KeyChunkSize = 500;

    protected readonly IImportService _importService;
    protected readonly IImportLookupService _lookupService;
    protected readonly IImportTextConverter _textConverter;
    protected readonly IImportErrorReportBuilder _reportBuilder;
    protected readonly ITagService _tagService;
    protected readonly IDocumentService _documentService;
    protected readonly IRepository<BacklogExternalKey> _externalKeyRepository;
    protected readonly IRepository<User> _userRepository;
    protected readonly ILogger<ImportRunner> _logger;
    protected readonly IServiceScopeFactory _scopeFactory;

    #endregion

    #region Ctor

    public ImportRunner(IImportService importService,
        IImportLookupService lookupService,
        IImportTextConverter textConverter,
        IImportErrorReportBuilder reportBuilder,
        ITagService tagService,
        IDocumentService documentService,
        IRepository<BacklogExternalKey> externalKeyRepository,
        IRepository<User> userRepository,
        ILogger<ImportRunner> logger,
        IServiceScopeFactory scopeFactory)
    {
        _importService = importService;
        _lookupService = lookupService;
        _textConverter = textConverter;
        _reportBuilder = reportBuilder;
        _tagService = tagService;
        _documentService = documentService;
        _externalKeyRepository = externalKeyRepository;
        _userRepository = userRepository;
        _logger = logger;
        _scopeFactory = scopeFactory;
    }

    #endregion

    #region Methods

    public async Task RunAsync(int batchId)
    {
        var batch = await _importService.GetAsync(batchId);
        if (batch == null || batch.Status != (int)ImportBatchStatus.Queued)
            return;

        batch.Status = (int)ImportBatchStatus.Running;
        batch.StartedOn = DateTime.Now;
        batch.ProcessedRows = 0;
        batch.CreatedCount = 0;
        batch.SkippedCount = 0;
        batch.ErrorCount = 0;
        await _importService.UpdateAsync(batch);

        try
        {
            await ImportAsync(batch);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Import batch {BatchId} failed.", batchId);
            await MarkFailedAsync(batchId, ex is InvalidOperationException && ex.Message.StartsWith("Import.Error.", StringComparison.Ordinal)
                ? ex.Message
                : ImportErrorCode.Unexpected);
        }
    }

    #endregion

    #region Utilities

    private async Task MarkFailedAsync(int batchId, string errorCode)
    {
        using var scope = _scopeFactory.CreateScope();
        var service = scope.ServiceProvider.GetRequiredService<IImportService>();
        var failed = await service.GetAsync(batchId);
        if (failed == null)
            return;

        failed.Status = (int)ImportBatchStatus.Failed;
        failed.LastError = errorCode;
        failed.CompletedOn = DateTime.Now;
        await service.UpdateAsync(failed);
    }

    private async Task ImportAsync(ImportBatch batch)
    {
        var file = await _importService.ReadAsync(batch);
        if (file.Table == null)
            throw new InvalidOperationException(file.ErrorCode ?? ImportErrorCode.Unreadable);

        var mapping = _importService.GetMapping(batch);
        var catalog = await _lookupService.GetCatalogAsync(batch.ProjectId, batch.CreatedById);
        await _lookupService.ApplyCreatesAsync(catalog, mapping);
        await _importService.SaveMappingAsync(batch, mapping, ImportBatchStatus.Running);

        var lookups = await _lookupService.BuildLookupsAsync(catalog, file.Table, mapping);
        var rows = ImportRowBuilder.Build(file.Table, mapping, lookups);

        int? importTagId = null;
        if (mapping.TagImported && !string.IsNullOrWhiteSpace(mapping.ImportTag))
        {
            var tagName = mapping.ImportTag.Trim();
            importTagId = (await _tagService.GetOrCreateAsync(tagName.Length > MaxTagLength ? tagName[..MaxTagLength] : tagName))?.Id;
        }

        var sourceLabel = SourceLabel(_importService.GetPreset(batch)?.DisplayName, batch.FileName);
        await RemoveStaleKeysAsync(batch.ProjectId, mapping.Source, rows);

        var created = new Dictionary<int, int>();
        foreach (var chunk in rows.Chunk(ChunkSize))
        {
            using (var scope = _scopeFactory.CreateScope())
            {
                var writer = new TaskWriter(scope.ServiceProvider);
                foreach (var row in chunk)
                {
                    if (row.WillImport)
                    {
                        created[row.RowNumber] = await CreateTaskAsync(writer, batch, mapping, row, importTagId, sourceLabel);
                        batch.CreatedCount++;
                    }
                    else if (row.HasErrors)
                    {
                        batch.ErrorCount++;
                    }
                    else
                    {
                        batch.SkippedCount++;
                    }
                }
            }

            batch.ProcessedRows += chunk.Length;
            await _importService.UpdateAsync(batch);
        }

        var links = rows
            .Where(x => x.ParentRowNumber != null && created.ContainsKey(x.RowNumber) && created.ContainsKey(x.ParentRowNumber.Value))
            .Select(x => (TaskId: created[x.RowNumber], ParentId: created[x.ParentRowNumber!.Value]))
            .ToList();
        foreach (var chunk in links.Chunk(ChunkSize))
        {
            using var scope = _scopeFactory.CreateScope();
            var backlogRepository = scope.ServiceProvider.GetRequiredService<IRepository<Backlog>>();
            var parents = chunk.ToDictionary(x => x.TaskId, x => x.ParentId);
            var ids = parents.Keys.ToList();
            var tasks = await backlogRepository.Table.Where(x => ids.Contains(x.Id)).ToListAsync();
            foreach (var task in tasks)
                task.ParentId = parents[task.Id];
            if (tasks.Count > 0)
                await backlogRepository.UpdateAsync(tasks);
        }

        if (rows.Any(x => x.Issues.Count > 0))
        {
            var languageId = await _userRepository.Table.Where(x => x.Id == batch.CreatedById).Select(x => x.LanguageId).FirstOrDefaultAsync();
            var report = await _reportBuilder.BuildAsync(file.Table, rows, languageId);
            var name = Path.GetFileNameWithoutExtension(batch.FileName) + "-issues.xlsx";
            var document = await _documentService.InsertAsync(report, name, "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet");
            batch.ErrorReportDocumentId = document.Id;
        }

        if (batch.FileDocumentId is int fileId && await _documentService.GetByIdAsync(fileId) is { } upload)
            await _documentService.DeleteAsync(upload);
        batch.FileDocumentId = null;

        batch.Status = (int)ImportBatchStatus.Completed;
        batch.CompletedOn = DateTime.Now;
        await _importService.UpdateAsync(batch);
    }

    private async Task RemoveStaleKeysAsync(int projectId, string source, IEnumerable<ImportRow> rows)
    {
        var keys = rows.Where(x => x.WillImport && x.ExternalKey != null).Select(x => x.ExternalKey!).Distinct(StringComparer.OrdinalIgnoreCase).ToList();
        foreach (var chunk in keys.Chunk(KeyChunkSize))
        {
            var values = chunk.ToList();
            await _externalKeyRepository.DeleteAsync(x => x.ProjectId == projectId && x.Source == source && values.Contains(x.ExternalKey));
        }
    }

    private async Task<int> CreateTaskAsync(TaskWriter writer, ImportBatch batch, ImportMapping mapping, ImportRow row, int? importTagId, string sourceLabel)
    {
        var now = DateTime.Now;
        var task = new Backlog
        {
            Title = row.Title,
            Description = _textConverter.ToHtml(row.Description),
            RootCauseAnalysis = _textConverter.ToHtml(row.RootCause),
            ResolutionDetails = _textConverter.ToHtml(row.Resolution),
            ProjectId = batch.ProjectId,
            TaskTypeId = row.TaskTypeId,
            SeverityId = row.SeverityId,
            StatusId = row.StatusId,
            ModuleId = row.ModuleId,
            SubModuleId = row.SubModuleId,
            ReporterId = row.ReporterId,
            ReleaseId = row.ReleaseId,
            AssigneeId = row.AssigneeId,
            TesterId = row.TesterId,
            DueDate = row.DueDate,
            PlannedStartDate = row.PlannedStartDate,
            ParentId = row.ParentTaskId,
            CommentCount = row.Comments.Count > 0 ? row.Comments.Count : null,
            SourceId = (int)TaskSource.Import,
            CreatedById = batch.CreatedById,
            CreatedOn = row.CreatedOn ?? now
        };

        await writer.Backlogs.InsertImportedAsync(task, History(sourceLabel, row.ExternalKey, row.ExternalUrl, batch.Id));

        var tagIds = row.TagIds.ToList();
        if (importTagId is int tagId && !tagIds.Contains(tagId))
            tagIds.Add(tagId);
        if (tagIds.Count > 0)
            await writer.Tags.InsertAsync(tagIds.Select(id => new BacklogTag { BacklogId = task.Id, TagId = id }).ToList());

        if (row.CustomValues.Count > 0)
        {
            await writer.CustomValues.InsertAsync(row.CustomValues
                .Select(x => new BacklogCustomFieldValue { BacklogId = task.Id, CustomFieldId = x.Key, Value = x.Value })
                .ToList());
        }

        if (row.Comments.Count > 0)
        {
            await writer.Comments.InsertAsync(row.Comments
                .Select(c => new BacklogComment
                {
                    BacklogId = task.Id,
                    Comment = c.Author == null ? c.Text : $"{c.Author}: {c.Text}",
                    CreatedById = batch.CreatedById,
                    CreatedOn = c.Date is DateTime date ? (date.Kind == DateTimeKind.Utc ? date : date.ToUniversalTime()) : DateTime.UtcNow,
                    SystemComment = false
                })
                .ToList());
        }

        await writer.Keys.InsertAsync(new BacklogExternalKey
        {
            BacklogId = task.Id,
            ProjectId = batch.ProjectId,
            Source = row.ExternalKey != null ? mapping.Source : KeylessSource,
            ExternalKey = row.ExternalKey ?? $"{batch.Id}:{row.RowNumber}",
            Url = SafeUrl(row.ExternalUrl),
            ImportBatchId = batch.Id,
            CreatedOn = now
        });

        return task.Id;
    }

    public static string History(string sourceLabel, string? externalKey, string? externalUrl, int batchId)
    {
        var text = "Imported from " + WebUtility.HtmlEncode(sourceLabel)
            + (externalKey != null ? " (" + WebUtility.HtmlEncode(externalKey) + ")" : "")
            + $" by import #{batchId}.";

        var url = SafeUrl(externalUrl);
        return url == null
            ? text
            : text + $" <a href=\"{WebUtility.HtmlEncode(url)}\" target=\"_blank\" rel=\"noopener noreferrer\">Open the original</a>";
    }

    public static string? SafeUrl(string? value)
    {
        if (string.IsNullOrWhiteSpace(value) || value.Length > 1000)
            return null;

        return Uri.TryCreate(value.Trim(), UriKind.Absolute, out var uri) && (uri.Scheme == Uri.UriSchemeHttps || uri.Scheme == Uri.UriSchemeHttp)
            ? uri.AbsoluteUri
            : null;
    }

    public static string SourceLabel(string? presetDisplayName, string fileName)
    {
        if (string.IsNullOrWhiteSpace(presetDisplayName))
            return fileName;

        var cut = presetDisplayName.IndexOf(" (", StringComparison.Ordinal);
        return cut > 0 ? presetDisplayName[..cut] : presetDisplayName;
    }

    #endregion

    #region Nested

    private sealed class TaskWriter
    {
        public TaskWriter(IServiceProvider services)
        {
            Backlogs = services.GetRequiredService<IBacklogService>();
            Tags = services.GetRequiredService<IRepository<BacklogTag>>();
            Comments = services.GetRequiredService<IRepository<BacklogComment>>();
            CustomValues = services.GetRequiredService<IRepository<BacklogCustomFieldValue>>();
            Keys = services.GetRequiredService<IRepository<BacklogExternalKey>>();
        }

        public IBacklogService Backlogs { get; }

        public IRepository<BacklogTag> Tags { get; }

        public IRepository<BacklogComment> Comments { get; }

        public IRepository<BacklogCustomFieldValue> CustomValues { get; }

        public IRepository<BacklogExternalKey> Keys { get; }
    }

    #endregion
}
