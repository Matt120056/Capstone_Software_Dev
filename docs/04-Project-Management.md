# 4. Project Management — Backlog, Sprints, Meetings, Contributions

> **Team: please review this page before submitting.** Items marked **[TEAM TO CONFIRM]** are things only you know (who attended, who did which review). Fill them in or delete them — don't submit placeholders.

## 4.1 Product backlog (final status)

| ID | Backlog item | User story | Priority | Sprint | Status |
|---|---|---|---|---|---|
| PB-01 | Create C# console solution and Git repository | — | High | 1 | Done |
| PB-02 | `Transaction`, `TransactionType`, `Budget` models | US1 | High | 1 | Done |
| PB-03 | Main console menu | all | High | 1 | Done |
| PB-04 | User stories, class diagram, initial backlog (Progress Report 1) | — | High | 1 | Done |
| PB-05 | Add and view transactions | US1, US2 | High | 2 | Done |
| PB-06 | Business-rule validation BR1–BR5 (`TransactionValidator`) | US1, US4 | High | 2→4 | Done (was TODO at Check-in 1) |
| PB-07 | Edit and delete transactions, with confirmation | US4 | High | 2→4 | Done |
| PB-08 | Undo last delete (`Stack`) | US4 | Medium | 4 | Done |
| PB-09 | LINQ search/filter (keyword, category, type, date range) and sorting | US2, US3 | High | 2 | Done |
| PB-10 | LINQ summary: income, expenses, net, average, largest; GroupBy category | US6 | High | 2 | Done |
| PB-11 | Category budgets (BR6) with budget vs actual per month (BR7) | US5 | High | 3 | Done |
| PB-12 | Over-budget alert (on start, on add/edit, in budget table) | US5 | High | 3 | Done |
| PB-13 | JSON save/load with System.Text.Json | US7 | High | 3 | Done |
| PB-14 | Safe handling of missing/empty/malformed files; skip invalid records | US7 | High | 3→4 | Done |
| PB-15 | 20 synthetic seed transactions + 5 budgets | — | High | 3 | Done |
| PB-16 | Separate UI from business logic (`ConsoleUI`, `InputHelper`) | — | Medium | 4 | Done |
| PB-17 | 31-case test matrix with expected/actual | — | High | 4 | Done |
| PB-18 | LINQ vs loop comparison | — | Medium | 4 | Done |
| PB-19 | Text spending chart (stretch) | US8 | Low | 4 | Done |
| PB-20 | Monthly CSV export (stretch) | US8 | Low | 4 | Done |
| PB-21 | README, design, testing, risk register, AI disclosure | — | Medium | 4 | Done |
| PB-22 | Presentation slides | — | Medium | 4 | Done |
| PB-23 | Recurring transactions | — | Low | — | Not started (future work) |
| PB-24 | Password-protect / encrypt the data file | — | Low | — | Not started (future work, see R2) |

## 4.2 Sprint plans and reviews

### Sprint 1 — Setup and design (Nov 6 – Nov 10)
**Goal:** choose option, write requirements, set up the repo and a runnable skeleton.
**Planned:** PB-01 – PB-04.
**Review:** Option A chosen; six user stories with acceptance criteria, ERD and backlog written up in *Progress Report 1*. Base program files, models and menu committed. Repository created on GitHub.

### Sprint 2 — Transaction management (Nov 10 – Nov 24)
**Goal:** add/view/search transactions; begin validation and LINQ.
**Planned:** PB-05, PB-06, PB-07, PB-09, PB-10.
**Review:** Add, view, search by category, filter by type, sort by amount, income/expense/net totals and GroupBy by category working (commit *"Added The Base Program Files"*, Nov 16). Validation, edit and delete were left as `TODO` comments assigned to team members (commit *"Added extra TODO comments for team members"*, Nov 17). **Carried over:** PB-06, PB-07.

### Sprint 3 — Budgets and persistence (Nov 24 – Dec 1)
**Goal:** budgets, alerts, JSON.
**Planned:** PB-11 – PB-15.
**Review:** Basic `SetBudget`/`CheckBudgets` and JSON save/load (with `JsonException` handling) existed from Sprint 2 code. Budgets were not validated and counted all months together; seed data was not loaded. **Carried over:** PB-11, PB-14, PB-15 completion.

