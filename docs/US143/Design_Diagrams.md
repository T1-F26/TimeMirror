# US143 — Design diagrams
Proposed incremental design; existing class names/signatures to be verified.

## Design class delta
```mermaid
classDiagram
class AgendaViewModel {
  +ExportAgendaCommand
  +IsExporting bool
  +ExportAgendaAsync() Task
}
class IAgendaExportService {
  <<interface>>
  +ExportAsync(tasks, filePath, cancellationToken) Task
}
class CsvAgendaExportService {
  +ExportAsync(tasks, filePath, cancellationToken) Task
  -EscapeText(value) string
}
class IAgendaService
class TaskItem
class AgendaView
AgendaView --> AgendaViewModel : binding
AgendaViewModel --> IAgendaService : retrieve owned tasks
AgendaViewModel --> IAgendaExportService
IAgendaExportService <|.. CsvAgendaExportService
CsvAgendaExportService ..> TaskItem : serialize
```

## Sequence diagram
```mermaid
sequenceDiagram
actor User
participant View as AgendaView
participant VM as AgendaViewModel
participant Agenda as Existing agenda service
participant Dialog as SaveFileDialog
participant CSV as CsvAgendaExportService
participant FS as File system
User->>View: Export Agenda
View->>VM: Execute command
VM->>Agenda: Retrieve current user's full agenda
Agenda-->>VM: Task snapshot
alt Empty agenda
 VM-->>User: No agenda entries to export
else Entries exist
 VM->>Dialog: Choose CSV destination
 alt Cancel
  Dialog-->>VM: Cancelled
 else Confirm
  Dialog-->>VM: File path
  VM->>CSV: ExportAsync(tasks, path)
  CSV->>FS: Write temp CSV and commit file
  alt Success
   FS-->>CSV: Saved
   CSV-->>VM: Complete
   VM-->>User: Export successful
  else Failure
   FS-->>CSV: I/O error
   CSV-->>VM: Exception
   VM-->>User: Export unsuccessful
  end
 end
end
```

## Activity diagram
```mermaid
flowchart TD
 A([Start]) --> B[Retrieve owned agenda]
 B --> C{Entries exist?}
 C -- No --> D[Show empty message] --> Z([End])
 C -- Yes --> E[Choose CSV destination]
 E --> F{Confirmed?}
 F -- No --> Z
 F -- Yes --> G[Serialize and write CSV]
 G --> H{Write succeeded?}
 H -- Yes --> I[Show success] --> Z
 H -- No --> J[Clean temp file and show error] --> Z
 B -. Retrieval failure .-> J
```

## ERD — unchanged
```mermaid
erDiagram
 USER ||--|| AGENDA : owns
 AGENDA ||--o{ TASK : contains
```
Existing TaskSession, ActivityRecord and permission relationships remain unchanged. No export entity.

## UI wireframe
```text
+------------------------------------------------------+
| Agenda          [Previous] [Today] [Next]             |
|                                  [Export Agenda CSV] |
| Existing calendar and task cards                     |
+------------------------------------------------------+
  Export Agenda CSV -> Windows Save File dialog
  Status: Export successful / No entries / Export failed
```
