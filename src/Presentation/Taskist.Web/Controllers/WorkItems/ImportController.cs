using System.Globalization;
using System.Text;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Newtonsoft.Json;
using Newtonsoft.Json.Converters;
using Taskist.Core.Common.Import;
using Taskist.Core.Configuration;
using Taskist.Core.Domain.Import;
using Taskist.Core.Enums;
using Taskist.Service.Import;
using Taskist.Service.Localization;
using Taskist.Service.Messages;
using Taskist.Service.Security;
using Taskist.Service.Users;
using Taskist.Web.Controllers.Common;
using Taskist.Web.Helpers.Attributes;
using Taskist.Web.Models.Import;

namespace Taskist.Web.Controllers.WorkItems;

[CheckPermission(nameof(PermissionProvider.ImportTasks))]
public class ImportController : BaseController
{
    #region Fields

    private const int PreviewRows = 50;
    private const int SampleCount = 3;
    private const int SampleLength = 60;
    private const int MaxSeparatorLength = 3;
    private const int MaxDateFormatLength = 40;
    private const int MaxImportTagLength = 100;
    private const string CustomPrefix = "cf:";
    private const string CreateValue = "new";
    private const string DatedPattern = "dated";

    private static readonly ImportField[] RichTextFields = [ImportField.Description, ImportField.RootCause, ImportField.Resolution];

    private static readonly JsonSerializerSettings JsonSettings = new()
    {
        Converters = [new StringEnumConverter()],
        MaxDepth = 8
    };

    protected readonly IImportService _importService;
    protected readonly IImportLookupService _lookupService;
    protected readonly IImportPresetProvider _presetProvider;
    protected readonly IUserService _userService;
    protected readonly IPermissionService _permissionService;
    protected readonly ILocalizationService _localizationService;
    protected readonly INotificationService _notificationService;
    protected readonly ImportOptions _options;

    #endregion

    #region Ctor

    public ImportController(IImportService importService,
        IImportLookupService lookupService,
        IImportPresetProvider presetProvider,
        IUserService userService,
        IPermissionService permissionService,
        ILocalizationService localizationService,
        INotificationService notificationService,
        ImportOptions options)
    {
        _importService = importService;
        _lookupService = lookupService;
        _presetProvider = presetProvider;
        _userService = userService;
        _permissionService = permissionService;
        _localizationService = localizationService;
        _notificationService = notificationService;
        _options = options;
    }

    #endregion

    #region Actions

    public async Task<IActionResult> Index()
    {
        var isAdmin = await IsAdminAsync();
        var batches = await _importService.GetHistoryAsync(isAdmin ? null : UserId);

        var model = new ImportHistoryModel { ShowAll = isAdmin };
        foreach (var batch in batches.Where(x => x.Status != (int)ImportBatchStatus.Cancelled || x.CreatedById == UserId))
        {
            model.Rows.Add(new ImportHistoryRowModel
            {
                Id = batch.Id,
                FileName = batch.FileName,
                ProjectName = batch.Project?.Name ?? "",
                SourceName = _presetProvider.Get(batch.Preset)?.DisplayName,
                Status = batch.Status,
                StatusText = await StatusTextAsync(batch.Status),
                CreatedBy = batch.CreatedBy == null ? "" : $"{batch.CreatedBy.FirstName} {batch.CreatedBy.LastName}".Trim(),
                CreatedOn = batch.CreatedOn,
                TotalRows = batch.TotalRows,
                CreatedCount = batch.CreatedCount,
                ErrorCount = batch.ErrorCount,
                Url = ResumeUrl(batch)
            });
        }

        return View(model);
    }

    public async Task<IActionResult> Upload(int? project)
    {
        return View(await UploadModelAsync(project, null));
    }