### Sprint 4 — Completion, testing and documentation (Dec 1 – Dec 6)
**Goal:** finish every carried-over item, test, document, prepare presentation.
**Planned:** PB-06 – PB-08, PB-11 – PB-22.
**Review:**
- Validation rules BR1–BR7 implemented in one validator; edit, delete and undo finished.
- Budget vs actual per month, near-limit and over-budget alerts.
- JSON layer rewritten to report Missing/Empty/Corrupt, back up corrupt files and save safely.
- Code split into Models / Services / UI layers.
- 31 tests written and passing; 9 defects logged and fixed (6 found in the Check-in 1 code).
- Stretch goals done: text chart and CSV export.
- All documentation and slides written. AI assistance was used heavily in this sprint — see [05-Security-and-Ethics.md](05-Security-and-Ethics.md#53-responsible-ai-disclosure).

**Retrospective (what we'd do differently):** most features were carried over from Sprints 2–3 into the last sprint, which compressed testing into the final days. Next time we would finish validation (the riskiest part) in the sprint it was planned for, and write tests alongside each feature rather than at the end.

## 4.3 Meeting notes

| Date | Meeting | Attendees | Agenda / discussion | Decisions & actions |
|---|---|---|---|---|
| Oct 30, 2026 | Group formation | [TEAM TO CONFIRM] | Choose option | Option A — Personal Finance Manager |
| Nov 10, 2026 | Progress Report 1 (in class) | [TEAM TO CONFIRM] | User stories, class diagram, backlog, prototype | Agreed sprint plan in PR1; Matt to set up repo and base code |
| Nov 16–17, 2026 | Working session | [TEAM TO CONFIRM] | Base program, ERD, README | Matt committed base code; validation/edit/delete assigned to Elizabeth or Priscilla via TODOs |
| Nov 24, 2026 | Progress Report 2 (in class) | [TEAM TO CONFIRM] | Feature status, LINQ, JSON, tests, risks | [TEAM TO CONFIRM: what was shown and agreed] |
| Dec 6, 2026 | Final push | [TEAM TO CONFIRM] | Close remaining backlog, testing, docs, slides | Elizabeth updated `Program.cs`/`TransactionType.cs`; remaining work completed with AI assistance and reviewed by [TEAM TO CONFIRM] |
| Dec 15, 2026 | Presentation | All | Demo + individual reflections | Demo script: see slides speaker notes |

## 4.4 Contribution log

Rows 1–3 come straight from the Git history (`evidence/git-commit-history.txt`). **Fill in the remaining rows honestly** — the course asks for a *named* contribution log, and each person's individual reflection on Dec 15 should match it.

| Member | Contributions (evidence) |
|---|---|
| **Matt Pheaton** | Created repo and solution; models, `FinanceManager`, `JsonStorage`, `SeedData`, menu (`ea6e8ff`, `3340292`); README and ERD (`b6a140f`, `2de70af`); Progress Report 1 (`678633f`, `8ac7f75`); assigned TODOs (`d4c2447`). 12 commits, Nov 16–17. |
| **Elizabeth Mueni Busy** | Updated `Program.cs` and `TransactionType.cs` (`7f9694e`, `7ee8062`, Dec 6). [TEAM TO CONFIRM: any other work — testing, slides, docs review] |
| **Priscilla Olohi Eke** | No commits in the repository history. [TEAM TO CONFIRM: non-code contributions — e.g. Progress Report 2, testing, risk register, slides, review] |
| **AI assistant (Claude, Anthropic)** | Sprint 4: generated the validator, completed CRUD/undo/budget/report features, rewrote JSON layer and UI, wrote the test project, transcripts and draft documentation/slides, based on the team's Check-in 1 code and requirements. Reviewed and tested by: [TEAM TO CONFIRM]. |

## 4.5 Git commit history

Full history: [`evidence/git-commit-history.txt`](evidence/git-commit-history.txt). Two iterative checkpoints are visible: **Checkpoint 1** (Nov 16–17: base code, README, Progress Report 1) and **Checkpoint 2** (Dec 6: final features, tests, documentation). Commit the final work in small, named commits (see README → *Committing the final work*) so the history shows the steps rather than one large upload.
