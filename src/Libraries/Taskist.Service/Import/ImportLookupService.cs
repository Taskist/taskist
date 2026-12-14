using Microsoft.EntityFrameworkCore;
using Taskist.Core.Common.Import;
using Taskist.Core.Domain.Import;
using Taskist.Core.Domain.Masters;
using Taskist.Core.Domain.Users;
using Taskist.Core.Domain.WorkItems;
using Taskist.Core.Enums;
using Taskist.Data.Repository;
using Taskist.Service.Masters;
using Taskist.Service.WorkItems;

namespace Taskist.Service.Import;

public class ImportLookupService : IImportLookupService
{
    #region Fields

    public const int MaxValuesPerField = 1000;
    private const int MaxNameLength = 100;

    protected readonly IRepository<TaskType> _taskTypeRepository;
    protected readonly IRepository<Severity> _severityRepository;
    protected readonly IRepository<Status> _statusRepository;
    protected readonly IRepository<Module> _moduleRepository;
    protected readonly IRepository<SubModule> _subModuleRepository;
    protected readonly IRepository<Reporter> _reporterRepository;
    protected readonly IRepository<Tag> _tagRepository;
    protected readonly IRepository<CustomField> _customFieldRepository;
    protected readonly IRepository<User> _userRepository;
    protected readonly IRepository<UserProjectMap> _userProjectMapRepository;
    protected readonly IRepository<BacklogExternalKey> _externalKeyRepository;
    protected readonly IRepository<Backlog> _backlogRepository;
    protected readonly IReleaseService _releaseService;
    protected readonly ITagService _tagService;

    #endregion

    #region Ctor

    public ImportLookupService(IRepository<TaskType> taskTypeRepository,
        IRepository<Severity> severityRepository,
        IRepository<Status> statusRepository,
        IRepository<Module> moduleRepository,
        IRepository<SubModule> subModuleRepository,
        IRepository<Reporter> reporterRepository,
        IRepository<Tag> tagRepository,
        IRepository<CustomField> customFieldRepository,
        IRepository<User> userRepository,
        IRepository<UserProjectMap> userProjectMapRepository,
        IRepository<BacklogExternalKey> externalKeyRepository,
        IRepository<Backlog> backlogRepository,
        IReleaseService releaseService,
        ITagService tagService)
    {
        _taskTypeRepository = taskTypeRepository;
        _severityRepository = severityRepository;
        _statusRepository = statusRepository;
        _moduleRepository = moduleRepository;
        _subModuleRepository = subModuleRepository;
        _reporterRepository = reporterRepository;
        _tagRepository = tagRepository;
        _customFieldRepository = customFieldRepository;
        _userRepository = userRepository;
        _userProjectMapRepository = userProjectMapRepository;
        _externalKeyRepository = externalKeyRepository;
        _backlogRepository = backlogRepository;
        _releaseService = releaseService;
        _tagService = tagService;
    }

    #endregion

    #region Methods