    [HttpPost]
    [RequestSizeLimit(ImportOptions.RequestLimitBytes)]
    [RequestFormLimits(MultipartBodyLengthLimit = ImportOptions.RequestLimitBytes)]
    public async Task<IActionResult> Upload(int? projectId, IFormFile? file)
    {
        var projects = await _userService.GetAllAccessibleProjects(UserId);
        if (projectId is not int id || projects.All(x => x.Id != id))
            return View(await UploadModelAsync(projectId, "Import.Error.ProjectRequired"));

        if (file == null || file.Length == 0)
            return View(await UploadModelAsync(projectId, ImportErrorCode.Empty));

        if (file.Length > _options.MaxFileMegabytes * 1024L * 1024L)
            return View(await UploadModelAsync(projectId, ImportErrorCode.FileTooLarge));

        var catalog = await _lookupService.GetCatalogAsync(id, UserId);
        if (catalog.ReportableTaskTypeIds.Count == 0)
            return View(await UploadModelAsync(projectId, "Import.Error.NoReportRights"));

        byte[] data;
        await using (var stream = file.OpenReadStream())
        using (var buffer = new MemoryStream())
        {
            await stream.CopyToAsync(buffer);
            data = buffer.ToArray();
        }

        var (batch, errorCode) = await _importService.CreateAsync(id, file.FileName, data, UserId);
        if (batch == null)
            return View(await UploadModelAsync(projectId, errorCode ?? ImportErrorCode.Unreadable));

        return RedirectToAction("Columns", new { id = batch.Id });
    }

    public async Task<IActionResult> Columns(int id)
    {
        var batch = await LoadEditableAsync(id);
        if (batch == null)
            return NoData();

        var file = await _importService.ReadAsync(batch);
        if (file.Table == null)
            return await FailedFileAsync(batch, file.ErrorCode);

        var catalog = await _lookupService.GetCatalogAsync(batch.ProjectId, batch.CreatedById);
        return View(await ColumnsModelAsync(batch, file, catalog, null));
    }

    [HttpPost]
    public async Task<IActionResult> Columns(int id, string? columnsJson, string? dateFormat)
    {
        var batch = await LoadEditableAsync(id);
        if (batch == null)
            return NoData();

        var file = await _importService.ReadAsync(batch);
        if (file.Table == null)
            return await FailedFileAsync(batch, file.ErrorCode);

        var catalog = await _lookupService.GetCatalogAsync(batch.ProjectId, batch.CreatedById);
        var columns = ParseColumns(columnsJson, file.Table.Headers.Count, catalog);
        if (columns == null)
            return View(await ColumnsModelAsync(batch, file, catalog, "Import.Columns.Invalid"));

        var mapping = _importService.GetMapping(batch);
        mapping.Columns = columns;
        mapping.DateFormat = CleanDateFormat(dateFormat);
        if (!mapping.Has(ImportField.Title))
            return View(await ColumnsModelAsync(batch, file, catalog, "Import.Columns.TitleRequired", mapping));

        await _importService.SaveMappingAsync(batch, mapping, ImportBatchStatus.Draft);
        return RedirectToAction("Values", new { id = batch.Id });
    }

    [HttpPost]
    public async Task<IActionResult> ChangeSheet(int id, int? sheet)
    {
        var batch = await LoadEditableAsync(id);
        if (batch == null)
            return NoData();

        var file = await _importService.ChangeSheetAsync(batch, sheet ?? 0);
        if (file.Table == null)
            _notificationService.ErrorNotification(await _localizationService.GetResourceAsync(file.ErrorCode ?? ImportErrorCode.Unreadable));

        return RedirectToAction("Columns", new { id = batch.Id });
    }

    public async Task<IActionResult> Values(int id)
    {
        var batch = await LoadEditableAsync(id);
        if (batch == null)
            return NoData();

        var file = await _importService.ReadAsync(batch);
        if (file.Table == null)
            return await FailedFileAsync(batch, file.ErrorCode);

        var mapping = _importService.GetMapping(batch);
        if (!mapping.Has(ImportField.Title))
            return RedirectToAction("Columns", new { id });

        var catalog = await _lookupService.GetCatalogAsync(batch.ProjectId, batch.CreatedById);
        return View(await ValuesModelAsync(batch, file.Table, mapping, catalog, null));
    }

