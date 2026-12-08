# US143 — Acceptance and automated verification
All results pending. TAC V7 Independent Professional #1-12 is the primary source; other role variants add open-file and failure checks.

| ID | Setup/action | Expected result | Traceability |
|---|---|---|---|
| AT01 | Seed two owned tasks on different dates, one completed; export | CSV contains both tasks, correct titles, dates/times and values | TAC 1-12 test 1 |
| AT02 | Use user with empty agenda; export | Clear empty message; no error or file | TAC 1-12 test 2 |
| AT03 | Open AT01 CSV in Excel or text editor | Correct rows, dates, times, priority and completion | Other role export tests |
| AT04 | Lock existing destination against replacement, confirm overwrite and export | Clear failure, no false success, original file intact | Other role export tests |
| RT01 | Cancel Save dialog | No file or data changes | Design |
| RT02 | Export title containing comma, quote, newline and Unicode | Valid CSV, values preserved | Design |
| RT03 | Export formula-like title | Spreadsheet-safe text, not executable formula | Design |
| RT04 | Switch calendar view/date; export | Entire owned agenda, not just visible cells | Design |
| RT05 | Seed another user's task | Other user's task absent | Security |
| RT06 | Compare DB before/after export | No task or session changes | Regression |
| RT07 | Export tasks with null duration and manual actual duration | Empty nullable values and correct recorded duration | Regression |

## Automated tests to implement before freeze
- Unit: serialize known task snapshot; verify header, order, dates, nullable fields, Unicode, escaping and formula protection (AT01/03, RT02/03/07).
- Unit: empty snapshot handling at orchestration layer (AT02); fake dialog cancellation (RT01) if abstraction available.
- File integration: temp directory success and overwrite; locked file failure preserves original and cleans temp (AT04).
- Repository integration: seed two users, retrieve only current user's tasks, include tasks outside visible date (RT04/05/06).
- ViewModel unit: fake service failure produces error and resets busy state; success only after await.

Use existing test projects if present; do not introduce a duplicate framework. Capture deployed UI, exported file and SQL evidence where applicable; record actual results, pass/fail and defect links. Failed TAC tests remain visible in release demo. No results claimed here.
