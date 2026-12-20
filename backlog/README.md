# Quorfee backlog

How Quorfee's own work is planned and tracked ([Change 0004](../changes/0004-lightweight-backlog.md)).

| What | Where | Status lives in |
|---|---|---|
| **Feature** | A GitHub issue labelled `feature`, plus its spec in [`features/`](features/) | GitHub (closed when all its Tasks are) |
| **Task** | A GitHub issue labelled `task`, a sub-issue of its Feature | GitHub (closed when its pull request merges) |
| **Iteration** | The issue's milestone | GitHub |
| **Requirement** | A `###` section of the Feature's spec file | The repository, changed by pull request |
| **Test** | A bullet under the Requirement it verifies | The repository; results go in the pull request |
| **Idea** | A file in [`ideas/`](ideas/README.md), outside the plan | None: no iteration, role or commitment |

Each fact has one home, so nothing is synced. Only Features and Tasks are issues.

## Features

| Feature | Iteration | Depends on | Reqs | Tests | Tasks |
|---|---|---|---|---|---|
| [M0-01: Write glossary and architecture overview](features/M0-01.md) | 0 | none | 3 | 1 | 2 |
| [M0-02: Architecture decision records for core technology choices](features/M0-02.md) | 0 | M0-01, M0-05 | 5 | 1 | 4 |
| [M0-03: Repository scaffolding, CI and contribution rules](features/M0-03.md) | 0 | M0-02 | 4 | 3 | 3 |
| [M0-04: Licence, embedding model and data-privacy decision](features/M0-04.md) | 0 | none | 5 | 1 | 4 |
| [M0-05: Feasibility spike – one set of requirements, two stacks](features/M0-05.md) | 0 | none | 3 | 4 | 3 |
| [M1-01: Define the Quorfee "stack bundle" format](features/M1-01.md) | 1 | M0-02, M0-03 | 3 | 2 | 2 |
| [M1-02: Command line tool `quorfee` (init, status, upgrade)](features/M1-02.md) | 1 | M1-01 | 2 | 1 | 2 |
| [M1-03: AI-platform adapters (instruction packs)](features/M1-03.md) | 1 | M1-01 | 3 | 2 | 1 |
| [M1-04: Chat tool server (bot interface)](features/M1-04.md) | 1 | M1-02 | 2 | 2 | 1 |
| [M1-05: Quick-start documentation and demo script](features/M1-05.md) | 1 | M1-03, M1-04 | 1 | 1 | 1 |
| [M2-01: Setup interview engine](features/M2-01.md) | 2 | M1-02 | 4 | 3 | 2 |
| [M2-02: Profile schema and storage](features/M2-02.md) | 2 | M2-01, M2-06, M2-07 | 3 | 3 | 2 |
| [M2-03: Document ingestion for rules and requirements](features/M2-03.md) | 2 | M2-02 | 3 | 2 | 1 |
| [M2-04: Machine-checkable rules engine](features/M2-04.md) | 2 | M2-02, M2-06 | 3 | 2 | 2 |
| [M2-05: Theme definition from branding](features/M2-05.md) | 2 | M2-02 | 1 | 1 | 1 |
| [M2-06: Minimal change record and decision log](features/M2-06.md) | 2 | M1-01, M1-04 | 4 | 4 | 3 |
| [M2-07: Suite repository and app inheritance](features/M2-07.md) | 2 | M1-02, M2-06 | 5 | 4 | 3 |
| [M2-08: Starting points: the starter repository and pinned technology](features/M2-08.md) | 2 | M1-01, M1-02, M2-02, M2-07 | 3 | 3 | 4 |
| [M2-09: Purge information revealed by accident](features/M2-09.md) | 2 | M2-06, M2-07 | 4 | 4 | 4 |
| [M3-01: Role definition model and registry](features/M3-01.md) | 3 | M1-01, M2-02, M2-06, M1-04 | 4 | 3 | 4 |
| [M3-02: Skill packs](features/M3-02.md) | 3 | M3-01 | 2 | 2 | 2 |
| [M3-03: Workflow and gate engine for the development process](features/M3-03.md) | 3 | M3-01, M2-06 | 3 | 2 | 2 |
| [M3-04: AI provider abstraction](features/M3-04.md) | 3 | M3-01, M3-09 | 3 | 2 | 1 |
| [M3-05: Role challenge mechanism](features/M3-05.md) | 3 | M3-03, M2-06 | 1 | 2 | 1 |
| [M3-06: Human responsibility mapping](features/M3-06.md) | 3 | M3-01, M1-04 | 1 | 1 | 1 |
| [M3-07: Architect role, ethics and strategy guidance](features/M3-07.md) | 3 | M3-01, M3-03 | 2 | 2 | 1 |
| [M3-08: Cost tracking and budgets](features/M3-08.md) | 3 | M3-04, M3-09 | 3 | 2 | 2 |
| [M3-09: Informers and informed choice](features/M3-09.md) | 3 | M3-01, M3-03, M2-06 | 5 | 4 | 2 |
| [M3-10: Changes are proposed, gated and applied in the repository](features/M3-10.md) | 3 | M2-06, M2-07, M3-03, M3-09 | 2 | 2 | 3 |
| [M4-01: Technology-free requirements and data model language](features/M4-01.md) | 4 | M0-02 | 5 | 4 | 2 |
| [M4-07: Sample domain requirement sets](features/M4-07.md) | 4 | M4-01 | 2 | 2 | 3 |
| [M4-08: Ready to build: when a suite is set up and an app is defined](features/M4-08.md) | 4 | M2-07, M2-08, M3-03, M3-10, M4-01 | 3 | 2 | 2 |
| [M4-09: Share a suite repository across a team's machines](features/M4-09.md) | 4 | M2-07, M4-03 | 4 | 4 | 3 |
| [M5-01: Requirements drafting (chat, document, or by example)](features/M5-01.md) | 4 | M2-03, M3-02, M3-03 | 4 | 3 | 2 |
| [M4-02: Versioned migrations](features/M4-02.md) | 5 | M4-01, M4-03 | 2 | 3 | 2 |
| [M4-03: Adapter interface and the two reference profiles' storage adapters](features/M4-03.md) | 5 | M4-01, M4-04, M4-07, M3-09 | 6 | 5 | 4 |
| [M4-04: Security – authentication, authorisation, audit](features/M4-04.md) | 5 | M0-02, M0-04, M2-06 | 3 | 2 | 3 |
| [M4-05: Standard workflow steps for applications](features/M4-05.md) | 5 | M4-01, M4-04, M4-07 | 1 | 1 | 1 |
| [M4-06: Themed UI component set and tokens](features/M4-06.md) | 5 | M2-05, M0-04 | 3 | 3 | 2 |
| [M5-02: Plan-and-build orchestration](features/M5-02.md) | 6 | M5-01, M4-01, M4-06, M4-07, M2-08, M4-08 | 6 | 6 | 1 |
| [M5-03: Security review gate](features/M5-03.md) | 6 | M5-02, M4-04 | 1 | 1 | 1 |
| [M5-04: Test generation and verification](features/M5-04.md) | 6 | M5-02 | 2 | 3 | 2 |
| [M5-05: End-to-end demo and report](features/M5-05.md) | 6 | M5-03, M5-04, M5-06, M5-09, M5-10, M5-11, M3-08 | 1 | 1 | 1 |
| [M5-06: Deploy generated apps to owner-chosen hosting, with a generated pipeline](features/M5-06.md) | 6 | M5-02, M4-03, M4-04 | 3 | 2 | 1 |
| [M5-07: Browser-based way in for non-developers](features/M5-07.md) | 6 | M1-04, M5-02 | 3 | 2 | 1 |
| [M5-08: Individual path check](features/M5-08.md) | 6 | M5-02, M3-03 | 2 | 2 | 1 |
| [M5-09: Technology swap proof](features/M5-09.md) | 6 | M5-02, M5-04, M4-03 | 2 | 1 | 1 |
| [M5-10: Product acceptance gate](features/M5-10.md) | 6 | M5-02, M5-04, M3-03 | 3 | 3 | 2 |
| [M5-11: Privacy and compliance review gate](features/M5-11.md) | 6 | M5-02, M4-01, M4-04, M3-03, M3-09 | 3 | 3 | 2 |
| [M6-01: Form-factor abstraction](features/M6-01.md) | 7 | M5-02 | 2 | 2 | 1 |
| [M6-02: Cross-framework UI generation](features/M6-02.md) | 7 | M6-01, M4-06 | 2 | 1 | 1 |
| [M6-03: Windows and Linux desktop packaging](features/M6-03.md) | 7 | M6-02 | 1 | 1 | 1 |
| [M6-04: Android packaging](features/M6-04.md) | 7 | M6-02 | 1 | 1 | 1 |
| [M6-05: Progressive web app output](features/M6-05.md) | 7 | M6-01 | 1 | 1 | 1 |
| [M6-06: iOS and macOS packaging](features/M6-06.md) | 7 | M6-02 | 1 | 1 | 1 |
| [M7-01: Change record and approval model](features/M7-01.md) | 8 | M2-06, M3-03, M3-10, M4-04 | 3 | 2 | 1 |
| [M7-02: Issue-driven change pipeline](features/M7-02.md) | 8 | M7-01, M5-02 | 3 | 2 | 1 |
| [M7-03: Zero-code draft editing](features/M7-03.md) | 8 | M7-02, M5-07 | 1 | 1 | 1 |
| [M7-04: Code-assisted editing and PR review](features/M7-04.md) | 8 | M7-01, M2-04, M3-10 | 2 | 1 | 2 |
| [M7-05: Security challenge of changes and breach recording](features/M7-05.md) | 8 | M3-05, M7-01 | 1 | 1 | 1 |
| [M8-01: Portal shell and shared master data](features/M8-01.md) | 9 | M5-02, M4-04 | 1 | 1 | 1 |
| [M8-02: Standalone app from a suite app](features/M8-02.md) | 9 | M8-01, M6-03 | 1 | 1 | 1 |
| [M8-03: Marketplace publication](features/M8-03.md) | 9 | M6-04, M7-01 | 1 | 1 | 1 |
| [M8-04: Data exploitation and reporting](features/M8-04.md) | 9 | M4-03, M4-04 | 3 | 2 | 2 |
| [M9-01: In-app change request capture](features/M9-01.md) | 10 | M7-02 | 2 | 1 | 1 |
| [M9-02: Usage telemetry (opt-in)](features/M9-02.md) | 10 | M4-04 | 1 | 1 | 1 |
| [M9-03: Exception and performance monitoring (opt-in)](features/M9-03.md) | 10 | M4-04 | 1 | 1 | 1 |
| [M9-04: Recommendation engine to change issues](features/M9-04.md) | 10 | M9-02, M9-03, M7-02 | 1 | 1 | 1 |
| [M9-05: Application support workflow](features/M9-05.md) | 10 | M7-02, M9-01 | 2 | 1 | 1 |
| [M9-06: Ongoing vulnerability management for deployed apps](features/M9-06.md) | 10 | M5-06, M7-02 | 2 | 1 | 1 |
| [M9-07: Upgrade deployed apps when the framework changes](features/M9-07.md) | 10 | M4-02, M5-06, M1-01 | 2 | 1 | 1 |
| [M9-08: Retirement and data retention](features/M9-08.md) | 10 | M5-06, M7-01 | 1 | 1 | 1 |
| [M9-09: Live data operations](features/M9-09.md) | 10 | M5-06, M4-02, M4-03, M3-09 | 3 | 2 | 2 |
| [M10-01: Security assessment of Quorfee itself](features/M10-01.md) | 11 | M5-05 | 1 | 1 | 1 |
| [M10-02: Documentation and examples library](features/M10-02.md) | 11 | M8-01, M5-08 | 1 | 1 | 1 |
| [M10-03: Release and versioning process](features/M10-03.md) | 11 | M10-01 | 1 | 3 | 1 |

Generated once by `scripts/backlog/split_issues.py`. Add a row by hand when a Feature is added.

## Loading into GitHub (once)

1. **Create the Project** (a few clicks, no API): your profile, **Projects**, **New project**, *Table*. Name it *Quorfee*.
2. **Turn on auto-add** so the loader never has to call the Projects API: in the Project, **⋯**, **Workflows**,
   **Auto-add to project**, repository `quorfee`, filter `is:issue label:feature,task`, then **Save and turn on**.
   Also check that **Item closed** (sets Status to Done) and **Pull request merged** are on.
3. **Dry run**, then load. The first run can be just the next few iterations; load the rest later with the same command.

   ```powershell
   python scripts/backlog/load_github.py --iterations 0-2
   python scripts/backlog/load_github.py --apply --iterations 0-2
   ```

   If issues from the earlier load still exist, the loader reuses Features and Tasks by their ID and
   re-parents the Tasks. Add `--close-superseded` to close the old Requirement and Test issues, each
   with a comment pointing to its spec file.

   The loader stays inside GitHub's limits on its own: writes at least a second apart, at most 60 a
   minute and 400 an hour (GitHub allows 80 and 500), and it waits as long as GitHub asks when told
   to slow down. If it stops for any reason (Ctrl-C, a network failure, GitHub refusing for too
   long), nothing needs rolling back: **run the same command again** and it carries on, reusing
   every issue and link already made. Progress is kept in `backlog/.load-state.json` (not
   committed). If it reports an ID with more than one issue, close the extra copies by hand.
   To test the loader: `python -m unittest scripts/backlog/test_load_github.py`.
4. **Delete `backlog/TASKS.md`** once every Task is loaded, so GitHub is the only copy.
   *Done:* the load finished on 13 December 2026 (issues #6 to #202) and the file was deleted on
   14 December 2026. The loader now finds no Tasks and checks Features only. Add a new Task as an
   issue, as [ISSUES.md](../ISSUES.md) says.

## Views (set up once in the Project)

| View | Layout | Settings |
|---|---|---|
| **Plan** | Table | Filter `label:task`, group by **Parent issue**, show Milestone, Status, Labels |
| **Iteration** | Board | Filter `label:task milestone:"Iteration 0 – Foundations"` (change per iteration), columns by Status |
| **Features** | Table | Filter `label:feature`, show **Sub-issues progress**, Milestone, group by Milestone |
| **Roadmap** | Roadmap | Filter `label:feature`, group by Milestone |

Slice any view from the filter bar, for example `label:role:architect`, `parent-issue:Quorfee/quorfee#12` or `-status:Done`.