    [HttpPost]
    public async Task<IActionResult> Values(int id, string? valuesJson, int? defaultTaskTypeId, int? defaultSeverityId,
        int? defaultStatusId, bool? tagImported, string? importTag)
    {
        var batch = await LoadEditableAsync(id);
        if (batch == null)
            return NoData();

        var file = await _importService.ReadAsync(batch);
        if (file.Table == null)
            return await FailedFileAsync(batch, file.ErrorCode);

        var mapping = _importService.GetMapping(batch);
        if (!mapping.Has(ImportField.Title))
            return RedirectToAction("Columns", new { id });

        var catalog = await _lookupService.GetCatalogAsync(batch.ProjectId, batch.CreatedById);
        var values = ParseValues(valuesJson);
        if (values == null)
            return View(await ValuesModelAsync(batch, file.Table, mapping, catalog, "Import.Values.Invalid"));

        mapping.Values = values;
        mapping.DefaultTaskTypeId = defaultTaskTypeId;
        mapping.DefaultSeverityId = defaultSeverityId;
        mapping.DefaultStatusId = defaultStatusId;
        var tag = importTag?.Trim();
        mapping.TagImported = tagImported == true && !string.IsNullOrEmpty(tag);
        mapping.ImportTag = string.IsNullOrEmpty(tag) ? null : tag[..Math.Min(tag.Length, MaxImportTagLength)];

        _lookupService.SanitizeValues(catalog, mapping, await AllowedCreatesAsync());
        await _importService.SaveMappingAsync(batch, mapping, ImportBatchStatus.Validated);

        return RedirectToAction("Preview", new { id = batch.Id });
    }

    public async Task<IActionResult> Preview(int id)
    {
        var batch = await LoadEditableAsync(id);
        if (batch == null)
            return NoData();

        if (batch.Status != (int)ImportBatchStatus.Validated)
            return RedirectToAction("Values", new { id });

        var file = await _importService.ReadAsync(batch);
        if (file.Table == null)
            return await FailedFileAsync(batch, file.ErrorCode);

        var mapping = _importService.GetMapping(batch);
        var catalog = await _lookupService.GetCatalogAsync(batch.ProjectId, batch.CreatedById);
        var preview = await _importService.PreviewAsync(catalog, file.Table, mapping);

        var model = new ImportPreviewModel
        {
            Batch = Header(batch),
            Steps = new ImportStepsModel { Current = 4, BatchId = batch.Id, Reached = 4 },
            WillCreate = preview.WillCreate,
            AlreadyImported = preview.AlreadyImported,
            WithErrors = preview.WithErrors,
            WithWarnings = preview.WithWarnings
        };

        var messages = new Dictionary<string, string>();
        var shown = preview.Rows.Where(x => x.Issues.Count > 0).Take(PreviewRows).ToList();
        shown.AddRange(preview.Rows.Where(x => x.Issues.Count == 0).Take(PreviewRows - shown.Count));
        foreach (var row in shown.OrderBy(x => x.RowNumber))
        {
            var rowModel = new ImportPreviewRowModel
            {
                Row = row.RowNumber + 1,
                Title = row.Title,
                ExternalKey = row.ExternalKey,
                TaskType = catalog.NameOf(ImportField.TaskType, row.TaskTypeId),
                Status = catalog.NameOf(ImportField.Status, row.StatusId),
                Assignee = catalog.NameOf(ImportField.Assignee, row.AssigneeId),
                State = row.HasErrors ? "error" : row.AlreadyImported ? "skip" : "new"
            };
            foreach (var issue in row.Issues)
            {
                if (!messages.TryGetValue(issue.Code, out var message))
                    messages[issue.Code] = message = await _localizationService.GetResourceAsync("Import.Issue." + issue.Code);
                var detail = string.Join(" · ", new[] { issue.Column, issue.Value }.Where(x => !string.IsNullOrWhiteSpace(x)));
                rowModel.Issues.Add(new ImportPreviewIssueModel
                {
                    Error = issue.Level == ImportIssueLevel.Error,
                    Message = string.IsNullOrEmpty(detail) ? message : $"{message} ({Truncate(detail, 120)})"
                });
            }
            model.Rows.Add(rowModel);
        }
        model.Shown = model.Rows.Count;

        return View(model);
    }

