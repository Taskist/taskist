using System.Globalization;
using Taskist.Core.Enums;

namespace Taskist.Core.Common.Import;

public static class ImportRowBuilder
{
    #region Fields

    public const int MaxTitleLength = 500;

    public const int MaxExternalKeyLength = 200;

    public const string CustomDateFormat = "dd-MMM-yyyy";

    #endregion

    #region Methods

    public static IReadOnlyList<ImportRow> Build(ImportTable table, ImportMapping mapping, ImportLookups lookups)
    {
        ArgumentNullException.ThrowIfNull(table);
        ArgumentNullException.ThrowIfNull(mapping);
        ArgumentNullException.ThrowIfNull(lookups);

        var rows = new List<ImportRow>(table.Rows.Count);
        for (var i = 0; i < table.Rows.Count; i++)
            rows.Add(BuildRow(table, i, mapping, lookups));

        MarkDuplicateKeys(rows);
        ImportParentResolver.Resolve(rows, lookups);

        return rows;
    }

    #endregion

    #region Utilities

    private static ImportRow BuildRow(ImportTable table, int index, ImportMapping mapping, ImportLookups lookups)
    {
        var row = new ImportRow { RowNumber = index + 1 };

        (string? Value, ImportColumnMapping? Column) First(ImportField field)
        {
            foreach (var column in mapping.ColumnsFor(field))
            {
                var value = table.Cell(index, column.Column).Trim();
                if (value.Length > 0)
                    return (value, column);
            }

            return (null, null);
        }

        string? Header(ImportColumnMapping? column) =>
            column != null && column.Column < table.Headers.Count ? table.Headers[column.Column] : null;

        string? DateFormat(ImportColumnMapping? column) => column?.DateFormat ?? mapping.DateFormat;

        var (title, titleColumn) = First(ImportField.Title);
        if (title == null)
        {
            row.Error(ImportIssueCode.TitleRequired, Header(titleColumn) ?? Header(mapping.ColumnsFor(ImportField.Title).FirstOrDefault()));
        }
        else
        {
            if (title.Length > MaxTitleLength)
            {
                title = title[..MaxTitleLength];
                row.Warn(ImportIssueCode.TitleTruncated, Header(titleColumn));
            }

            row.Title = title;
        }

        row.Description = RichText(First(ImportField.Description));
        row.RootCause = RichText(First(ImportField.RootCause));
        row.Resolution = RichText(First(ImportField.Resolution));

        int Required(ImportField field, int? fallback, string code)
        {
            var (value, column) = First(field);
            var id = value != null ? lookups.Resolve(field, value) : null;
            id ??= fallback;
            if (id == null)
                row.Error(code, Header(column), value);

            return id ?? 0;
        }

        row.TaskTypeId = Required(ImportField.TaskType, lookups.DefaultTaskTypeId, ImportIssueCode.TaskTypeMissing);
        row.SeverityId = Required(ImportField.Severity, lookups.DefaultSeverityId, ImportIssueCode.SeverityMissing);
        row.StatusId = Required(ImportField.Status, lookups.DefaultStatusId, ImportIssueCode.StatusMissing);

        if (row.TaskTypeId > 0 && !lookups.ReportableTaskTypeIds.Contains(row.TaskTypeId))
        {
            var (value, column) = First(ImportField.TaskType);
            row.Error(ImportIssueCode.TaskTypeNotAllowed, Header(column), value);
        }

        int? Optional(ImportField field) => First(field) is var (value, _) && value != null ? lookups.Resolve(field, value) : null;

        row.ModuleId = Optional(ImportField.Module);
        row.SubModuleId = Optional(ImportField.SubModule);
        row.ReporterId = Optional(ImportField.Reporter);
        row.ReleaseId = Optional(ImportField.Release);

        if (row.SubModuleId is int subModuleId && lookups.SubModuleModules.TryGetValue(subModuleId, out var moduleOfSubModule))
        {
            if (row.ModuleId == null)
            {
                row.ModuleId = moduleOfSubModule;
            }
            else if (row.ModuleId != moduleOfSubModule)
            {
                var (value, column) = First(ImportField.SubModule);
                row.Error(ImportIssueCode.SubModuleNotInModule, Header(column), value);
            }
        }

        row.AssigneeId = User(ImportField.Assignee);
        row.TesterId = User(ImportField.Tester);

        int? User(ImportField field)
        {
            var (value, column) = First(field);
            var id = value != null ? lookups.Resolve(field, value) : null;
            if (id is int userId && !lookups.ProjectMemberIds.Contains(userId))
            {
                row.Warn(ImportIssueCode.UserNotMember, Header(column), value);
                id = null;
            }
            else if (value != null && id == null)
            {
                row.Warn(ImportIssueCode.UserNotMatched, Header(column), value);
            }

            return id;
        }

        foreach (var column in mapping.ColumnsFor(ImportField.Tags))
        {
            foreach (var tag in ImportValueParser.SplitValues(table.Cell(index, column.Column), column.Separator ?? ","))
            {
                if (lookups.Resolve(ImportField.Tags, tag) is int tagId && !row.TagIds.Contains(tagId))
                    row.TagIds.Add(tagId);
            }
        }

        DateTime? Date(ImportField field)
        {
            var (value, column) = First(field);
            if (value == null)
                return null;

            if (ImportValueParser.TryParseDate(value, DateFormat(column), out var date))
                return date;

            row.Warn(ImportIssueCode.InvalidDate, Header(column), value);
            return null;
        }

        row.DueDate = Date(ImportField.DueDate) is DateTime due ? DateOnly.FromDateTime(due) : null;
        row.PlannedStartDate = Date(ImportField.PlannedStartDate) is DateTime start ? DateOnly.FromDateTime(start) : null;
        row.CreatedOn = Date(ImportField.CreatedOn);

        row.ParentKey = First(ImportField.Parent).Value;
        row.ExternalUrl = First(ImportField.ExternalUrl).Value;

        var externalKey = First(ImportField.ExternalKey).Value;
        if (externalKey != null)
        {
            row.ExternalKey = externalKey.Length > MaxExternalKeyLength ? externalKey[..MaxExternalKeyLength] : externalKey;
            if (lookups.ExistingExternalKeys.TryGetValue(row.ExternalKey, out var existingId))
                row.ExistingTaskId = existingId;
        }

        foreach (var column in mapping.ColumnsFor(ImportField.Comments))
        {
            var cell = table.Cell(index, column.Column);
            if (string.IsNullOrWhiteSpace(cell))
                continue;

            var comment = string.Equals(column.Pattern, "dated", StringComparison.OrdinalIgnoreCase)
                ? DatedCommentParser.Parse(cell, DateFormat(column))
                : new ImportComment(cell.Trim(), null, null);
            if (comment != null)
                row.Comments.Add(comment);
        }

        foreach (var group in mapping.ColumnsFor(ImportField.CustomField).Where(x => x.CustomFieldId != null).GroupBy(x => x.CustomFieldId!.Value))
        {
            if (!lookups.CustomFields.TryGetValue(group.Key, out var spec))
                continue;

            var column = group.FirstOrDefault(c => table.Cell(index, c.Column).Trim().Length > 0);
            if (column == null)
                continue;

            var raw = table.Cell(index, column.Column).Trim();
            var value = CustomValue(spec, raw, DateFormat(column));
            if (value == null)
                row.Warn(ImportIssueCode.InvalidCustomValue, Header(column), raw);
            else if (value.Length > 0)
                row.CustomValues[spec.Id] = value;
        }

        return row;
    }

