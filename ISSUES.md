# Quorfee – Issues for AI Agent Sessions

How Quorfee's own work is planned, specified and tracked, and the conventions every agent session follows. The backlog itself is in [backlog/](backlog/README.md): one spec file per **Feature** holding its **Requirements** and their **Tests**, and one GitHub issue per Feature and per **Task** ([Change 0004](changes/0004-lightweight-backlog.md)). Each Task issue is self-contained enough for an AI agent session to pick it up alone, starting from its Feature's spec.

## Conventions for agents

- Read `ETHOS.md` first. It is the owner-approved vision and seven principles (minimalistic, adaptive, open, governed, goal focused, role based, layered) and it overrides anything else. If an issue seems to conflict with it, stop and raise an informer for the owner.
- Then read `README.md`, `IDEAS.md`, `EXAMPLES.md` and the "Context" docs listed in the Feature. Terms are defined in [docs/GLOSSARY.md](docs/GLOSSARY.md), and [docs/ARCHITECTURE.md](docs/ARCHITECTURE.md) shows how the pieces fit together.
- **Examples illustrate, never specify.** Quorfee is a framework, not an app. The golf society, Nickname, Golfer Age, expense approval and every other example are sample domains, used only as test data under `samples/`. Never put a sample-domain concept in Quorfee's core, schemas, roles, skills or code. The two sample domains are the **golf society** and **business analysis** (actors, processes, requirements, entities, measures and metrics, with discussion and change history). Where an acceptance criterion names one, it must pass with both. The business analysis sample shares vocabulary with Quorfee's own concepts but must never be used as, or wired into, Quorfee's own requirements or change records.
- **Requirements are goal focused and technology-free.** They may name open standards and compliance goals (OAuth 2.0, WCAG, GDPR), never products, vendors or implementations. Technologies named in examples (SQL Server, .NET, Azure, OAuth2, React, MAUI, Blazor…) are placeholders for the owner's choice, not defaults. Technology belongs only in suite-level **adapters** in the owner's profile. Requirements never mention tables, ORMs, column types, frameworks or providers. Swapping an adapter must change no requirement.
- **Reference technology profiles** for testing: **A: .NET** (built first; owner's preference) and **B: TypeScript/React**. They are the owner's test choices, not Quorfee defaults. Nothing in the core may assume either.
- **It just works, or informed choice.** Adapters should hide the gap between needs and technology. Where a technological or logical limit is hit, never fail silently, quietly work around it, or default to a paid option. Raise an informer (M3-09) with the options and consequences, and let the role named in the profile decide. See `INFORMED_CHOICE.md`, `ADAPTERS.md`, `INFORMERS.md` and `OPEN_ADAPTATION.md`.
- **Minimalistic: wrap, don't reinvent.** Adapters sit on existing ORMs, databases, UI frameworks, hosts and engines. Do not build a Quorfee ORM or storage engine. Keep Quorfee's own layers thin, and don't reduce every technology to what all of them can do.
- **No leaking between layers** (`LAYERS.md`). Each layer (suite, requirements, adapters, core, roles, samples, generated apps) and each role owns its own concerns. Layers meet only through declared, change-controlled contracts. A leak that seems necessary is raised as a challenge or an informer, never made quietly.
- Quorfee's own core and CLI are written in **.NET** (owner decision, recorded in ADR `M0-02`). This is unrelated to the technology of the apps Quorfee helps build. .NET must never leak out of the core: contracts are language-neutral schemas, never .NET types, and adapters can be written in any language. Until the ADRs are accepted, do not write implementation code other than for M0 issues.
- **Gates bind to responsibilities, never to role names**. Where an issue says a role approves or blocks something, it means the responsibility that role holds by default (for example `approve-security`), and the profile decides who holds it. The default roles and responsibilities are written in M3-01; until then, the role and responsibility ids used in the backlog are the working set.
- Prefer enabling skills and known frameworks over long prohibition lists (`AI_SKILL_BASED.md`).
- Every Feature's pull requests must include tests, doc updates, and no secrets. Security-relevant changes need a note for the Security Officer role.
- Keep changes small; do not start a Feature, or any of its Tasks, while anything in its "Depends on" is open.
- `ETHOS.md` and the other Vision documents it lists change only through an owner-approved Change. The ideas documents (`README.md`, `IDEAS.md`, `EXAMPLES.md` and each idea file) express the owner's intent. Agents may propose changes to them but must mark them for owner approval and never treat them as acceptance criteria to fill in on their own.
- **Initial scope is individual and business apps**. Don't build game-specific features, owner types or adapters until the games stream starts; raise anything that seems to need them as an informer. Deferred game work is listed under "Deferred: games stream" at the end of this file and is not loaded as issues.
- **Consistency and memory** ([CONSISTENCY.md](CONSISTENCY.md)). Change what the issue or change asks for, and keep everything else as it was. Don't re-decide layout, wording, structure or defaults that nobody asked to change. Record the decisions you make beyond the requirements, and read the existing ones before you start. A change you think is an improvement but nobody asked for is raised as an informer, never slipped in.
- **Suite repository** ([SUITE_REPOSITORY.md](SUITE_REPOSITORY.md)). A suite and its apps live in repositories: the suite level in a suite repository, and each app either in it or in an app repository that inherits a pinned, versioned copy of the suite's files. The repository is a capability chosen through an adapter. Never assume a particular version control system or hosting service in the core, a contract or a requirement. Secrets and the owner's live data never go in a repository. A suite starts from the Quorfee bundle, either through `quorfee init` or from the ready-made starter generated from it (M2-08). Neither holds an adapter, technology library or profile answer. Technology enters a suite only through the adapters its profile selects, pinned with their libraries, and apps inherit the pins.
- Who satisfies a gate (AI role, human or both) comes from the owner's profile. Do not hard-code "a human must confirm"; ship it as a profile default instead.

## Issue structure

### Where each thing lives

Each fact has one home, so nothing has to be kept in step.

| Thing | Home | Written as | Done when |
|---|---|---|---|
| **Feature** | A GitHub issue labelled `feature`, and its spec file `backlog/features/<ID>.md` | The outcome, in plain words, with its context and dependencies | All its Tasks are closed and every Test in its spec passes |
| **Requirement** | A `###` section of its Feature's spec file. These are **Quorfee's own requirements**, so they follow its own rule: goals, never implementation ([ETHOS.md](ETHOS.md), "Quorfee applied to itself"). | A statement of what must be true, plus acceptance criteria | Every Test that verifies it passes |
| **Test** | A bullet under the Requirement it verifies, in the same spec file | Given / when / then, or the review checklist | It passes, and the result is recorded in the pull request that closes the Task |
| **Task** | A GitHub issue labelled `task`, a sub-issue of its Feature | What to produce, and "done when" | Its pull request is merged |
| **Iteration** | The issue's milestone | | |
| **Idea** | A file in [backlog/ideas/](backlog/ideas/README.md), outside the plan: no iteration, role, priority or commitment | In plain words, as freely as the conversation it came from | Never: it is firmed into a Feature, or set aside, when the owner chooses |

Only Features and Tasks are issues. Requirements and Tests are versioned with the code and change by pull request, through the same gate as any other backlog change.

### IDs and links

- **IDs.** Features keep their IDs (`M0-01` … `M10-03`). Children add a suffix: `.R` for a Requirement, `.T` for a Task and `.V` for a Test (verification). IDs are never reused. Issue titles start with the ID, for example `M0-01.T1: Write docs/GLOSSARY.md`.
- **Implements.** A Task issue lists the Requirements it delivers, linked to their headings in the spec file.
- **Verifies.** A Test is written under the first Requirement it verifies, and lists every Requirement it verifies. Each other Requirement it verifies says "Also verified by".
- **Depends on.** Written on the Feature (in its spec and its issue). A Feature's Tasks inherit it.
- **Labels.** `feature` or `task`; `role:<id>` for the owning role; and topic labels (for example `data`, `security`) on Features.
- **Separation of duties.** Tests are owned by the Tester role (`derive-tests`, `verify-app`), which are incompatible with the building responsibilities (a separation of duties M3-01 enforces). Whoever works a Task doesn't also verify it, unless the profile records that as an informed choice. Requirements are owned by the Business Analyst (`capture-requirements`) and accepted by the Product Owner.

### Adding work

- **A new Task:** open an issue labelled `task` and `role:<id>`, set the milestone, make it a sub-issue of its Feature, and name the Requirements it implements. Nothing else changes.
- **A new or changed Requirement or Test:** a pull request to the Feature's spec file.
- **A new Feature:** a pull request adding `backlog/features/<ID>.md` and a row in [backlog/README.md](backlog/README.md), then an issue labelled `feature`.
- **An idea** for beyond the plan, which needs no decision now: a pull request adding a file to [backlog/ideas/](backlog/ideas/README.md). An idea that comes up during a Task is noted in its pull request, marked **Idea**, not added there.

### Milestones and phases

Milestones are iterations. They are grouped into phases that follow the Vision's everyday path ([ETHOS.md](ETHOS.md)): set up a suite, define an app, then build it.

| Phase | Iterations | Ends with |
|---|---|---|
| **Foundations** | 0 – Foundations | Decisions recorded, and Quorfee's own repository laid out as its first suite |
| **Set up a suite** | 1 – "Pull in the stack"; 2 – Profiles, adapters, rules and change records; 3 – The AI team | A suite repository with its profile, rules, roles, skills, gates and pinned adapters, where every change is gated, reported as set up (M4-08) |
| **Define an app** | 4 – Define an app | An app repository with accepted, technology-free requirements and no code, reported as ready to build (M4-08) |
| **Build and run** | 5 – Technology-neutral core and adapters; 6 – First end-to-end vertical slice; 7 – Any platform; 8 – Governance and change; 9 – Suites, native and marketplace; 10 – Run, support and improve; 11 – Harden and open up | Apps built, published, governed, run and improved |

- **Phases order the work. They never freeze it.** A suite keeps changing through Changes after its apps are defined, and a later phase may raise a Change to an earlier phase's output.
- **A Feature keeps the ID it was first planned with.** Its milestone says where it is now, so an ID's prefix and its iteration number can differ (for example, M5-01 is in Iteration 4).

### Fields

The detail that used to be custom issue fields is plain text: on the Requirement's line in the spec file (kind, principle, source), on the Test's line (test level, sample domains, technology profiles, owner), and in the Task issue's body (responsibility, area, needs owner approval). The allowed values are unchanged:

| Field | Values | Default |
|---|---|---|
| **Owning role** | The default role ids (written in M3-01; until then, this list): `product-owner`, `project-manager`, `architect`, `change-controller`, `business-analyst`, `security-officer`, `privacy-compliance-officer`, `tester`, `support-technician`, `ux-designer`, `database-developer`, `orm-developer`, `application-developer`, `database-administrator`, `data-analyst`, `release-engineer`, plus `owner` | Requirement: `business-analyst`. Test: `tester`. Feature and Task: must be given |
| **Responsibility** | The responsibility ids used in the backlog (for example `build-app`, `guard-contracts`, `verify-app`), until M3-01 writes the default catalogue | Test: `verify-app` |
| **Layer** | `Suite level`, `Requirements`, `Adapters`, `Core`, `Contracts`, `Roles`, `Samples`, `Generated apps`, `Quorfee project` ([LAYERS.md](LAYERS.md)) | Requirement: its Feature's layer |
| **Kind** (Requirement) | `Functional`, `Non-functional`, `Constraint`, `Compliance` | `Functional` |
| **Principle** (Requirement) | `Minimalistic`, `Adaptive`, `Open`, `Governed`, `Goal focused`, `Role based`, `Layered` (the one it mainly upholds) | none |
| **Area** (Task) | `contracts`, `core`, `adapters`, `roles`, `skills`, `samples`, `docs`, `changes`, `scripts`, `spikes`, `.github`, `root` | none |
| **Needs owner approval** (Task) | `Yes`, `No`. `Yes` means the output is raised for the owner and not merged until approved | `No` |
| **Test level** | `Unit`, `Contract`, `Integration`, `End-to-end`, `Demonstration`, `Inspection` | `Integration` |
| **Sample domains** (Test) | `Both`, `Golf society`, `Business analysis`, `Not applicable`. A Test that uses a sample domain uses both | `Not applicable` |
| **Technology profiles** (Test) | `Both`, `A (.NET)`, `B (TypeScript/React)`, `Not applicable` | `Not applicable` |
| **Runs in CI** (Test) | `Yes`, `No` | `Yes` for Unit, Contract, Integration and End-to-end; `No` otherwise |

### Owning roles

Quorfee's own backlog is worked using its role model. Each Feature and Task names its owning role. Until the roles exist (M3-01), the owner, or an agent session acting for them, plays each role. Legal and licensing work is owned by the Project Manager and escalated to the owner.

---

## Deferred: games stream

Deferred by the owner on 13 December 2026. These are kept so the work isn't lost, not worked. They are not in the backlog's structure and use `G-` IDs, so they aren't loaded as issues. Whether the games stream becomes a branch of this repository or a separate fork is still open; when it starts, a Change brings these back with new IDs, in the same structure as the rest of the backlog.

### G-01: Creative path check
- **Labels:** testing, creative
- **Context:** CREATIVES.md

Run a small creative project (for example a simple browser game) through the same chat-to-app path using a creative profile and workflow pattern. Record which framework pieces fit and which are business-shaped, and raise issues for the gaps (for example game-engine targets or asset pipelines).

**Acceptance criteria**
- [ ] The creative project reaches "here's your app" with no BPMN or corporate gates.
- [ ] Gap list is written up and turned into proposed issues for owner approval.
- [ ] The game engine or runtime is treated as an adapter, like any other technology. The game's requirements stay free of technology.

### G-02: Games stream foundations
- **Labels:** architecture, creative

Add what the games stream needs, as versioned contract changes: the creative owner type, a creative workflow pattern, the game engine capability, game rules as a requirement type, and asset pipelines. Add a creative (game) worked example to the documentation library (M10-02).
