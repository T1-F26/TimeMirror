# US143 — Developer handoff
Integration: `feature/143-export-agenda/integration`. Branch each task from latest integration. PRs target integration, never main. Keep changes scoped and build before PR. Record actual hours and test evidence. Code freeze Thursday Dec 10 at midnight.

| Issue | Branch suffix under tasks/ | Deliverable |
|---|---|---|
| #144 | 144-design | This design package; lead approval |
| #145 | 145-export-interface | Interface matching README, no UI dependency; merge first |
| #146 | 146-csv-export-service | CSV implementation and serialization/file tests |
| #147 | 147-agenda-export-ui | Agenda command, SaveFileDialog, feedback, busy state, DI and UI button; VM tests |
| #149 | 149-acceptance | Test bed evidence against Acceptance_Tests.md |
| #150 | 150-documentation | Actual design class delta, user instructions and TAC evidence |

#146 and #147 can start after #145 merges; #147 may use a fake implementation for local tests, but do not merge a fake production registration. Coordinate #146 implementation name and namespace. #147 must include UI button because no separate UI task exists. Do not change existing agenda retrieval semantics for other callers. If a new full-agenda retrieval method is needed, coordinate its contract with lead and add ownership tests.

## PR checklist
- [ ] Correct base branch and issue reference
- [ ] Build succeeds
- [ ] Automated tests for changed behavior pass
- [ ] No unrelated migrations or config secrets
- [ ] Actual hours recorded
- [ ] Merge latest integration and resolve conflicts before review

## User guide draft (#150)
Open Agenda, select Export Agenda CSV, choose a destination and confirm. Open the resulting CSV in a spreadsheet or text editor. All your agenda tasks are included, regardless of current calendar view. If no tasks exist, TimeMirror displays a message. If export fails, choose a writable location and retry. Review the file before sharing because it contains your schedule and descriptions. Formula-like text is escaped for spreadsheet safety. Final screenshots and actual UI labels to be added after implementation.