    [HttpPost]
    public async Task<IActionResult> Run(int id)
    {
        var batch = await LoadEditableAsync(id);
        if (batch == null)
            return NoData();

        if (batch.Status != (int)ImportBatchStatus.Validated)
            return RedirectToAction("Values", new { id });

        await _importService.QueueAsync(batch);
        return RedirectToAction("Detail", new { id });
    }

    public async Task<IActionResult> Detail(int id)
    {
        var batch = await LoadAsync(id);
        if (batch == null)
            return NoData();

        var canUndo = _importService.CanUndo(batch);
        var model = new ImportDetailModel
        {
            Batch = Header(batch),
            Status = batch.Status,
            StatusText = await StatusTextAsync(batch.Status),
            Active = IsActive(batch),
            ProcessedRows = batch.ProcessedRows,
            CreatedCount = batch.CreatedCount,
            SkippedCount = batch.SkippedCount,
            ErrorCount = batch.ErrorCount,
            LastError = batch.LastError?.StartsWith("Import.Error.", StringComparison.Ordinal) == true
                ? await _localizationService.GetResourceAsync(batch.LastError)
                : batch.LastError,
            CreatedBy = batch.CreatedBy == null ? "" : $"{batch.CreatedBy.FirstName} {batch.CreatedBy.LastName}".Trim(),
            CreatedOn = batch.CreatedOn,
            CompletedOn = batch.CompletedOn,
            UndoneOn = batch.UndoneOn,
            HasErrorReport = batch.ErrorReportDocumentId != null,
            CanUndo = canUndo,
            UndoUntil = canUndo ? batch.CompletedOn?.AddDays(_options.UndoDays) : null,
            ChangedSinceImport = canUndo ? await _importService.CountChangedSinceImportAsync(batch) : 0,
            CanCancel = batch.CreatedById == UserId && (IsEditable(batch) || batch.Status == (int)ImportBatchStatus.Failed),
            ResumeUrl = batch.CreatedById == UserId && IsEditable(batch) && batch.FileDocumentId != null ? ResumeUrl(batch) : null,
            BacklogUrl = batch.CreatedCount > 0 && batch.Status == (int)ImportBatchStatus.Completed ? Url.Action("Index", "Backlog") : null
        };

        return View(model);
    }

    public async Task<IActionResult> Status(int id)
    {
        var batch = await LoadAsync(id);
        if (batch == null)
            return NotFound();

        return Json(new
        {
            status = batch.Status,
            statusText = await StatusTextAsync(batch.Status),
            active = IsActive(batch),
            total = batch.TotalRows,
            processed = batch.ProcessedRows,
            created = batch.CreatedCount,
            skipped = batch.SkippedCount,
            errors = batch.ErrorCount
        });
    }

    public async Task<IActionResult> ErrorReport(int id)
    {
        var batch = await LoadAsync(id);
        if (batch == null)
            return NoData();

        var document = await _importService.GetErrorReportAsync(batch);
        if (document?.FileData == null)
            return NoData();

        Response.Headers["X-Content-Type-Options"] = "nosniff";
        return File(document.FileData, "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
            $"import-{batch.Id}-issues.xlsx");
    }

    [HttpPost]
    public async Task<IActionResult> Undo(int id)
    {
        var batch = await LoadAsync(id);
        if (batch == null)
            return NoData();

        if (!_importService.CanUndo(batch))
        {
            _notificationService.ErrorNotification(await _localizationService.GetResourceAsync("Import.Undo.NotAllowed"));
            return RedirectToAction("Detail", new { id });
        }

        var removed = await _importService.UndoAsync(batch);
        var message = await _localizationService.GetResourceAsync("Import.Undo.Done");
        _notificationService.SuccessNotification(string.Format(CultureInfo.CurrentCulture, message, removed));

        return RedirectToAction("Detail", new { id });
    }

