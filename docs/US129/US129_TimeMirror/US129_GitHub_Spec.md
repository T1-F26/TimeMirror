# US129 Assign High and Low Task Priorities

As a TimeMirror user, I want to assign High or Low priority when I create or edit a task so I can identify which tasks need more attention.

**Estimate** 2 story points

## Acceptance criteria

- **AC1** Create defaults to Low and offers exactly High and Low. Either choice saves and reloads.
- **AC2** Edit loads the saved value. A user can change it in either direction and see the result after relaunch. Cancel discards unsaved changes.
- **AC3** The service rejects missing or unsupported priorities at its input boundary when a value is required, with no write. Omitted selection from the normal new-task form resolves to Low.
- **AC4** The task list and agenda display priority in text. Changing priority preserves agenda chronology, due dates and scheduled times.
- **AC5** Upgrade preserves existing task data and backfills every existing task to Low. The column is an integer and rejects NULL.
- **AC6** An empty SQL Server database can run the full EF migration chain and normal seed path, then launch the app and persist both priority values.

## Incremental design

Related baseline stories are #119 (activity tracking) and #151 (time usage analytics). Existing service, repository, view model and table identifiers are to be confirmed in the checkout. The design is incremental and the diagrams are scoped to the changed task path.

TaskPriority already exists at TimeMirror.Core/Enums/TaskPriority.cs. TaskItem lacks Priority in the inspected context. Inspect the enum declaration and configured EF conversion under #133. Record the exact Low and High integers and any extra members or aliases. Resolve mapping conflicts before generating the migration. The database design deliberately uses the verified Low value without assuming zero.

Add a required integer Priority column to the existing mapped task table using the current SQL Server EF Core migration chain. Set its database default to the verified Low integer so existing rows backfill to Low. Review generated SQL and the model snapshot for matching mappings and defaults. Preserve existing row data, keys and relationships. Verify a direct query of upgraded data using the mapped column names. Down removes the column and discards recorded priorities, so exercise it only on a disposable copy.

Initialize new TaskItem instances and create-form selections explicitly to TaskPriority.Low. Load stored values into the edit form, including when the view model is reused. Carry the typed value through existing commands, service inputs, EF entities and read projections. Validate explicit membership in High or Low before calling persistence on either create or update. A rejected value returns through the existing validation surface. A successful save refreshes the affected views through the existing flow.

Use a labeled, non-editable native WPF ComboBox with High and Low in both forms, with keyboard access and visible focus. Show High or Low as text in the task list and agenda. Keep agenda ordering chronological and preserve existing task-list ordering in this story. Priority sorting for the task list is a separate decision pending approval.

## Fresh database release gate

Run the full migration chain on a new, empty SQL Server test database using the repository migration and seed path. Confirm tables exist before their dependent seeds execute, required seed data is present, and the app launches without manual schema or seed fixes. A connection failure is an environment blocker. A missing table or invalid seed after connection is a migration or seeding blocker. Record the first failing step and block release until the clean run succeeds.

## Issue dependencies

| Issue | Responsibility | Prerequisite |
|---|---|---|
| [#133](https://github.com/T1-F26/TimeMirror/issues/133) | Verify the existing Core enum | Design |
| [#130](https://github.com/T1-F26/TimeMirror/issues/130) | Add TaskItem and EF persistence, migration and backfill | #133 |
| [#131](https://github.com/T1-F26/TimeMirror/issues/131) | Carry and validate priority in create and update | #130 |
| [#135](https://github.com/T1-F26/TimeMirror/issues/135) | Bind create defaults and existing edit selection | #131 |
| [#132](https://github.com/T1-F26/TimeMirror/issues/132) | Add native WPF selection and text indicators | #135 |
| [#134](https://github.com/T1-F26/TimeMirror/issues/134) | Run acceptance on the integrated build | #132 and all upstream changes |

## Branch and review workflow

Use feature/129-task-priority/integration as the story integration branch and feature/129-task-priority/tasks/design for the design package, as recorded in the planning chat. Confirm both branches and the intended base before starting. Open the design PR into integration. Branch each implementation issue from integration after its prerequisites land, using the team convention for task branch names. Link each PR to its issue and target integration. Run #134 on the integrated commit and attach evidence before opening the integration PR to main.

## Design artifacts

See the companion technical design and the #134 acceptance plan for execution details. The SVG diagrams are the editable vector references for later consolidation in Lucidchart.

- [ERD delta](diagrams/erd-delta.svg) ([PNG](diagrams/erd-delta.png))
- [Design class delta](diagrams/design-class-delta.svg) ([PNG](diagrams/design-class-delta.png))
- [Create and edit sequence](diagrams/create-edit-sequence.svg) ([PNG](diagrams/create-edit-sequence.png))
- [WPF wireframe](diagrams/ui-wireframe.svg) ([PNG](diagrams/ui-wireframe.png))
- [Issue dependencies](diagrams/task-dependencies.svg) ([PNG](diagrams/task-dependencies.png))