    public async Task<ImportCatalog> GetCatalogAsync(int projectId, int userId)
    {
        var catalog = new ImportCatalog { ProjectId = projectId };

        var projectMap = await _userProjectMapRepository.Table.AsNoTracking()
            .FirstOrDefaultAsync(x => x.ProjectId == projectId && x.UserId == userId);
        var reportableGroups = new HashSet<int>();
        if (projectMap?.CanReportToDo == true) reportableGroups.Add((int)TaskTypeGroup.ToDo);
        if (projectMap?.CanReportCR == true) reportableGroups.Add((int)TaskTypeGroup.CR);
        if (projectMap?.CanReportBug == true) reportableGroups.Add((int)TaskTypeGroup.Bug);

        var taskTypes = await _taskTypeRepository.Table.AsNoTracking()
            .Where(x => x.Active && !x.Deleted).OrderBy(x => x.Id).ToListAsync();
        catalog.Options[ImportField.TaskType] = taskTypes.Select(x => new ImportOption(x.Id, x.Name)).ToList();
        catalog.ReportableTaskTypeIds.UnionWith(taskTypes.Where(x => reportableGroups.Contains(x.GroupId)).Select(x => x.Id));
        catalog.DefaultTaskTypeId = taskTypes.Where(x => catalog.ReportableTaskTypeIds.Contains(x.Id)).Select(x => (int?)x.Id).FirstOrDefault();

        var severities = await _severityRepository.Table.AsNoTracking()
            .Where(x => x.Active && !x.Deleted).OrderBy(x => x.Id).ToListAsync();
        catalog.Options[ImportField.Severity] = severities.Select(x => new ImportOption(x.Id, x.Name)).ToList();
        catalog.DefaultSeverityId = severities.Select(x => (int?)x.Id).FirstOrDefault();

        var statuses = await _statusRepository.Table.AsNoTracking()
            .Where(x => x.Active && !x.Deleted && (x.ProjectId == null || x.ProjectId == projectId)).OrderBy(x => x.Id).ToListAsync();
        catalog.Options[ImportField.Status] = statuses.Select(x => new ImportOption(x.Id, x.Name)).ToList();
        catalog.DefaultStatusId = statuses.Where(x => x.GroupId == (int)StatusGroup.New).Select(x => (int?)x.Id).FirstOrDefault();

        var modules = await _moduleRepository.Table.AsNoTracking()
            .Where(x => x.Active && !x.Deleted && (x.ProjectId == null || x.ProjectId == projectId)).OrderBy(x => x.Name).ToListAsync();
        catalog.Options[ImportField.Module] = modules.Select(x => new ImportOption(x.Id, x.Name)).ToList();

        var moduleIds = modules.Select(x => x.Id).ToList();
        var moduleNames = modules.ToDictionary(x => x.Id, x => x.Name);
        var subModules = await _subModuleRepository.Table.AsNoTracking()
            .Where(x => x.Active && !x.Deleted && moduleIds.Contains(x.ModuleId)).OrderBy(x => x.Name).ToListAsync();
        catalog.Options[ImportField.SubModule] = subModules.Select(x => new ImportOption(x.Id, x.Name, moduleNames[x.ModuleId])).ToList();
        foreach (var subModule in subModules)
            catalog.SubModuleModules[subModule.Id] = subModule.ModuleId;

        var reporters = await _reporterRepository.Table.AsNoTracking()
            .Where(x => x.Active && !x.Deleted && (x.ProjectId == null || x.ProjectId == projectId)).OrderBy(x => x.Name).ToListAsync();
        catalog.Options[ImportField.Reporter] = reporters.Select(x => new ImportOption(x.Id, x.Name)).ToList();

        var releases = await _releaseService.GetAllActiveByProjectAsync(projectId);
        catalog.Options[ImportField.Release] = releases.OrderByDescending(x => x.ReleaseDate).Select(x => new ImportOption(x.Id, x.Name)).ToList();

        var tags = await _tagRepository.Table.AsNoTracking()
            .Where(x => x.Active && !x.Deleted).OrderBy(x => x.Name).ToListAsync();
        catalog.Options[ImportField.Tags] = tags.Select(x => new ImportOption(x.Id, x.Name)).ToList();

        catalog.MemberIds.UnionWith(await _userProjectMapRepository.Table.AsNoTracking()
            .Where(x => x.ProjectId == projectId).Select(x => x.UserId).ToListAsync());

        var memberIds = catalog.MemberIds.ToList();
        var users = await _userRepository.Table.AsNoTracking()
            .Where(x => !x.Deleted && !x.SystemAccount && memberIds.Contains(x.Id))
            .Select(x => new { x.Id, x.FirstName, x.LastName, x.Email, x.GitUserName })
            .ToListAsync();
        foreach (var user in users.OrderBy(x => x.FirstName).ThenBy(x => x.LastName))
        {
            var name = $"{user.FirstName} {user.LastName}".Trim();
            catalog.Users.Add(new ImportUserCandidate(user.Id, user.Email, name, user.GitUserName));
        }
        catalog.Options[ImportField.Assignee] = catalog.Users.Select(x => new ImportOption(x.Id, x.FullName ?? "", x.Email)).ToList();

        var customFields = await _customFieldRepository.Table.AsNoTracking()
            .Where(x => x.ProjectId == projectId).OrderBy(x => x.Label).ToListAsync();
        foreach (var field in customFields)
        {
            var options = (field.Options ?? "").Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
            catalog.CustomFields.Add(new ImportCustomFieldSpec(field.Id, field.Label, (FieldType)field.FieldType, options));
        }

        return catalog;
    }

