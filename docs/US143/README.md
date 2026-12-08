# US143 — Export Agenda (3 SP)
Design baseline for #144; Iteration 2, Release 1.0. Implementation and tests pending.

## Requirements
Independent Professional: export my agenda so I can access or share my schedule outside TimeMirror. TAC V7 story 1-12 requires (1) a supported file containing selected scheduled entries and correct scheduling details and (2) graceful empty-agenda handling with a clear result. Other role variants require opening the file and reporting export failures. CSV is selected by issue #146. For this release the selection is the entire current user's agenda, explicitly labelled in UI; no date-range selection or import. Confirm this scope with Agile Customer before implementation.

## Contract and workflow
Use existing agenda service/repository to retrieve all persisted tasks for the authenticated/current user, not just visible calendar cells. Do not accept arbitrary user IDs from UI. Include completed and incomplete tasks. Sort by DueDate then TaskID. No database writes or migration. If no tasks, show 'No agenda entries to export' and do not create a file. SaveFileDialog offers CSV, default Agenda-yyyy-MM-dd.csv, overwrite confirmation. Cancel is a normal outcome. Disable command while busy; show success only after write completes; catch expected I/O/access errors and display a friendly failure. Do not expose private paths or stack traces in UI. No automatic sharing.

Proposed interface in existing service-contract namespace (adapt namespace to actual solution):
```csharp
public interface IAgendaExportService
{
    Task ExportAsync(IReadOnlyList<TaskItem> tasks, string filePath,
        CancellationToken cancellationToken = default);
}
```
The VM retrieves owned tasks and passes a snapshot; exporter has no UI, database or session dependency. Use existing async command convention and constructor DI. Register implementation in App.xaml.cs. #145 owns interface; #146 owns implementation; #147 owns DI, dialog, command and button. Coordinate registration after #146 merges. Use existing dialog abstraction if available; otherwise keep WPF dialog outside CSV service.

## CSV schema
Header: `Title,Description,DueDate,Priority,IsCompleted,PlannedMinutes,ActualMinutes`. UTF-8 with BOM, comma delimiter, CRLF records, invariant culture. DueDate format `yyyy-MM-ddTHH:mm:ss` preserving stored wall-clock value; do not invent start/end times or convert unspecified timestamps. If actual model has separate scheduling fields, confirm mapping with lead before coding. Priority enum name; boolean true/false; nullable durations empty. Quote text fields, double embedded quotes, preserve embedded newlines. Protect spreadsheet formula-like user text (leading =,+,-,@, tab, CR/LF, including after leading whitespace) by prefixing apostrophe before CSV escaping; document this intentional transformation. No IDs, activity records or credentials in file. Write to temporary file in destination directory then move/replace after successful completion; clean up temporary file on failure; preserve existing target if writing fails. Do not silently overwrite without dialog confirmation.

## Files
- Design_Diagrams.md: class delta, sequence, workflow, UI and unchanged ERD.
- Acceptance_Tests.md: TAC traceability and automated verification plan.
- Developer_Handoff.md: issue-level deliverables and integration instructions.
- Example.csv: illustrative output, not production data.

## Constraints
Current codebase was not inspected live. Names and signatures are proposed; confirm actual AgendaViewModel, agenda retrieval method and task fields before coding. No tests have been executed. No new package required. Existing priority and manual duration fields assumed merged; if not, coordinate with lead rather than duplicating changes.