    [HttpPost]
    public async Task<IActionResult> Cancel(int id)
    {
        var batch = await LoadAsync(id);
        if (batch == null)
            return NoData();

        await _importService.CancelAsync(batch);
        _notificationService.SuccessNotification(await _localizationService.GetResourceAsync("Import.Cancelled"));

        return RedirectToAction("Index");
    }

    public IActionResult Template()
    {
        var headers = new[]
        {
            "Key", "Title", "Description", "Type", "Priority", "Status", "Module", "Sub-module", "Reporter", "Release",
            "Assignee", "Tester", "Tags", "Start date", "Due date", "Created", "Parent", "URL", "Comment"
        };
        var sample = new[]
        {
            "OLD-1", "Login button does nothing on Safari", "Steps to reproduce: ...", "Bug", "Major", "New", "", "", "", "",
            "user@taskist.org", "", "safari, login", "", "2027-01-31", "2026-11-02", "", "", "2026-11-03;Jane Doe;Seen on 17.1 too"
        };
        var csv = string.Join(",", headers) + "\r\n" + string.Join(",", sample.Select(CsvCell)) + "\r\n";
        var data = Encoding.UTF8.GetPreamble().Concat(Encoding.UTF8.GetBytes(csv)).ToArray();

        return File(data, "text/csv", "taskist-import-template.csv");
    }

    #endregion

    #region Helper

    private async Task<bool> IsAdminAsync()
    {
        var user = await _userService.GetByIdAsync(UserId);
        return user != null && await _userService.IsAdminAsync(user);
    }

    private async Task<ImportBatch?> LoadAsync(int id)
    {
        var batch = await _importService.GetAsync(id);
        if (batch == null)
            return null;

        return batch.CreatedById == UserId || await IsAdminAsync() ? batch : null;
    }

    private async Task<ImportBatch?> LoadEditableAsync(int id)
    {
        var batch = await _importService.GetAsync(id);
        return batch != null && batch.CreatedById == UserId && IsEditable(batch) && batch.FileDocumentId != null ? batch : null;
    }

    private static bool IsEditable(ImportBatch batch)
    {
        return batch.Status is (int)ImportBatchStatus.Draft or (int)ImportBatchStatus.Validated;
    }

    private static bool IsActive(ImportBatch batch)
    {
        return batch.Status is (int)ImportBatchStatus.Queued or (int)ImportBatchStatus.Running;
    }

    private string ResumeUrl(ImportBatch batch)
    {
        return batch.Status switch
        {
            (int)ImportBatchStatus.Draft when batch.CreatedById == UserId => Url.Action("Columns", new { id = batch.Id })!,
            (int)ImportBatchStatus.Validated when batch.CreatedById == UserId => Url.Action("Preview", new { id = batch.Id })!,
            _ => Url.Action("Detail", new { id = batch.Id })!
        };
    }

    private ImportBatchHeaderModel Header(ImportBatch batch) => new()
    {
        Id = batch.Id,
        FileName = batch.FileName,
        ProjectName = batch.Project?.Name ?? "",
        SourceName = _presetProvider.Get(batch.Preset)?.DisplayName,
        TotalRows = batch.TotalRows
    };

    private async Task<string> StatusTextAsync(int status)
    {
        return Enum.IsDefined(typeof(ImportBatchStatus), status)
            ? await _localizationService.GetResourceAsync("ImportBatchStatus." + (ImportBatchStatus)status)
            : status.ToString(CultureInfo.InvariantCulture);
    }

    private async Task<IActionResult> FailedFileAsync(ImportBatch batch, string? errorCode)
    {
        _notificationService.ErrorNotification(await _localizationService.GetResourceAsync(errorCode ?? ImportErrorCode.Unreadable));
        return RedirectToAction("Detail", new { id = batch.Id });
    }

    private async Task<HashSet<ImportField>> AllowedCreatesAsync()
    {
        var allowed = new HashSet<ImportField>();
        if (await _permissionService.AuthorizeAsync(PermissionProvider.ManageModule))
            allowed.Add(ImportField.Module);
        if (await _permissionService.AuthorizeAsync(PermissionProvider.ManageReporter))
            allowed.Add(ImportField.Reporter);
        if (await _permissionService.AuthorizeAsync(PermissionProvider.ManageTags))
            allowed.Add(ImportField.Tags);
        return allowed;
    }

