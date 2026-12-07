# US136 — Set Manual Time (1 SP)

## Scope and decision
As an Academic User, I want to set a manual time from the app so that I can manually record the time spent on my activities. (#136, 1 SP). Design task #137. Proposed minimum scope: edit actual minutes on an owned, completed task with no active session. This avoids completion overwriting the manual value. Manual entry replaces actual duration, not adds to it. No synthetic activity records; #151 remains based on recorded activity.

## Data and business rules
Reuse TaskItem.ActualMinutes (nullable int). No schema migration is proposed. Existing tracked sessions and PlannedMinutes remain unchanged. Accept whole minutes from 0 through Int32.MaxValue; reject blank, negative, fractional or overflowing input. Cancel leaves data unchanged. Zero is a valid recorded duration. Repeated saves replace the previous value. Reject incomplete tasks, active sessions and tasks not owned by the current user. If reopening completed tasks is supported, subsequent completion recalculates actual time from tracking; manual provenance is not retained. Confirm this policy before implementation.

## Implementation contracts
Proposed ITaskService.SetManualDurationAsync(int userId, int taskId, int minutes): Task. TaskService loads the owned task, validates eligibility, sets ActualMinutes, and calls the existing update task repository method. Verify that method persists ActualMinutes and preserves other fields, including Priority from #129. TaskViewModel exposes ManualMinutesText, CanEditManualDuration, SaveManualDurationCommand and validation feedback. Refresh the task and comparison data after save. TaskDetailsViewUC uses a TextBox and Save button. Names are proposed; inspect actual signatures before coding.

## Integration and dependencies
#137 design → #138 service → #139 ViewModel → #140 view → #141 acceptance → #142 final documentation. Branch from main: feature/136-manual-time/integration; task branch feature/136-manual-time/tasks/137-design. Review and merge task PRs into integration; merge into main after acceptance. #129 edits overlapping task service, model and views: reconcile both changes before final merge and retest both stories. Verify fresh database setup independently; this story adds no migration.

## Limitations and approval
Completed-only entry, replacement semantics, zero acceptance and reopening behavior are design assumptions, not confirmed TAC requirements. No persistent distinction between manual and tracked actual duration is possible with the existing field. If the team requires entry before completion, additive time, or durable provenance, revise the design and introduce a separate persisted manual duration field. No implementation or runtime tests have been performed.

## Acceptance criteria
- [ ] AT01: Completed owned task, planned 90, actual 60; save 75 → Actual 75; comparison difference -15
- [ ] AT02: Restart application after AT01 → Actual remains 75
- [ ] AT03: Save 0, then save 45 → Actual 0, then 45; not additive
- [ ] AT04: Try blank, -1, 1.5, 2147483648 → Validation; no database changes
- [ ] AT05: Cancel edited value → Original actual retained
- [ ] AT06: Incomplete task or active session → Entry unavailable; service rejects
- [ ] AT07: Attempt update for another user → Rejected; no data changes
- [ ] AT08: Compare activity records before/after → No records or sessions changed; #151 unchanged
- [ ] AT09: Check planned duration, notes, priority → Other fields preserved
- [ ] AT10: Reopen/recomplete if supported → Tracked actual recalculated per proposed policy
- [ ] AT11: Run fresh test bed and regression → Migrations succeed; tracking and priority still work