    private static ImportRichText? RichText((string? Value, ImportColumnMapping? Column) source)
    {
        return source.Value == null ? null : new ImportRichText(source.Value, source.Column?.Format ?? ImportTextFormat.PlainText);
    }

    private static string? CustomValue(ImportCustomFieldSpec spec, string raw, string? dateFormat)
    {
        switch (spec.Type)
        {
            case FieldType.Dropdown:
            case FieldType.Radio:
                return ImportNameMatcher.Find(spec.Options, x => x, raw);

            case FieldType.Checkbox:
                return ImportValueParser.ParseBool(raw) switch
                {
                    true => "true",
                    false => "",
                    _ => null
                };

            case FieldType.DatePicker:
                return ImportValueParser.TryParseDate(raw, dateFormat, out var date)
                    ? date.ToString(CustomDateFormat, CultureInfo.InvariantCulture)
                    : null;

            case FieldType.RangeSlider:
                return ImportValueParser.TryParseNumber(raw, out var number)
                    ? number.ToString(CultureInfo.InvariantCulture)
                    : null;

            default:
                return raw;
        }
    }

    private static void MarkDuplicateKeys(List<ImportRow> rows)
    {
        var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var row in rows.Where(x => x.ExternalKey != null))
        {
            if (!seen.Add(row.ExternalKey!))
                row.Error(ImportIssueCode.DuplicateKeyInFile, null, row.ExternalKey);
        }
    }

    #endregion
}
