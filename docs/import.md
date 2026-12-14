# Importing tasks

**Work Items → Import** brings existing tasks into a Taskist project from Jira, Redmine, Azure DevOps, Trello or any CSV / Excel file. Nothing is created until you confirm the preview, rows imported before are skipped when a file has a key column, and an import can be undone for 30 days.

## Who can import

- The **Import Tasks** permission. It is given to *System Administrator* by default; grant it to other roles under Users & Access → Roles & Permissions.
- Membership of the target project, with the right to report each task type you import (the *Can report Bug / CR / To-do* flags on the project member). Rows of a type you can't report are refused in the preview.
- New modules and reporters can be created during an import only by people with *Manage Module* / *Manage Reporter*. New tags need *Manage Tags*. Everyone else maps file values to existing ones.

Each person sees their own imports; administrators see everyone's.

## Exporting from your current tool

| Tool | What to export | Recognised by |
| ---- | -------------- | ------------- |
| **Jira** (Cloud or Data Center) | Filters → *Export* → **CSV (all fields)**. Export once per project if you have more than 1,000 issues | `Issue key`, `Summary`, `Issue Type` columns |
| **Redmine** | Issues → *CSV* (bottom of the list) → *All columns*, tick *Description* | `#`, `Tracker`, `Subject` |
| **Azure DevOps** | Boards → Queries → run a query → *Export to CSV*. Add *Description*, *Tags*, *Created Date* as columns first | `ID`, `Work Item Type`, `Title` |
| **Trello** | Board menu → *Print, export and share* → **Export as JSON** | the JSON itself |
| **Anything else** | A CSV, TSV or Excel (.xlsx) file with a header row. Download a starter file with **CSV template** on the Import page | common header names (Title, Priority, Assignee, Labels…) |

CSV files may be UTF-8 (with or without BOM), UTF-16 or Windows-1252, separated by commas, semicolons or tabs. For Excel files the first sheet is read; another sheet can be picked on the Columns step.

## The wizard

1. **Upload.** Choose the project and the file. The default limit is 10 MB and 20,000 rows.
2. **Columns.** Each column of the file gets a Taskist field, or *Ignore*. Known exports are pre-mapped, and a file with the same columns as a previous import in the project reuses that import's choices. Only *Title* is required.
   - *Description*, *Root cause* and *Resolution* have a text format: plain text, Markdown, HTML (sanitised) or Jira wiki markup.
   - *Tags* can come from several columns and split on a separator (`,` by default; a space splits on any whitespace).
   - *Comments* can be plain text, or `date;author;text` as in Jira exports. Several columns can be mapped to comments.
   - Dates in ISO form (`2026-11-02`, `2026-11-02T10:30:00Z`) are always understood. Set a **Date format** such as `dd/MM/yyyy` for others.
   - Custom fields of the project can be filled too.
3. **Values.** Every distinct value of the type, priority, status, module, sub-module, reporter, release, developer, tester and tag columns is matched to a Taskist value. The wizard suggests matches by name (and, for known tools, by meaning: Jira *Story* → Change Request, *Highest* → Critical, *Done* → Resolved). People are matched by e-mail, then full name, then Git username, among the project's members only: a developer or tester who isn't a member is left empty, with a warning in the preview. You can also:
   - pick **Create new** (module, reporter, tags),
   - leave a value empty,
   - set the **defaults** used when a row has no type, priority or status,
   - tag every imported task (default tag `import-{number}`), so the import is easy to find in the backlog filter.
4. **Preview.** Counts of tasks to create, rows already imported, rows with errors and rows with warnings, plus a sample of rows with the reason for each issue. Rows with errors are skipped, and warnings don't stop a row: an unreadable date or an invalid custom value is left empty, a parent that can't be found is dropped.
5. **Import.** The import runs in the background. You can leave the page. When it's done you can open the backlog and, if some rows were skipped, **download the issues** as an Excel file with the row, the reason and the original cells. Fix the file and import it again: rows imported before are skipped.

## What an imported task gets

- Title, description, type, priority, status, module, sub-module, reporter, release, developer, tester, tags, start and due date, root cause, resolution and custom field values, as mapped.
- **Created on** from the file when mapped, otherwise the import time. *Created by* is the person who ran the import.
- **Comments** as comments by the importer, starting with the original author's name and dated as in the file.
- A history entry *Imported from Jira (PRJ-123) by import #4*, with a link to the original issue when the file has one.
- **Parent links** when a parent column refers to another row of the same file, a task imported earlier, or a Taskist task number (`#123`).
- The original key (*Original key* column: `Issue key`, `#`, `ID`, the Trello card id…) is remembered per project and source. A later import of the same issue is skipped, even from a different file. Rows of a file without a key column can't be recognised again, so importing such a file twice creates the tasks twice. The Columns step warns about this. Undo the first import instead. If an imported task was deleted, its issue counts as new again on the next import.

Closing rules (*required root cause, resolution, merge request*) and mandatory custom fields are **not** enforced for imported tasks, so closed issues can be imported closed. Imports send no e-mail or chat notifications and don't add watchers.

## Undo

An import can be undone from its page for 30 days. Undo removes the tasks it created (a soft delete, like deleting a task) and frees their keys, so the file can be imported again. If some of the tasks were changed after the import, the confirmation says how many; those changes are removed with them. Modules, reporters and tags created during the import are kept.

An import that stopped part-way (*Failed*) keeps the tasks it created; it can be undone the same way, or the file imported again to finish it. An import cut off by a restart is marked *Failed* by the nightly clean-up once it has been running for 6 hours.

## Settings

All optional, in `appsettings.json` or as environment variables (`Import__MaxFileMegabytes=20`):

| Setting | Default | Description |
| ------- | ------- | ----------- |
| `Import:MaxFileMegabytes` | `10` | Largest file accepted (1–50) |
| `Import:MaxRows` | `20000` | Most data rows per file |
| `Import:MaxColumns` | `300` | Most columns per file |
| `Import:UndoDays` | `30` | How long an import can be undone; `0` turns undo off |
| `Import:DraftRetentionDays` | `7` | Unfinished imports are discarded, and their uploaded file deleted, after this many days (nightly job `import-cleanup`) |

Above 28 MB, raise the upload limit of whatever sits in front of Taskist as well: IIS `maxAllowedContentLength`, nginx `client_max_body_size` (nginx's default is only 1 MB) or your load balancer's equivalent.

## Privacy and safety

- The uploaded file is stored in the database only while the import is being set up. It is deleted once the import finishes or is discarded, and unfinished imports are cleaned up after `DraftRetentionDays`.
- HTML descriptions are sanitised, and Markdown and Jira markup are converted without raw HTML.
- Values in the issues report that start with `=`, `+`, `-` or `@` are written as text, so the report can't run spreadsheet formulas.
- Imports run under the importer's own project rights, checked again when the import starts.
- The Values step lists only members of the target project, so importers don't see other users' e-mail addresses.

Import speed is roughly 1,000 rows a minute; a 20,000-row file takes about 20 minutes in the background.
