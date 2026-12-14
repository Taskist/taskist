# Design: import wizard (1.3)

Status: **built** (user guide: [docs/import.md](../import.md)). Roadmap item: *1.3 Bring your history with you*.

## Goal

Let a team move its existing backlog into Taskist without retyping it: upload a CSV or Excel file, map its columns and values to Taskist fields, see every problem before anything is written, then import in the background. Importing the same file again must not create duplicates.

Ready-made mappings make exports from Jira, Redmine, Azure DevOps and Trello work with little or no manual mapping.

### Out of scope for 1.3

- Attachments (exports contain links to the old tool, not the files).
- Watchers, time logs, sprints, task links between imported tasks (links can follow in a later release, since Jira and Azure DevOps exports carry them).
- Updating tasks that were already imported (a re-import skips them; see [Duplicates](#duplicates-and-re-import)).
- Importing users. Users are matched, never created.
- Live API connectors to Jira and the others. GitHub and GitLab issues already have [issue sync](../git-integration.md).

## User flow

A full-page wizard (not the offcanvas: the mapping tables are wide). Each step saves to the import batch, so a refresh or a closed tab loses nothing.

| Step | What the user does | What Taskist does |
| --- | --- | --- |
| 1. Upload | Picks the **project**, the file and (optional) a **preset**. | Checks type and size, reads the header row, guesses the preset from the headers, and stores the file in the database. |
| 2. Columns | Maps each source column to a Taskist field, or *Don't import*. Sees three sample values per column. | Pre-fills from the preset or from the last import with the same headers. Title is required. |
| 3. Values | For each lookup field, maps every distinct source value (for example Jira priority *Highest*) to a Taskist value. | Auto-matches by name (case- and accent-insensitive), then by the preset's aliases. Offers *Create new* for masters that allow it (see [Value mapping](#value-mapping)). |
| 4. Preview | Reviews counts (*will create*, *already imported*, *has errors*), the first 50 rows as they will look, and the error list. Downloads the error report as Excel. Chooses what to do with rows that have errors: **skip them** or **cancel**. | Runs every validation rule over every row. Nothing is written yet. |
| 5. Import | Confirms. Can leave the page. | Runs a background job in chunks, shows progress, then a summary with links to the new tasks and the error report. |

The batch list (*Import history*) shows past imports with their status, counts, who ran them and an **Undo** button (see [Undo](#undo)).

## Fields

Any column can be mapped to one of these. A column may also be mapped to nothing.

| Taskist field | Notes |
| --- | --- |
| Title | **Required.** Trimmed; cut to 500 characters with a warning. |
| Description | Converted using the column's format: *Plain text*, *Markdown* (Markdig, as issue sync does), *HTML*, or *Jira wiki* (basic conversion: headings, bold/italic, lists, code, links). Always passed through `IHtmlSanitizerService`. |
| Task type, Priority (Severity), Status | Lookups; must map to an **existing** value. When unmapped, the defaults chosen in step 3 apply (first active type and severity, first *New*-group status of the project, as issue sync does). |
| Module, Sub-module, Reporter, Release | Lookups; can create missing values (see below). The sub-module must belong to the row's module. |
| Developer, Tester | Users; see [User matching](#user-matching). |
| Tags | Multi-value. Split on a separator (`,` `;` or space, chosen per column). Several source columns can feed one field (Jira repeats *Labels*). |
| Due date, Planned start date | Parsed with the date format chosen per column (preset default; *auto* tries ISO, then the browser's locale). |
| Created on | The source's creation date; becomes `Backlog.CreatedOn`. Defaults to the import time. |
| Root cause, Resolution | Rich text, same conversion as Description. |
| Parent | Another row's external key in the same file, or an existing Taskist task number. Resolved after all rows of the batch exist. |
| External key | The source's id (`PROJ-123`, `#4521`). Drives [duplicate detection](#duplicates-and-re-import). Strongly recommended; step 2 warns when it is missing. |
| External URL | Link back to the old tool, shown in the task's history. |
| Comments | Optional. One or more columns; each non-empty cell becomes one comment by the importer, starting with the original author and date when the preset can parse them (Jira: `date;author;text`). |
| Custom fields | Every custom field of the chosen project appears as a target. Values are checked against the field type and options. |

## Value mapping

- **Task type, Priority, Status:** must map to an existing active value, because they carry meaning (task-type group, severity group, status group and closing rules). The user picks one; there is no *Create new*.
- **Module, Sub-module, Reporter, Tag, Release:** *Create new* is offered when the importer has the matching manage permission (`ManageModule`, `ManageSubModule`, `ManageReporter`, `ManageTags`, `ManageRelease`). New modules, reporters and releases are created **for the chosen project**, not shared.
- Every lookup also offers *Leave empty* (or the default, for required fields).
- Status is mapped per project scope: statuses shared or belonging to the chosen project.

## User matching

Developer and tester cells are matched in this order: e-mail (also the `Name <email>` form used by Azure DevOps), then exact full name, then Git username. Step 3 lists each distinct value with its match, and the user can change it or leave it empty.

- Users are **never created**.
- A matched user who is not a member of the project is flagged ("will not be able to see this task"). The user can map them anyway or leave the field empty; project membership is not changed by the import.

## Validation

All rules are pure functions in `Taskist.Core.Common.Import` with unit tests. A row has an **error** (cannot be imported) or a **warning** (imported with a change).

| Errors | Warnings |
| --- | --- |
| Title empty | Title cut to 500 characters |
| Required lookup has no mapping and no default | Date could not be parsed (field left empty) |
| Sub-module does not belong to the module | Tag or value with leading/trailing spaces trimmed |
| Custom field value invalid for its type or options | Parent key not found (no parent set) |
| Parent would create a loop | User not a project member |
| Same external key twice in the file (second and later rows) | |

**Closing rules are not enforced.** Imported tasks in a Resolved or Archived status are history; requiring a root cause or closing merge request would block most real exports. The task's history notes that it was imported in that status.

**Mandatory custom fields** are not enforced either, for the same reason; the preview shows how many rows leave them empty.

## Duplicates and re-import

A new table records which source item created which task:

`BacklogExternalKey` — `Id`, `BacklogId`, `ProjectId`, `Source` (for example `jira`, `redmine`, `csv`), `ExternalKey`, `Url`, `ImportBatchId`, `CreatedOn`. Unique on (`ProjectId`, `Source`, `ExternalKey`).

- A row whose key already exists in the project for that source is **skipped** and counted as *already imported*. Re-running an import after fixing errors therefore creates only the missing tasks.
- Without an external-key column, duplicates can't be detected. Step 2 warns, and the user must tick "I understand that importing this file again will create duplicates" to continue.
- *Update existing tasks* is deliberately left out of 1.3: it needs conflict rules for tasks edited in Taskist since the import.

## Data model

One additive migration, `AddImportBatch`:

- **`ImportBatch`** — `Id`, `ProjectId`, `FileName`, `FileDocumentId` (the upload, stored as a `Document` blob like every other upload), `Preset`, `Source`, `MappingJson` (columns, values, formats, options), `HeaderSignature` (hash of the header row, used to offer the last mapping again), `Status` (`ImportBatchStatus`: Draft / Validated / Queued / Running / Completed / Failed / Cancelled / Undone), `TotalRows`, `CreatedCount`, `SkippedCount`, `ErrorCount`, `ProcessedRows`, `ErrorReportDocumentId`, `CreatedById`, `CreatedOn`, `StartedOn`, `CompletedOn`, `UndoneOn`, `LastError`.
- **`BacklogExternalKey`** — as above.
- **`TaskSource.Import`** — a new enum value appended after `GitIssue`, set as `Backlog.SourceId` on imported tasks.

No existing column changes. No raw SQL; every query is LINQ, so the PostgreSQL port (2.0) is unaffected.

## Running the import

- `IImportService.RunAsync(batchId)` runs as a Hangfire job, or inline in Development through `BackgroundJobMode`, like `GitJobScheduler`.
- Rows are processed in chunks of 200. Each chunk is saved in one transaction, then `ProcessedRows` is updated so the progress bar (polled every 2 s) moves. If the job fails, the batch keeps its counts; already-created tasks stay and are skipped on the next run thanks to `BacklogExternalKey`.
- Tasks are inserted through a new `IBacklogService.InsertImportedAsync` rather than `InsertAsync`, which would write "New Bug created." and a status log stamped *now*. The import version:
  - keeps the source's `CreatedOn`;
  - writes one system comment: "Imported from Jira (PROJ-123) by Ana on 13 Dec 2026", with a link to the External URL when there is one;
  - writes the first status-log entry at `CreatedOn`, so the age and stage-duration reports don't treat every task as brand new.
- **Nothing is sent.** No assignment e-mails, watcher notices, mention notices, chat messages or issue-sync pushes. A 2,000-task import must not page anyone.
- `CreatedById` is the person who ran the import. The original author appears in the import comment.
- Audit rows: the audit hook only records changes made with a signed-in user, so the background job writes no audit entries for 2,000 tasks; the batch itself is the record.
- An opt-in **"Tag imported tasks"** box (default tag `imported-2026-12-13`) makes the new tasks easy to find and bulk-edit on the backlog.

## Undo

Each completed batch has **Undo import**, available to its owner and to administrators for 30 days. It soft-deletes (`Deleted = true`) every task the batch created and removes their `BacklogExternalKey` rows, so the file can be imported again. Masters created during the import are kept. Tasks changed since the import (a comment, a status change) are listed first, and the user confirms.

This is meant for "the mapping was wrong, start again". It is not a general delete.

## Presets

A preset is a JSON file in `Taskist.Web/ImportPresets/` (embedded resource), so contributors can add one with no C# change:

```json
{
  "name": "jira",
  "displayName": "Jira (CSV export)",
  "source": "jira",
  "detect": ["Issue key", "Summary", "Issue Type"],
  "externalKey": "Issue key",
  "dateFormat": "dd/MMM/yy h:mm tt",
  "columns": {
    "Summary": "Title",
    "Description": { "field": "Description", "format": "JiraWiki" },
    "Issue Type": "TaskType",
    "Priority": "Severity",
    "Status": "Status",
    "Assignee": "Assignee",
    "Labels": { "field": "Tags", "separator": " " },
    "Component/s": "Module",
    "Fix Version/s": "Release",
    "Created": "CreatedOn",
    "Due date": "DueDate",
    "Comment": { "field": "Comments", "pattern": "jira" }
  },
  "values": {
    "TaskType": { "Story": "Change Request", "Task": "To Do" },
    "Severity": { "Highest": "Critical", "High": "Major", "Medium": "Major", "Low": "Minor" }
  }
}
```

Value hints are suggestions only: step 3 shows them and applies them only when the target value exists.

| Preset | Source file | Notes |
| --- | --- | --- |
| **Jira** | *Export → CSV (all fields)* | Repeated columns (*Labels*, *Component/s*, *Comment*) are combined. Description in Jira wiki markup. |
| **Redmine** | Issues list → CSV, with description and *all columns* | Headers follow the exporting user's language: the preset carries English aliases, and other languages map by hand once (the mapping is then remembered). |
| **Azure DevOps** | Query results → *Export to CSV* | `Assigned To` is `Name <email>`. *Area Path* → Module, *Iteration Path* → Release (optional), *Tags* split on `;`. Description is HTML when the column is included. |
| **Trello** | Board menu → *Print, export and share* → *Export as JSON* | A JSON reader (Trello's CSV export needs a paid plan): cards → tasks, lists → status, labels → tags, members → users, checklists appended to the description, archived cards skipped unless chosen. |
| **Generic CSV / Excel** | Any file | No column hints; everything mapped by hand. |

## File handling and security

- Accepted: `.json` (Trello board export only), `.csv` (UTF-8 with or without BOM, UTF-16 BOM; delimiter auto-detected among `,` `;` tab) and `.xlsx` (first sheet by default, sheet picker when there are several; read with ClosedXML, already a dependency). The type is checked by content too: `.xlsx` must be a ZIP.
- **No new dependency.** A small RFC 4180 CSV reader (quoted fields, doubled quotes, line breaks inside quotes, BOM) lives in `Taskist.Core.Common.Import` with tests.
- Limits come from config, overridable by environment variable: `Import:MaxFileMegabytes` (default 10, `Import__MaxFileMegabytes`), `Import:MaxRows` (default 20,000), `Import:MaxColumns` (default 300). The upload action gets a matching `RequestSizeLimit`.
- The uploaded file is a `Document` blob tied to the batch; it is deleted when the batch completes or is cancelled, and by a daily cleanup of drafts older than 7 days.
- All HTML is sanitized. Values are never evaluated.
- The **error report** escapes cells starting with `=`, `+`, `-` or `@` so it can't run formulas when opened in Excel (CSV injection).
- Every action needs antiforgery and checks that the batch belongs to the current user (administrators see all batches).
- The import respects project scoping: the project must be one the user can access, and lookups resolve only to shared values or values of that project.

## Permissions and menu

- New permission **`ImportTasks`** (*Import tasks*), seeded and mapped to **System Administrator** only. Administrators can grant it to Project Manager or other roles.
- In addition, the importer must be a member of the target project with reporting rights for each task type being imported (`CanReportBug` / `CanReportCR` / `CanReportToDo`, as when creating a task). Rows whose type the user can't report are errors.
- Menu: Work Items → Import (code 307, order 6).

Nothing switches itself on after an upgrade: without the permission, no one sees the menu.

## Code layout

| Layer | Pieces |
| --- | --- |
| `Taskist.Core` | Entities `ImportBatch`, `BacklogExternalKey`; enums `ImportBatchStatus`, `ImportField`, `ImportTextFormat`, `TaskSource.Import`; pure logic in `Common/Import/`: `CsvReader`, `DelimiterDetector`, `ImportValueParser` (dates, numbers, multi-values), `ImportUserMatcher`, `ImportRowValidator`, `ImportPreset` + `ImportPresetDetector`, `JiraWikiConverter`, `ErrorReportEscaper`. |
| `Taskist.Data` | EF configurations, migration `AddImportBatch`, regenerated `01_schema.sql`. |
| `Taskist.Service` | `Import/IImportService` (create batch, save mapping, validate, queue, run, undo, cleanup), `Import/IImportFileReader` (CSV/XLSX → rows), `IBacklogService.InsertImportedAsync`. |
| `Taskist.Web` | `ImportController` (Upload / Columns / Values / Preview / Run / Status / History / Undo / ErrorReport), view models in `Models/Import`, views under `Views/Import`, `js/pages/import/*.js`, presets in `ImportPresets/*.json`. |
| Seeds | `02_defaults.sql`: permission, role mapping, menu row. `03_locale.sql`: labels (sorted). |
| Docs | `docs/import.md` (how to export from each tool, then import), README and CHANGELOG with upgrade notes. |
| Tests | Everything in `Common/Import`, plus every preset parsed against a small sample export. |

## Build phases

1. **Foundations:** entities, migration, CSV/XLSX readers, value parsing, validation, presets model; tests.
2. **Wizard, read-only:** steps 1–4 (upload, columns, values, preview, error report). Nothing is written to the backlog yet.
3. **Import job:** `InsertImportedAsync`, the Hangfire job, progress, summary, history, undo, cleanup.
4. **Presets:** Jira, Redmine, Azure DevOps and the Trello JSON reader, each tested against a sample export.
5. **Docs and release:** `docs/import.md`, seeds, locale keys, README, CHANGELOG.

Keyboard shortcuts (#13) stay a separate, smaller piece of 1.3.

## Decisions (agreed 13 Dec 2026)

1. **Menu:** Work Items → **Import** (code 307, order 6, after Release), permission `ImportTasks`.
2. **Who can import:** the `ImportTasks` permission (System Administrator by default) **plus** project membership with reporting rights for each imported task type.
3. **Undo:** yes, for 30 days, as a soft delete.
4. **Trello:** a reader for Trello's JSON board export (cards → tasks, lists → status, labels → tags, members → users, checklists into the description).
5. **Re-import:** rows already imported are skipped; updating them is a later feature.
6. **Closing rules and mandatory custom fields** are not enforced for imported tasks.
7. **Comments** are imported in 1.3, as comments by the importer that start with the original author and date.

## Changes made while building

- Only **Module**, **Reporter** and **Tags** can be created during an import. Release and Sub-module map to existing values only: a release needs dates and scope, and a sub-module needs its module.
- Presets are JSON files embedded in `Taskist.Service` (`Import/Presets/*.json`), not in the web project. A `generic` preset is never detected. It only supplies column suggestions from common header names when no tool is recognised.
- An invalid custom-field value is a **warning** (the value is dropped), not an error, like an unreadable date.
- Rows without a key column get a synthetic key (source `taskist-import`, key `{batchId}:{row}`), so undo and the error report work. Such a file can't be recognised on a second import.
- An import that fails part-way keeps the tasks it created and can be undone like a completed one. The failure is recorded in a fresh DI scope, because the failed entity stays tracked in the runner's context. `LastError` holds a locale key, never the raw exception text.
- The column and value steps post one JSON field each (built by `import-wizard.js`), because a 300-column file or 1,000 values per field would exceed ASP.NET's default form-value count of 1,024.
- Developer/tester values match **project members only**. A non-member or unmatched person is left empty with a warning (`UserNotMember` / `UserNotMatched`). The importer no longer sees every user's e-mail.
- Key rows of tasks deleted after an import are removed before the next import inserts the same key, so re-importing a deleted issue works instead of hitting the unique index.
- Each chunk of 200 rows is written in its own DI scope, so the DbContext doesn't keep every created entity tracked. Measured: about 60 ms a row, flat across 5,000 rows.
- The nightly clean-up marks Queued/Running batches older than 6 hours as Failed (`Import.Error.Interrupted`). Hangfire re-runs an interrupted job after a restart, but the runner only starts Queued batches, so the batch would otherwise stay Running.
- The Columns step warns when no column is mapped to *Original key*.
- `Document.ContentType` was widened from 50 to 255 characters (migration `WidenDocumentContentType`). The xlsx MIME type didn't fit, and neither did `.docx` task attachments.
