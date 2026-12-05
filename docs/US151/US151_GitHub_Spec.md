# US151 — View Time Usage Analytics (3 SP)

## Scope
Application and task analytics, inclusive date filters, total/task/general time, durations and percentages. Native WPF, no new tables or dependencies.

## Contracts
IAnalyticsService.GetAnalyticsAsync(int userId, DateTime start, DateTime endExclusive): Task<AnalyticsSummary>. Reuse GetByDateRangeAsync; include Session.Task. Normalize process names using first ` - ` delimiter; group tasks by nullable TaskID. Use finalized current-user activity records, clip to half-open range, sum seconds, calculate percentages of total. Unassigned records remain general activity.

## Acceptance
- Both breakdowns and total accurate; date filters update both.
- Task/general totals reconcile; no double count.
- Empty and invalid ranges handled; other users excluded.
- Boundary-crossing records clipped; unfinished/invalid records excluded.
- Historical analytics do not change tracking state.

## Dependencies
152 → 153 → 154 → 155 → 156 → 157 → accept 151.

## Design references
See US151_Design_and_Acceptance.docx and diagram PNG/SVG files. Confirm merged US119 tracker persists SessionID before implementation.