    private async Task<ImportUploadModel> UploadModelAsync(int? projectId, string? errorCode)
    {
        var model = new ImportUploadModel
        {
            ProjectId = projectId,
            MaxFileMegabytes = _options.MaxFileMegabytes,
            MaxRows = _options.MaxRows,
            Presets = _presetProvider.GetAll().Where(x => x.Detect.Count > 0 || x.FileType == "trello").Select(x => x.DisplayName).ToList(),
            ErrorMessage = errorCode == null ? null : await _localizationService.GetResourceAsync(errorCode)
        };

        var projects = await _userService.GetAllAccessibleProjects(UserId);
        var selected = projectId ?? projects.FirstOrDefault()?.Id;
        foreach (var project in projects)
            model.AvailableProjects.Add(new SelectListItem(project.Name, project.Id.ToString(CultureInfo.InvariantCulture), project.Id == selected));

        return model;
    }

    private async Task<ImportColumnsModel> ColumnsModelAsync(ImportBatch batch, ImportFileResult file, ImportCatalog catalog,
        string? errorCode, ImportMapping? posted = null)
    {
        var table = file.Table!;
        var mapping = posted ?? _importService.GetMapping(batch);
        var byColumn = mapping.Columns.GroupBy(x => x.Column).ToDictionary(g => g.Key, g => g.First());

        var model = new ImportColumnsModel
        {
            Batch = Header(batch),
            Steps = new ImportStepsModel { Current = 2, BatchId = batch.Id, Reached = Reached(batch, mapping) },
            DateFormat = mapping.DateFormat,
            ErrorMessage = errorCode == null ? null : await _localizationService.GetResourceAsync(errorCode)
        };

        for (var i = 0; i < table.Headers.Count; i++)
        {
            byColumn.TryGetValue(i, out var column);
            model.Columns.Add(new ImportColumnRowModel
            {
                Index = i,
                Header = table.Headers[i],
                Samples = Samples(table, i),
                Target = column == null ? "" : TargetOf(column),
                Format = column?.Format?.ToString(),
                Separator = column?.Separator,
                DateFormat = column?.DateFormat,
                Pattern = column?.Pattern
            });
        }

        model.AvailableTargets.Add(new SelectListItem(await _localizationService.GetResourceAsync("Import.Columns.Ignore"), ""));
        var fieldsGroup = new SelectListGroup { Name = await _localizationService.GetResourceAsync("Import.Columns.TaskFields") };
        foreach (var field in Enum.GetValues<ImportField>().Where(x => x != ImportField.CustomField))
            model.AvailableTargets.Add(new SelectListItem(await _localizationService.GetResourceAsync("ImportField." + field), field.ToString()) { Group = fieldsGroup });
        if (catalog.CustomFields.Count > 0)
        {
            var customGroup = new SelectListGroup { Name = await _localizationService.GetResourceAsync("Import.Columns.CustomFields") };
            foreach (var field in catalog.CustomFields)
                model.AvailableTargets.Add(new SelectListItem(field.Label, CustomPrefix + field.Id.ToString(CultureInfo.InvariantCulture)) { Group = customGroup });
        }

        foreach (var format in Enum.GetValues<ImportTextFormat>())
            model.AvailableFormats.Add(new SelectListItem(await _localizationService.GetResourceAsync("ImportTextFormat." + format), format.ToString()));

        for (var i = 0; i < file.Sheets.Count; i++)
            model.AvailableSheets.Add(new SelectListItem(file.Sheets[i], i.ToString(CultureInfo.InvariantCulture), i == mapping.Sheet));

        return model;
    }