    public List<ImportValueField> GetValueFields(ImportCatalog catalog, ImportTable table, ImportMapping mapping, ImportPreset? preset,
        IReadOnlySet<ImportField> allowedCreates)
    {
        var result = new List<ImportValueField>();
        foreach (var field in ImportCatalog.LookupFields.Where(mapping.Has))
        {
            var options = catalog.OptionsFor(field);
            var canCreate = allowedCreates.Contains(field);
            var saved = mapping.Values.Where(x => x.Field == field)
                .GroupBy(x => ImportNameMatcher.Normalize(x.Value))
                .ToDictionary(g => g.Key, g => g.First());

            var choices = new List<ImportValueChoice>();
            foreach (var (value, count) in DistinctValues(table, mapping, field).Take(MaxValuesPerField))
            {
                var choice = new ImportValueChoice { Value = value, Count = count };
                if (saved.TryGetValue(ImportNameMatcher.Normalize(value), out var previous))
                {
                    choice.TargetId = previous.TargetId is int id && catalog.IsValidTarget(field, id) ? id : null;
                    choice.Create = canCreate && previous.Create && choice.TargetId == null;
                }
                else
                {
                    choice.TargetId = Suggest(catalog, field, options, value, preset);
                    choice.Create = canCreate && choice.TargetId == null;
                }

                choice.Matched = choice.TargetId != null;
                choices.Add(choice);
            }

            result.Add(new ImportValueField
            {
                Field = field,
                Required = ImportCatalog.RequiredFields.Contains(field),
                CanCreate = canCreate,
                Options = options,
                Values = choices
            });
        }

        return result;
    }

    public void SanitizeValues(ImportCatalog catalog, ImportMapping mapping, IReadOnlySet<ImportField> allowedCreates)
    {
        mapping.Values = mapping.Values
            .Where(x => ImportCatalog.LookupFields.Contains(x.Field) && !string.IsNullOrWhiteSpace(x.Value))
            .GroupBy(x => (x.Field, Key: ImportNameMatcher.Normalize(x.Value)))
            .Select(g => g.First())
            .ToList();

        foreach (var value in mapping.Values)
        {
            value.Value = value.Value.Trim();
            if (value.TargetId is int id && !catalog.IsValidTarget(value.Field, id))
                value.TargetId = null;
            value.Create = value.Create && value.TargetId == null && allowedCreates.Contains(value.Field);
        }

        if (mapping.DefaultTaskTypeId is int typeId && !catalog.ReportableTaskTypeIds.Contains(typeId))
            mapping.DefaultTaskTypeId = null;
        if (mapping.DefaultSeverityId is int severityId && !catalog.IsValidTarget(ImportField.Severity, severityId))
            mapping.DefaultSeverityId = null;
        if (mapping.DefaultStatusId is int statusId && !catalog.IsValidTarget(ImportField.Status, statusId))
            mapping.DefaultStatusId = null;

        var customIds = catalog.CustomFields.Select(x => x.Id).ToHashSet();
        foreach (var column in mapping.Columns.Where(x => x.Field == ImportField.CustomField))
        {
            if (column.CustomFieldId is not int customId || !customIds.Contains(customId))
                column.Field = null;
        }
    }

    public async Task<ImportLookups> BuildLookupsAsync(ImportCatalog catalog, ImportTable table, ImportMapping mapping)
    {
        var lookups = new ImportLookups
        {
            DefaultTaskTypeId = mapping.DefaultTaskTypeId ?? catalog.DefaultTaskTypeId,
            DefaultSeverityId = mapping.DefaultSeverityId ?? catalog.DefaultSeverityId,
            DefaultStatusId = mapping.DefaultStatusId ?? catalog.DefaultStatusId
        };
        lookups.ReportableTaskTypeIds.UnionWith(catalog.ReportableTaskTypeIds);
        lookups.ProjectMemberIds.UnionWith(catalog.MemberIds);
        foreach (var pair in catalog.SubModuleModules)
            lookups.SubModuleModules[pair.Key] = pair.Value;
        foreach (var spec in catalog.CustomFields)
            lookups.CustomFields[spec.Id] = spec;

        var placeholder = 0;
        foreach (var value in mapping.Values)
        {
            if (value.Create && value.TargetId == null)
            {
                placeholder--;
                var key = value.Field == ImportField.Tester ? ImportField.Assignee : value.Field;
                if (!catalog.Options.TryGetValue(key, out var options))
                    catalog.Options[key] = options = [];
                options.Add(new ImportOption(placeholder, value.Value));
                lookups.Set(value.Field, value.Value, placeholder);
            }
            else
            {
                lookups.Set(value.Field, value.Value, value.TargetId);
            }
        }

        if (mapping.Has(ImportField.ExternalKey) || mapping.Has(ImportField.Parent))
        {
            var source = mapping.Source;
            var keys = await _externalKeyRepository.Table.AsNoTracking()
                .Where(x => x.ProjectId == catalog.ProjectId && x.Source == source)
                .Join(_backlogRepository.Table.Where(b => !b.Deleted), k => k.BacklogId, b => b.Id, (k, b) => new { k.ExternalKey, k.BacklogId })
                .ToListAsync();
            foreach (var key in keys)
                lookups.ExistingExternalKeys.TryAdd(key.ExternalKey, key.BacklogId);
        }

        var parentNumbers = mapping.ColumnsFor(ImportField.Parent)
            .SelectMany(c => Enumerable.Range(0, table.Rows.Count).Select(r => table.Cell(r, c.Column)))
            .Select(v => ImportParentResolver.TryTaskNumber(v, out var n) ? n : 0)
            .Where(n => n > 0)
            .Distinct()
            .ToList();
        foreach (var chunk in parentNumbers.Chunk(500))
        {
            var ids = chunk.ToList();
            lookups.ExistingTaskIds.UnionWith(await _backlogRepository.Table.AsNoTracking()
                .Where(x => x.ProjectId == catalog.ProjectId && !x.Deleted && ids.Contains(x.Id))
                .Select(x => x.Id)
                .ToListAsync());
        }

        return lookups;
    }