    private async Task<ImportValuesModel> ValuesModelAsync(ImportBatch batch, ImportTable table, ImportMapping mapping,
        ImportCatalog catalog, string? errorCode)
    {
        var model = new ImportValuesModel
        {
            Batch = Header(batch),
            Steps = new ImportStepsModel { Current = 3, BatchId = batch.Id, Reached = Reached(batch, mapping) },
            TagImported = mapping.TagImported,
            ImportTag = mapping.ImportTag ?? $"import-{batch.Id}",
            ErrorMessage = errorCode == null ? null : await _localizationService.GetResourceAsync(errorCode)
        };

        var noneText = await _localizationService.GetResourceAsync("Import.Values.Leave");
        var defaultText = await _localizationService.GetResourceAsync("Import.Values.UseDefault");
        var createText = await _localizationService.GetResourceAsync("Import.Values.Create");

        foreach (var field in _lookupService.GetValueFields(catalog, table, mapping, _importService.GetPreset(batch), await AllowedCreatesAsync()))
        {
            var fieldModel = new ImportValueFieldModel
            {
                Field = field.Field.ToString(),
                Label = await _localizationService.GetResourceAsync("ImportField." + field.Field),
                Required = field.Required,
                CanCreate = field.CanCreate
            };

            fieldModel.Options.Add(new SelectListItem(field.Required ? defaultText : noneText, ""));
            if (field.CanCreate)
                fieldModel.Options.Add(new SelectListItem(createText, CreateValue));
            foreach (var option in field.Options)
            {
                var text = string.IsNullOrWhiteSpace(option.Hint) ? option.Name : $"{option.Name} ({option.Hint})";
                fieldModel.Options.Add(new SelectListItem(text, option.Id.ToString(CultureInfo.InvariantCulture)));
            }

            foreach (var value in field.Values)
            {
                fieldModel.Values.Add(new ImportValueRowModel
                {
                    Value = value.Value,
                    Count = value.Count,
                    Matched = value.Matched,
                    Selected = value.TargetId?.ToString(CultureInfo.InvariantCulture) ?? (value.Create ? CreateValue : "")
                });
            }
            fieldModel.Unmatched = field.Values.Count(x => x.TargetId == null && !x.Create);
            model.Fields.Add(fieldModel);
        }

        AddDefaults(model.AvailableTaskTypes, catalog.OptionsFor(ImportField.TaskType).Where(x => catalog.ReportableTaskTypeIds.Contains(x.Id)),
            mapping.DefaultTaskTypeId ?? catalog.DefaultTaskTypeId);
        AddDefaults(model.AvailableSeverities, catalog.OptionsFor(ImportField.Severity), mapping.DefaultSeverityId ?? catalog.DefaultSeverityId);
        AddDefaults(model.AvailableStatuses, catalog.OptionsFor(ImportField.Status), mapping.DefaultStatusId ?? catalog.DefaultStatusId);

        return model;
    }

    private static void AddDefaults(List<SelectListItem> list, IEnumerable<ImportOption> options, int? selected)
    {
        foreach (var option in options)
            list.Add(new SelectListItem(option.Name, option.Id.ToString(CultureInfo.InvariantCulture), option.Id == selected));
    }

    private static int Reached(ImportBatch batch, ImportMapping mapping)
    {
        if (batch.Status == (int)ImportBatchStatus.Validated)
            return 4;
        return mapping.Has(ImportField.Title) ? 3 : 2;
    }

    private static string TargetOf(ImportColumnMapping column)
    {
        if (column.Field == ImportField.CustomField)
            return column.CustomFieldId is int id ? CustomPrefix + id.ToString(CultureInfo.InvariantCulture) : "";
        return column.Field?.ToString() ?? "";
    }

    private static List<string> Samples(ImportTable table, int column)
    {
        return table.Rows
            .Select(x => (x.Count > column ? x[column] : "").Trim())
            .Where(x => x.Length > 0)
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .Take(SampleCount)
            .Select(x => Truncate(x.ReplaceLineEndings(" "), SampleLength))
            .ToList();
    }