    public async Task ApplyCreatesAsync(ImportCatalog catalog, ImportMapping mapping)
    {
        foreach (var value in mapping.Values.Where(x => x.Create && x.TargetId == null))
        {
            var name = value.Value.Trim();
            if (name.Length > MaxNameLength)
                name = name[..MaxNameLength];

            var existing = ImportNameMatcher.Find(catalog.OptionsFor(value.Field).Where(x => x.Id > 0), x => x.Name, name);
            if (existing != null)
            {
                value.TargetId = existing.Id;
            }
            else
            {
                switch (value.Field)
                {
                    case ImportField.Module:
                        var module = new Module { Name = name, ProjectId = catalog.ProjectId, Active = true };
                        await _moduleRepository.InsertAsync(module);
                        value.TargetId = module.Id;
                        break;

                    case ImportField.Reporter:
                        var reporter = new Reporter { Name = name, ProjectId = catalog.ProjectId, Active = true };
                        await _reporterRepository.InsertAsync(reporter);
                        value.TargetId = reporter.Id;
                        break;

                    case ImportField.Tags:
                        value.TargetId = (await _tagService.GetOrCreateAsync(name))?.Id;
                        break;
                }

                if (value.TargetId is int id)
                    catalog.Options[value.Field].Add(new ImportOption(id, name));
            }

            value.Create = false;
        }
    }

    #endregion

    #region Utilities

    private static IEnumerable<(string Value, int Count)> DistinctValues(ImportTable table, ImportMapping mapping, ImportField field)
    {
        var counts = new Dictionary<string, (string Value, int Count)>();
        var columns = mapping.ColumnsFor(field);

        void Add(string value)
        {
            var key = ImportNameMatcher.Normalize(value);
            if (key.Length == 0)
                return;
            counts[key] = counts.TryGetValue(key, out var entry) ? (entry.Value, entry.Count + 1) : (value.Trim(), 1);
        }

        for (var row = 0; row < table.Rows.Count; row++)
        {
            if (field == ImportField.Tags)
            {
                foreach (var column in columns)
                foreach (var tag in ImportValueParser.SplitValues(table.Cell(row, column.Column), column.Separator ?? ","))
                    Add(tag);
            }
            else
            {
                var first = columns.Select(c => table.Cell(row, c.Column)).FirstOrDefault(v => !string.IsNullOrWhiteSpace(v));
                if (first != null)
                    Add(first);
            }
        }

        return counts.Values.OrderByDescending(x => x.Count).ThenBy(x => x.Value, StringComparer.OrdinalIgnoreCase);
    }

    private static int? Suggest(ImportCatalog catalog, ImportField field, IReadOnlyList<ImportOption> options, string value, ImportPreset? preset)
    {
        if (field is ImportField.Assignee or ImportField.Tester)
            return ImportUserMatcher.Match(value, catalog.Users);

        var direct = ImportNameMatcher.Find(options, x => x.Name, value);
        if (direct != null)
            return direct.Id;

        var hint = ImportPresetDetector.SuggestValue(preset, field, value);
        return hint == null ? null : ImportNameMatcher.Find(options, x => x.Name, hint)?.Id;
    }

    #endregion
}