    private static List<ImportColumnMapping>? ParseColumns(string? json, int columnCount, ImportCatalog catalog)
    {
        List<ColumnInput>? inputs;
        try
        {
            inputs = string.IsNullOrWhiteSpace(json) ? null : JsonConvert.DeserializeObject<List<ColumnInput>>(json, JsonSettings);
        }
        catch (JsonException)
        {
            return null;
        }
        if (inputs == null)
            return null;

        var customIds = catalog.CustomFields.Select(x => x.Id).ToHashSet();
        var result = new List<ImportColumnMapping>();
        foreach (var input in inputs.Where(x => x.Column >= 0 && x.Column < columnCount).GroupBy(x => x.Column).Select(g => g.First()))
        {
            var mapping = new ImportColumnMapping { Column = input.Column };
            var target = input.Target?.Trim() ?? "";
            if (target.StartsWith(CustomPrefix, StringComparison.Ordinal))
            {
                if (!int.TryParse(target[CustomPrefix.Length..], NumberStyles.None, CultureInfo.InvariantCulture, out var customId) || !customIds.Contains(customId))
                    continue;
                mapping.Field = ImportField.CustomField;
                mapping.CustomFieldId = customId;
            }
            else if (Enum.TryParse<ImportField>(target, false, out var field) && Enum.IsDefined(field) && field != ImportField.CustomField
                && !int.TryParse(target, out _))
            {
                mapping.Field = field;
            }
            else
            {
                result.Add(mapping);
                continue;
            }

            if (mapping.Field is ImportField f && RichTextFields.Contains(f)
                && Enum.TryParse<ImportTextFormat>(input.Format, false, out var format) && Enum.IsDefined(format) && !int.TryParse(input.Format, out _))
                mapping.Format = format;
            if (mapping.Field == ImportField.Tags && !string.IsNullOrEmpty(input.Separator))
                mapping.Separator = input.Separator.Length > MaxSeparatorLength ? input.Separator[..MaxSeparatorLength] : input.Separator;
            if (mapping.Field == ImportField.Comments && input.Pattern == DatedPattern)
                mapping.Pattern = DatedPattern;
            mapping.DateFormat = CleanDateFormat(input.DateFormat);

            result.Add(mapping);
        }

        return result;
    }

    private static List<ImportValueMapping>? ParseValues(string? json)
    {
        List<ValueInput>? inputs;
        try
        {
            inputs = string.IsNullOrWhiteSpace(json) ? [] : JsonConvert.DeserializeObject<List<ValueInput>>(json, JsonSettings);
        }
        catch (JsonException)
        {
            return null;
        }
        if (inputs == null)
            return null;

        var result = new List<ImportValueMapping>();
        foreach (var input in inputs)
        {
            if (string.IsNullOrWhiteSpace(input.Value) || !Enum.TryParse<ImportField>(input.Field, false, out var field)
                || !Enum.IsDefined(field) || int.TryParse(input.Field, out _))
                continue;

            var target = input.Target?.Trim() ?? "";
            result.Add(new ImportValueMapping
            {
                Field = field,
                Value = input.Value,
                Create = target == CreateValue,
                TargetId = int.TryParse(target, NumberStyles.None, CultureInfo.InvariantCulture, out var id) && id > 0 ? id : null
            });
        }

        return result;
    }

    private static string? CleanDateFormat(string? value)
    {
        var format = value?.Trim();
        if (string.IsNullOrEmpty(format) || format.Length > MaxDateFormatLength)
            return null;

        try
        {
            _ = DateTime.Now.ToString(format, CultureInfo.InvariantCulture);
            return format;
        }
        catch (FormatException)
        {
            return null;
        }
    }

    private static string Truncate(string value, int length)
    {
        return value.Length <= length ? value : value[..(length - 1)] + "…";
    }

    private static string CsvCell(string value)
    {
        return value.IndexOfAny([',', '"', '\n', '\r']) >= 0 ? "\"" + value.Replace("\"", "\"\"") + "\"" : value;
    }

    #endregion

    #region Nested

    private sealed class ColumnInput
    {
        public int Column { get; set; }

        public string? Target { get; set; }

        public string? Format { get; set; }

        public string? Separator { get; set; }

        public string? DateFormat { get; set; }

        public string? Pattern { get; set; }
    }

    private sealed class ValueInput
    {
        public string? Field { get; set; }

        public string? Value { get; set; }

        public string? Target { get; set; }
    }

    #endregion
}
