# Quorfee – Issues for AI Agent Sessions

Backlog for Quorfee. It is structured as **Features**, **Requirements**, **Tasks** and **Tests**, so it can be loaded into GitHub with a custom issue type for each and custom issue fields where they help (see "Issue structure"). Each issue is self-contained enough for an AI agent session to pick it up alone, starting from its Feature.

## Conventions for agents

- Read `ETHOS.md` first. It is the owner-approved vision and seven principles (minimalistic, adaptive, open, governed, goal focused, role based, layered) and it overrides anything else. If an issue seems to conflict with it, stop and raise an informer for the owner.
- Then read `README.md`, `IDEAS.md`, `EXAMPLES.md` and the "Context" docs listed in the Feature.
- **Examples illustrate, never specify.** Quorfee is a framework, not an app. The golf society, Nickname, Golfer Age, expense approval and every other example are sample domains, used only as test data under `samples/`. Never put a sample-domain concept in Quorfee's core, schemas, roles, skills or code. The two sample domains are the **golf society** and **business analysis** (actors, processes, requirements, entities, measures and metrics, with discussion and change history). Where an acceptance criterion names one, it must pass with both. The business analysis sample shares vocabulary with Quorfee's own concepts but must never be used as, or wired into, Quorfee's own requirements or change records.
- **Requirements are goal focused and technology-free.** They may name open standards and compliance goals (OAuth 2.0, WCAG, GDPR), never products, vendors or implementations. Technologies named in examples (SQL Server, .NET, Azure, OAuth2, React, MAUI, Blazor…) are placeholders for the owner's choice, not defaults. Technology belongs only in suite-level **adapters** in the owner's profile. Requirements never mention tables, ORMs, column types, frameworks or providers. Swapping an adapter must change no requirement.
- **Reference technology profiles** for testing: **A: .NET** (built first; owner's preference) and **B: TypeScript/React**. They are the owner's test choices, not Quorfee defaults. Nothing in the core may assume either.
- **It just works, or informed choice.** Adapters should hide the gap between needs and technology. Where a technological or logical limit is hit, never fail silently, quietly work around it, or default to a paid option. Raise an informer (M3-09) with the options and consequences, and let the role named in the profile decide. See `INFORMED_CHOICE.md`, `ADAPTERS.md`, `INFORMERS.md` and `OPEN_ADAPTATION.md`.
- **Minimalistic: wrap, don't reinvent.** Adapters sit on existing ORMs, databases, UI frameworks, hosts and engines. Do not build a Quorfee ORM or storage engine. Keep Quorfee's own layers thin, and don't reduce every technology to what all of them can do.
- **No leaking between layers** (`LAYERS.md`). Each layer (suite, requirements, adapters, core, roles, samples, generated apps) and each role owns its own concerns. Layers meet only through declared, change-controlled contracts. A leak that seems necessary is raised as a challenge or an informer, never made quietly.
- Quorfee's own core and CLI are written in **.NET** (owner decision, recorded in ADR `M0-02`). This is unrelated to the technology of the apps Quorfee helps build. .NET must never leak out of the core: contracts are language-neutral schemas, never .NET types, and adapters can be written in any language. Until the ADRs are accepted, do not write implementation code other than for M0 issues.
- **Gates bind to responsibilities, never to role names**. Where an issue says a role approves or blocks something, it means the responsibility that role holds by default (for example `approve-security`), and the profile decides who holds it. The default roles and responsibilities are written in M3-01; until then, the role and responsibility ids used in this file are the working set.
- Prefer enabling skills and known frameworks over long prohibition lists (`AI_SKILL_BASED.md`).
- Every Feature's pull requests must include tests, doc updates, and no secrets. Security-relevant changes need a note for the Security Officer role.
- Keep changes small; do not start a Feature, or any of its Tasks, while anything in its "Depends on" is open.
- `ETHOS.md` and the other Vision documents it lists change only through an owner-approved Change. The ideas documents (`README.md`, `IDEAS.md`, `EXAMPLES.md` and each idea file) express the owner's intent. Agents may propose changes to them but must mark them for owner approval and never treat them as acceptance criteria to fill in on their own.
- **Initial scope is individual and business apps**. Don't build game-specific features, owner types or adapters until the games stream starts; raise anything that seems to need them as an informer. Deferred game work is listed under "Deferred: games stream" at the end of this file and is not loaded as issues.
- **Consistency and memory** ([CONSISTENCY.md](CONSISTENCY.md)). Change what the issue or change asks for, and keep everything else as it was. Don't re-decide layout, wording, structure or defaults that nobody asked to change. Record the decisions you make beyond the requirements, and read the existing ones before you start. A change you think is an improvement but nobody asked for is raised as an informer, never slipped in.
- **Suite repository** ([SUITE_REPOSITORY.md](SUITE_REPOSITORY.md)). A suite and its apps live in repositories: the suite level in a suite repository, and each app either in it or in an app repository that inherits a pinned, versioned copy of the suite's files. The repository is a capability chosen through an adapter. Never assume a particular version control system or hosting service in the core, a contract or a requirement. Secrets and the owner's live data never go in a repository. A suite starts from the Quorfee bundle, either through `quorfee init` or from the ready-made starter generated from it (M2-08). Neither holds an adapter, technology library or profile answer. Technology enters a suite only through the adapters its profile selects, pinned with their libraries, and apps inherit the pins.
- Who satisfies a gate (AI role, human or both) comes from the owner's profile. Do not hard-code "a human must confirm"; ship it as a profile default instead.

## Issue structure

### The four issue types

| Type | What it is | Written as | Closed when |
|---|---|---|---|
| **Feature** | A capability of the Quorfee framework, delivered in one iteration. | The outcome, in plain words, with its context and dependencies | All its Requirements and Tasks are closed |
| **Requirement** | One goal the Feature must meet. These are **Quorfee's own requirements**, so they follow its own rule: goals, never implementation ([ETHOS.md](ETHOS.md), "Quorfee applied to itself"). Implementation choices go in Tasks and ADRs. | A statement of what must be true, plus acceptance criteria | Every Test that verifies it passes |
| **Task** | A piece of work that delivers one or more Requirements: a document, an ADR, code, a schema, a pipeline. Owned by one role. | What to produce, and "done when" | Its pull request is merged |
| **Test** | A check that proves a Requirement is met: an automated test, a documented manual test, a demonstration, or an inspection (review) where nothing can be automated yet. | Given / when / then, or the review checklist | It passes, and the result is recorded |

### Hierarchy and links

```
Feature (M2-04)
├── Requirement (M2-04.R1)          sub-issue of the Feature
│   └── Test (M2-04.V1)             sub-issue of the first Requirement it verifies
└── Task (M2-04.T1)                 sub-issue of the Feature; "Implements" names its Requirements
```

- **IDs.** Features keep their existing IDs (`M0-01` … `M10-03`). Children add a suffix: `.R` for a Requirement, `.T` for a Task and `.V` for a Test (verification). IDs are never reused.
- **Sub-issues.** Requirements and Tasks are sub-issues of their Feature. A Test is a sub-issue of the first Requirement it verifies, so a Requirement's progress bar shows its passing Tests.
- **Implements / Verifies.** A Task lists the Requirements it delivers. A Test lists every Requirement it verifies. The loader rewrites these to issue links.
- **Depends on.** Set on Features and turned into GitHub "blocked by" relationships. A Feature's Tasks inherit it.
- **Milestone and labels.** Set on the Feature and inherited by its children. Milestones are the iterations. Labels are topics only (for example `data`, `security`); the type and the owning role are no longer labels.
- **Separation of duties.** Tests are owned by the Tester role (`derive-tests`, `verify-app`), which are incompatible with the building responsibilities (a separation of duties M3-01 enforces). Whoever works a Task doesn't also verify it, unless the profile records that as an informed choice. Requirements are owned by the Business Analyst (`capture-requirements`) and accepted by the Product Owner.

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
- Features appear in this file in milestone order, and in ID order within a milestone.

### Custom issue fields

Create these as organisation issue fields in GitHub and pin each to the types shown. Allowed values are fixed so the loader can check them. Fields not given in an issue take the default shown.

| Field | GitHub field type | Used on | Values | Default |
|---|---|---|---|---|
| **Owning role** | Single select | All four | The default role ids (written in M3-01; until then, this list): `product-owner`, `project-manager`, `architect`, `change-controller`, `business-analyst`, `security-officer`, `privacy-compliance-officer`, `tester`, `support-technician`, `ux-designer`, `database-developer`, `orm-developer`, `application-developer`, `database-administrator`, `data-analyst`, `release-engineer`, plus `owner` | Requirement: `business-analyst`. Test: `tester`. Feature and Task: must be given |
| **Responsibility** | Single select | Task, Test | The responsibility ids used in this file (for example `build-app`, `guard-contracts`, `verify-app`), until M3-01 writes the default catalogue | Test: `verify-app` |
| **Layer** | Single select | Feature, Requirement | The layers in [LAYERS.md](LAYERS.md), plus Contracts from the repository layout (M0-02), plus Quorfee project for Quorfee's own governance: `Suite level`, `Requirements`, `Adapters`, `Core`, `Contracts`, `Roles`, `Samples`, `Generated apps`, `Quorfee project` | Requirement: its Feature's layer |
| **Requirement kind** | Single select | Requirement | `Functional`, `Non-functional`, `Constraint`, `Compliance` | `Functional` |
| **Principle** | Single select | Requirement | The seven principles: `Minimalistic`, `Adaptive`, `Open`, `Governed`, `Goal focused`, `Role based`, `Layered` (the one it mainly upholds) | none |
| **Source** | Text | Requirement | The documents the Requirement comes from (for example `CONSISTENCY.md`) | its Feature's Context |
| **Area** | Single select | Task | Where the work lands, from the repository layout (M0-02): `contracts`, `core`, `adapters`, `roles`, `skills`, `samples`, `docs`, `changes`, `scripts`, `spikes`, `.github`, `root` | none |
| **Needs owner approval** | Single select | Task | `Yes`, `No`. `Yes` means the output is raised for the owner and not merged until approved | `No` |
| **Test level** | Single select | Test | `Unit`, `Contract`, `Integration`, `End-to-end`, `Demonstration`, `Inspection` | `Integration` |
| **Sample domains** | Single select | Test | `Both`, `Golf society`, `Business analysis`, `Not applicable`. A Test that uses a sample domain uses both | `Not applicable` |
| **Technology profiles** | Single select | Test | `Both`, `A (.NET)`, `B (TypeScript/React)`, `Not applicable` | `Not applicable` |
| **Runs in CI** | Single select | Test | `Yes`, `No` | `Yes` for Unit, Contract, Integration and End-to-end; `No` otherwise |

Milestone, labels, sub-issues and "blocked by" use GitHub's built-in features, not custom fields.

### Format in this file

Each `## ID: Title` heading is a Feature and each `### ID: Title` heading under it is one of its Requirements, Tasks or Tests. Fields are the bullet lines `- **Field:** value` directly under the heading.

### Owning roles

Quorfee's own backlog is worked using its role model. Each Feature and Task names its owning role. Until the roles exist (M3-01), the owner, or an agent session acting for them, plays each role. Legal and licensing work is owned by the Project Manager and escalated to the owner.

---

## M0-01: Write glossary and architecture overview
- **Type:** Feature
- **Milestone:** Iteration 0 – Foundations
- **Labels:** docs, architecture
- **Owning role:** architect
- **Layer:** Quorfee project
- **Depends on:** none
- **Context:** README.md, IDEAS.md, LIFECYCLE.md, OPERATIONAL.md, CONSISTENCY.md

A shared vocabulary and one picture of how Quorfee fits together, with the suite / app line and the requirements / adapters line visible, so every later decision uses the same words.

### M0-01.R1: Every Quorfee term has one agreed definition
- **Type:** Requirement
- **Kind:** Functional
- **Principle:** Goal focused
- **Source:** README.md, IDEAS.md, CONSISTENCY.md

Every term used in the existing `.md` files is defined, or linked to the document that defines it.

**Acceptance criteria**
- [ ] Defines Profile, Rule, Role, Skill, Workflow, Gate, Change, Suite, Portal, Master data and Form factor.
- [ ] Defines the terms that draw the line: Suite level, App level, Requirement (technology-free), Adapter (maps requirements onto one technology choice), Technology profile (the set of adapters in a profile), Informer, Informed choice and Sample domain.
- [ ] Defines Capability, Responsibility and Contract, consistent with the repository layout and contracts proposed in M0-02.
- [ ] Defines the terms added since: separation of duties (incompatible pairs), app memory, and intended, consequential and incidental differences ([CONSISTENCY.md](CONSISTENCY.md)).

### M0-01.R2: The architecture shows technology can't flow back into requirements
- **Type:** Requirement
- **Kind:** Constraint
- **Principle:** Layered
- **Source:** LAYERS.md

**Acceptance criteria**
- [ ] Requirements are shown flowing through adapters to generated code, with no path for technology to flow back into requirements.
- [ ] The suite / app line and the requirements / adapters line are visible.
- [ ] The four repository areas (core, adapters, roles, contracts) and their dependency rule are shown.

### M0-01.R3: The architecture shows every way in and every concern
- **Type:** Requirement
- **Kind:** Functional
- **Principle:** Role based
- **Source:** MANAGERIAL.md, SUPPORTIVE.md, OPERATIONAL.md, LIFECYCLE.md

**Acceptance criteria**
- [ ] Shows how chat, CLI, bot and the browser way in reach the role engine, framework libraries and generated apps.
- [ ] Shows the Managerial / Supportive / Operational role groups (groups of roles, not technical layers), the technical concerns (Data Storage, Data Management, Security, UI, Workflow) and the Lifecycle stages.
- [ ] Is consistent with the drafted `LIFECYCLE.md` and `OPERATIONAL.md`; any suggested changes to them are raised for owner approval, not made directly.

### M0-01.T1: Write `docs/GLOSSARY.md`
- **Type:** Task
- **Owning role:** architect
- **Responsibility:** guard-contracts
- **Area:** docs
- **Implements:** M0-01.R1

**Done when**
- [ ] `docs/GLOSSARY.md` exists and the existing documents link to it where they first use a term.

### M0-01.T2: Write `docs/ARCHITECTURE.md` with a Mermaid diagram
- **Type:** Task
- **Owning role:** architect
- **Responsibility:** guard-contracts
- **Area:** docs
- **Implements:** M0-01.R2, M0-01.R3

**Done when**
- [ ] `docs/ARCHITECTURE.md` exists with the diagram.
- [ ] Suggested changes to `LIFECYCLE.md` or `OPERATIONAL.md` are listed for the owner, not made.

### M0-01.V1: Review the glossary and architecture against the existing documents
- **Type:** Test
- **Verifies:** M0-01.R1, M0-01.R2, M0-01.R3
- **Owning role:** business-analyst
- **Responsibility:** keep-requirements-technology-free
- **Test level:** Inspection

Search every `.md` file for terms not in the glossary. Trace each arrow in the diagram and confirm none carries technology into requirements. Confirm every way in, role group, concern and Lifecycle stage appears.

## M0-02: Architecture decision records for core technology choices
- **Type:** Feature
- **Milestone:** Iteration 0 – Foundations
- **Labels:** docs, architecture, decision
- **Owning role:** architect
- **Layer:** Quorfee project
- **Depends on:** M0-01, M0-05
- **Context:** AI_SKILL_BASED.md, USER_INTERFACE.md, DATA_STORAGE.md

The big choices written down as decision records (status: proposed), each with options, trade-offs and a recommendation, for the owner to accept. They start from the feasibility spike findings.

### M0-02.R1: Every core choice is an owner-accepted decision with options
- **Type:** Requirement
- **Kind:** Constraint
- **Principle:** Governed
- **Source:** ETHOS.md

**Acceptance criteria**
- [ ] One ADR per decision, each with at least two options and a recommendation.
- [ ] A human can mark each accepted through pull request approval.

### M0-02.R2: A requirement can be written with no technology and consumed by two different adapters
- **Type:** Requirement
- **Kind:** Constraint
- **Principle:** Goal focused
- **Source:** ADAPTERS.md

**Acceptance criteria**
- [ ] The requirements-language ADR shows a sample requirement with no technology terms.
- [ ] The adapter ADR shows the same requirement consumed by two different adapters, and covers how adapters are versioned and swapped.

### M0-02.R3: Quorfee's implementation language stays inside its core
- **Type:** Requirement
- **Kind:** Constraint
- **Principle:** Layered
- **Source:** LAYERS.md, SELF_APPLIED.md (E2)

**Acceptance criteria**
- [ ] Every contract is a language-neutral schema.
- [ ] An adapter written in a different language from the core works through the same interface, out of process.
- [ ] The core-language ADR is explicitly separate from any app technology.

### M0-02.R4: The layout keeps core, adapters and roles apart
- **Type:** Requirement
- **Kind:** Constraint
- **Principle:** Layered

**Acceptance criteria**
- [ ] The layout ADR proposes at least `contracts/`, `core/`, `adapters/`, `roles/`, `skills/` and `samples/`, with a dependency rule between them, capability binding for adapters and responsibility binding for roles.
- [ ] The roles format ADR confirms the role manifest and responsibility catalogue formats so the default roles and responsibilities (M3-01) can be written as manifests, and fixes the id naming rules.

### M0-02.R5: The suite and app repository layouts, and how apps inherit, are decided
- **Type:** Requirement
- **Kind:** Constraint
- **Principle:** Layered
- **Source:** SUITE_REPOSITORY.md

**Acceptance criteria**
- [ ] The layout ADR proposes the layout of a suite repository and of an app repository (inside the suite or standalone), separate from Quorfee's own monorepo layout.
- [ ] It defines how an app repository inherits from its suite: a pinned copy carrying the suite version and an integrity hash, one-way, with additions allowed and overrides raised as informers.
- [ ] It defines the repository capability contract (history with attribution, shared access controlled by the owner, proposed changes held apart until gated, full export with history), independent of any version control system.

### M0-02.T1: ADR – Quorfee's own core and CLI implementation language
- **Type:** Task
- **Owning role:** architect
- **Responsibility:** guard-contracts
- **Area:** docs
- **Needs owner approval:** Yes
- **Implements:** M0-02.R1, M0-02.R3

Decided: .NET. Record the reasoning and the distribution approach (for example self-contained binaries per OS and a NuGet tool package), explicitly separate from any app technology, and show how .NET stays inside the core.

### M0-02.T2: ADRs – requirements and model language, and adapter mechanism
- **Type:** Task
- **Owning role:** architect
- **Responsibility:** guard-contracts
- **Area:** docs
- **Needs owner approval:** Yes
- **Implements:** M0-02.R1, M0-02.R2, M0-02.R3

The technology-free requirements and model language; the adapter mechanism (how an adapter consumes requirements and produces code, schema, migrations and deployment; how adapters are versioned and swapped; the out-of-process protocol). Use the M0-05 recommendations.

### M0-02.T3: ADRs – formats, rules, AI provider abstraction and monorepo layout
- **Type:** Task
- **Owning role:** architect
- **Responsibility:** guard-contracts
- **Area:** docs
- **Needs owner approval:** Yes
- **Implements:** M0-02.R1, M0-02.R4, M0-02.R5

Format of profiles, roles, responsibilities, skills, workflows, change records and issues: Markdown for documents people read and write, with a declared structure (for example front matter or field lines) and a schema for every part a machine checks; YAML/JSON plus schema where only machines read. Rules expression (policy-as-code); AI provider abstraction; Quorfee's monorepo layout (M0-02.R4); suite and app repository layouts, inheritance and the repository capability contract (M0-02.R5).

### M0-02.T4: ADR – the two reference technology profiles
- **Type:** Task
- **Owning role:** architect
- **Responsibility:** recommend-adapters
- **Area:** docs
- **Needs owner approval:** Yes
- **Implements:** M0-02.R1

A: .NET and B: TypeScript/React, with their exact frameworks, data access and storage (proposed: A uses ASP.NET Core, Entity Framework Core, a relational database and Blazor; B uses Node.js, React and file-based storage; file-based storage for B is confirmed by the owner).

### M0-02.V1: Review each ADR for options, recommendation and layering
- **Type:** Test
- **Verifies:** M0-02.R1, M0-02.R2, M0-02.R3, M0-02.R4
- **Owning role:** change-controller
- **Responsibility:** keep-change-record
- **Test level:** Inspection

Checklist per ADR: at least two options, trade-offs, a recommendation, status proposed until accepted by pull request. The requirements example contains no technology term. The adapter example shows two adapters, one not written in .NET, running out of process. The layout meets M0-02.R4. The repository ADR names no version control system outside its examples, and the inheritance mechanism needs no live link to the suite.

## M0-03: Repository scaffolding, CI and contribution rules
- **Type:** Feature
- **Milestone:** Iteration 0 – Foundations
- **Labels:** infra, ci
- **Owning role:** release-engineer
- **Layer:** Quorfee project
- **Depends on:** M0-02
- **Context:** OPERATIONAL.md (Deployment and release)

The empty repository layout, as confirmed by M0-02, with CI that keeps it honest from the first commit.

### M0-03.R1: The repository layout's dependency rule is enforced automatically
- **Type:** Requirement
- **Kind:** Constraint
- **Principle:** Layered

**Acceptance criteria**
- [ ] A change fails CI when a path or reference breaks the dependency rule (for example `core/` naming an adapter or role, or an adapter depending on `core/`).

### M0-03.R2: Every change is built, tested and scanned before it merges
- **Type:** Requirement
- **Kind:** Non-functional
- **Principle:** Governed
- **Source:** SECURITY_MANAGEMENT.md, OPERATIONAL.md

**Acceptance criteria**
- [ ] CI builds, tests, scans for secrets and vulnerable dependencies, and runs static security analysis.
- [ ] CI passes on an empty skeleton.

### M0-03.R3: Contributors and agent sessions get the rules where they work
- **Type:** Requirement
- **Kind:** Functional
- **Principle:** Role based

**Acceptance criteria**
- [ ] Contribution guide, issue templates for the four issue types, and a pull request template exist.
- [ ] The pull request template contains the Definition of Done.
- [ ] Agent instruction files point agent sessions to `ETHOS.md` first.

### M0-03.R4: Quorfee's own repository is laid out as its own first suite
- **Type:** Requirement
- **Kind:** Constraint
- **Principle:** Governed
- **Source:** ETHOS.md (Quorfee applied to itself), SUITE_REPOSITORY.md

**Acceptance criteria**
- [ ] Quorfee's own governance files (its Vision, ideas, backlog, change records and decision log) sit where the suite repository layout (M0-02.R5) puts them, beside the monorepo layout (M0-02.R4).
- [ ] Once `quorfee check` can validate a suite repository (M2-07), it passes on Quorfee's own repository, and CI runs it.

### M0-03.T1: Scaffold the layout and the dependency-rule check
- **Type:** Task
- **Owning role:** release-engineer
- **Responsibility:** maintain-pipeline
- **Area:** scripts
- **Implements:** M0-03.R1, M0-03.R4

Add the empty layout confirmed by M0-02, with Quorfee's own governance files laid out as a suite repository, and a CI script that checks paths and references against the dependency table.

### M0-03.T2: Add CI workflows and lint, format and test tooling
- **Type:** Task
- **Owning role:** release-engineer
- **Responsibility:** maintain-pipeline
- **Area:** .github
- **Implements:** M0-03.R2

GitHub Actions for build, test, secret scan, dependency scan and CodeQL.

### M0-03.T3: Add contribution rules and templates
- **Type:** Task
- **Owning role:** release-engineer
- **Responsibility:** maintain-pipeline
- **Area:** .github
- **Implements:** M0-03.R3

`CONTRIBUTING.md`, issue templates for Feature, Requirement, Task and Test, the PR template, `AGENTS.md` and `.github/copilot-instructions.md`.

### M0-03.V1: CI passes on the skeleton and fails on a dependency-rule breach
- **Type:** Test
- **Verifies:** M0-03.R1, M0-03.R2
- **Test level:** Integration

Given the empty skeleton, when CI runs, then it passes. Given a branch where `core/` names an adapter, and another where an adapter references `core/`, when CI runs, then each fails and names the breach.

### M0-03.V2: Review templates and agent instructions
- **Type:** Test
- **Verifies:** M0-03.R3
- **Test level:** Inspection

The PR template contains the Definition of Done. The four issue templates match "Issue structure" in ISSUES.md. Agent instruction files point to `ETHOS.md` first.

### M0-03.V3: Quorfee's own repository follows the suite layout
- **Type:** Test
- **Verifies:** M0-03.R4
- **Test level:** Inspection

Every governance file in Quorfee's own repository sits where the suite repository layout ADR puts it, and nothing in the monorepo layout is moved to make room. Once M2-07 lands, this becomes a CI run of `quorfee check` on the repository.

## M0-04: Licence, embedding model and data-privacy decision
- **Type:** Feature
- **Milestone:** Iteration 0 – Foundations
- **Labels:** legal, architecture, decision, security
- **Owning role:** project-manager
- **Layer:** Quorfee project
- **Depends on:** none
- **Context:** LICENSING_INTENT.md, INFORMED_CHOICE.md, DATA_STORAGE.md, MARKETPLACE_APPS.md, ORGANISATIONS.md

The owner's intent is set out in `LICENSING_INTENT.md`. It is the set of requirements the licensing must meet. There is no licence file yet. AGPL v3 would deliver point 1 (changes must be shared, even for online use), but if any AGPL code ends up inside the apps people build, those apps must be AGPL too. That rules out closed business apps and conflicts with some app store terms, which goes against "an essentially free set of tools that remove technology friction".

**Owner's proposed direction: option (b), MPL 2.0 for the framework and Apache 2.0 for runtime code inside generated apps.** The ADR tests this direction against the five points and confirms it, or shows clearly why it should change. Relicensing is simplest now, while all contributions come from the owner. Settle it before the repository goes public or accepts outside contributions. Flag questions for the owner; do not give legal advice, and recommend a review by an open source lawyer before public release.

**This decision gates Iteration 5** (M4-04, M4-06), the start of building. Defining apps (Iteration 4) does not wait for it, because the licence affects runtime code inside generated apps, not how requirements are written.

### M0-04.R1: Every point of the licensing intent is shown as delivered
- **Type:** Requirement
- **Kind:** Compliance
- **Principle:** Open
- **Source:** LICENSING_INTENT.md

**Acceptance criteria**
- [ ] Each of the five points in `LICENSING_INTENT.md` is shown as delivered, partly delivered (with the gap stated), or delivered by a non-licence tool.
- [ ] Points 3 and 4 are shown as framework behaviour, delivered by M4-03 and M3-04, not by Quorfee's licence.

### M0-04.R2: Generated app code belongs entirely to the app owner
- **Type:** Requirement
- **Kind:** Constraint
- **Principle:** Open
- **Source:** ETHOS.md (Open), LICENSING_INTENT.md

**Acceptance criteria**
- [ ] In every option, generated app code carries no Quorfee licence obligation, consistent with "no lock-in".
- [ ] Closed business apps and store publishing are possible under the recommended option.

### M0-04.R3: The owner can decide with options, trade-offs and open questions in plain English
- **Type:** Requirement
- **Kind:** Functional
- **Principle:** Adaptive
- **Source:** INFORMED_CHOICE.md

**Acceptance criteria**
- [ ] Plain-English summary and a list of open questions for the owner.
- [ ] ADR with options, trade-offs for each owner type (organisation, individual) and store publishing, and a recommendation.
- [ ] Owner has accepted or changed the ADR before Iteration 5 starts, and before the repository is made public.

### M0-04.R4: What a licence can't protect is covered by other tools
- **Type:** Requirement
- **Kind:** Compliance
- **Principle:** Open
- **Source:** LICENSING_INTENT.md (points 1 and 2)

**Acceptance criteria**
- [ ] "The community version can't override the original intent" is covered by a trademark policy for the Quorfee name and a charter built from the ideas documents.
- [ ] "Quorfee is the root of ownership" is covered by contribution terms (a Developer Certificate of Origin sign-off, or a Contributor Licence Agreement if the owner wants to keep the freedom to relicense).
- [ ] Financial contributions are covered by a funding file and a README statement saying they're encouraged and never required.

### M0-04.R5: Owners control storage, AI provider and telemetry
- **Type:** Requirement
- **Kind:** Compliance
- **Principle:** Open
- **Source:** DATA_STORAGE.md, ETHOS.md (Open)

**Acceptance criteria**
- [ ] A privacy statement says owners control storage, AI provider and telemetry.

### M0-04.T1: Write the licensing ADR
- **Type:** Task
- **Owning role:** project-manager
- **Responsibility:** plan-work
- **Area:** docs
- **Needs owner approval:** Yes
- **Implements:** M0-04.R1, M0-04.R2, M0-04.R3

Map each of the five points to how it is delivered, comparing at least:
- (a) **Apache 2.0** for everything: free and commercial forks allowed; a NOTICE file every fork must keep (point 2); patent grant; no warranty or liability (point 5). Contributions back are voluntary.
- (b) **MPL 2.0** for the framework, with **Apache 2.0** for anything embedded in generated apps. Changes to Quorfee's own files must stay open (point 1), but the framework can be combined with closed code, so commercial forks and closed apps are fine.
- (c) **AGPL v3** for the framework, with a permissive licence for anything embedded in generated apps.

Also cover how framework and runtime code are kept apart in the repository so each carries the right licence.

### M0-04.T2: Draft NOTICE, TRADEMARKS.md, contribution terms and a funding file
- **Type:** Task
- **Owning role:** project-manager
- **Responsibility:** plan-work
- **Area:** root
- **Needs owner approval:** Yes
- **Implements:** M0-04.R4

Prepared for the chosen option.

### M0-04.T3: Draft the replacement licence files as a pull request
- **Type:** Task
- **Owning role:** project-manager
- **Responsibility:** plan-work
- **Area:** root
- **Needs owner approval:** Yes
- **Implements:** M0-04.R1

A draft `LICENSE.md` (MPL 2.0) and an Apache 2.0 licence file for the runtime folder, as a pull request for owner approval. Not merged until the ADR is accepted.

### M0-04.T4: Write `docs/PRIVACY.md`
- **Type:** Task
- **Owning role:** privacy-compliance-officer
- **Responsibility:** assess-privacy
- **Area:** docs
- **Needs owner approval:** Yes
- **Implements:** M0-04.R5

### M0-04.V1: Review the ADR and drafts against the licensing intent
- **Type:** Test
- **Verifies:** M0-04.R1, M0-04.R2, M0-04.R3, M0-04.R4, M0-04.R5
- **Owning role:** owner
- **Responsibility:** approve-suite-change
- **Test level:** Inspection

Walk each of the five points to its delivery. Confirm generated code carries no obligation in every option, the drafts exist for the chosen option, the licence pull request is unmerged, and the privacy statement names storage, AI provider and telemetry. Record the owner's acceptance or change before Iteration 5.

## M0-05: Feasibility spike – one set of requirements, two stacks
- **Type:** Feature
- **Milestone:** Iteration 0 – Foundations
- **Labels:** testing, architecture, spike
- **Owning role:** tester
- **Layer:** Quorfee project
- **Depends on:** none
- **Context:** DATA_STORAGE.md, DATA_MANAGEMENT.md, CONSISTENCY.md

Timeboxed to about one week; can run alongside M0-01. Tests the riskiest assumption: can one set of technology-free requirements be turned into working apps on two very different stacks, and changed afterwards, without the requirements ever mentioning technology?

The spike code is **throwaway**. It lives under `spikes/feasibility/`, is not part of the framework, and is not reused in later issues (this is the one exception to "no implementation code before the ADRs"). The findings are what's kept.

### M0-05.R1: One technology-free requirements slice drives two different stacks
- **Type:** Requirement
- **Kind:** Constraint
- **Principle:** Goal focused

**Acceptance criteria**
- [ ] The requirements slice contains no technology terms (manual review, since `quorfee check` doesn't exist yet). Any place where technology seemed unavoidable is listed in the report.
- [ ] Both generated apps run locally, and the same domain tests are run against both, with pass and fail results recorded.

### M0-05.R2: A requirements-only change carries through both stacks with data preserved
- **Type:** Requirement
- **Kind:** Functional
- **Principle:** Adaptive
- **Source:** DATA_MANAGEMENT.md

**Acceptance criteria**
- [ ] The change scenario is completed on both stacks, with no edits to the stack briefs and existing data preserved.

### M0-05.R3: The owner can make a go / adjust / stop decision from the findings
- **Type:** Requirement
- **Kind:** Functional
- **Principle:** Governed
- **Source:** CONSISTENCY.md

**Acceptance criteria**
- [ ] The report covers: test results for each stack; human interventions and their size; what the requirements had to express that wasn't anticipated; where technology tried to leak into requirements; drift between the two generation runs, and how many incidental differences the change scenario produced, with and without the recorded decisions given back; whether file storage met the non-functional need; every limit that needed a choice (what an informer should have said, and who should have decided); whether the requirements format felt like a bottleneck, or pushed either stack down to what both could do; AI cost and elapsed time; recommendations for the requirements language and the adapter mechanism (inputs to M0-02).
- [ ] The report ends with a recommendation of **go / adjust / stop**, and the owner records their decision as a Change before Iteration 1 starts.

### M0-05.T1: Write the requirements slice, domain acceptance tests and two stack briefs
- **Type:** Task
- **Owning role:** business-analyst
- **Responsibility:** capture-requirements
- **Area:** spikes
- **Implements:** M0-05.R1

1. **Requirements slice.** By hand, write a small slice of the business analysis sample as technology-free requirements: Actors, Processes and Requirements; at least one many-to-many relationship (a process involves actors); at least one validation rule; a discussion thread and change history on a Requirement; a list screen and an edit screen described in user terms; one technology-free non-functional need (for example "two people can edit different items at the same time"). Use a simple, ad hoc format. The real language is designed later, in M0-02 and M4-01.
2. **Acceptance tests in domain terms.** Given / when / then style, with nothing specific to either stack.
3. **Two stack briefs**, each a short page: profile A, .NET (ASP.NET Core, Entity Framework Core, SQLite, Blazor), and profile B, TypeScript (Node.js, React, JSON files on disk). The briefs say how to build. They must not add or change any requirement.

### M0-05.T2: Generate both apps and a thin test adapter per stack
- **Type:** Task
- **Owning role:** application-developer
- **Responsibility:** build-app
- **Area:** spikes
- **Implements:** M0-05.R1, M0-05.R2

4. **Generate both apps** with an AI agent, from the requirements plus one brief, with no other guidance. Record every human intervention needed.
5. Write a thin test adapter per stack so the domain tests drive each app's API or UI.
6. **Change scenario.** Add a field and tighten a validation rule in the requirements only. Regenerate both apps and carry existing data across.

### M0-05.T3: Write the spike report
- **Type:** Task
- **Owning role:** architect
- **Responsibility:** recommend-adapters
- **Area:** spikes
- **Needs owner approval:** Yes
- **Implements:** M0-05.R3

`spikes/feasibility/REPORT.md`, covering everything in M0-05.R3, using the results of M0-05.V1 to V3.

### M0-05.V1: Same domain tests against both stacks
- **Type:** Test
- **Verifies:** M0-05.R1
- **Test level:** End-to-end
- **Sample domains:** Business analysis
- **Technology profiles:** Both
- **Runs in CI:** No

Run the domain tests against both apps through their test adapters, before and after the change scenario (re-run as part of M0-05.V2). Record pass and fail per test per stack.

### M0-05.V2: Change scenario and data carry-over on both stacks
- **Type:** Test
- **Verifies:** M0-05.R2
- **Test level:** End-to-end
- **Sample domains:** Business analysis
- **Technology profiles:** Both
- **Runs in CI:** No

Given both apps with data, when the requirements gain a field and a tighter rule and the apps are regenerated, then existing data is preserved, the briefs are unchanged and the tests pass.

### M0-05.V3: Drift check
- **Type:** Test
- **Verifies:** M0-05.R3
- **Test level:** Demonstration
- **Technology profiles:** A (.NET)

Generate one stack twice from the same inputs and compare the results. For the change scenario, sort every difference between the app before and after into intended, consequential or incidental ([CONSISTENCY.md](CONSISTENCY.md)). Then try once more with the first run's decisions written down and given back as input, and compare again.

### M0-05.V4: Requirements slice review and report review
- **Type:** Test
- **Verifies:** M0-05.R1, M0-05.R3
- **Owning role:** business-analyst
- **Responsibility:** keep-requirements-technology-free
- **Test level:** Inspection

Read the slice for technology terms. Check the report covers every item in M0-05.R3 and ends with go / adjust / stop.

---

## M1-01: Define the Quorfee "stack bundle" format
- **Type:** Feature
- **Milestone:** Iteration 1 – "Pull in the stack"
- **Labels:** platform
- **Owning role:** architect
- **Layer:** Contracts
- **Depends on:** M0-02, M0-03
- **Context:** AI_SKILL_BASED.md, EXAMPLES.md

A versioned bundle of agent instruction files, skills, role definitions, workflow definitions, schemas and templates that can be installed into any repository. Each release is also published as a ready-made starter repository (M2-08).

### M1-01.R1: The bundle is specified as a versioned, language-neutral contract
- **Type:** Requirement
- **Kind:** Constraint
- **Principle:** Layered
- **Source:** LAYERS.md

**Acceptance criteria**
- [ ] A bundle spec document and its schema exist.
- [ ] The bundle carries a version and an integrity hash.

### M1-01.R2: Installing, upgrading and rolling back a bundle is safe to repeat
- **Type:** Requirement
- **Kind:** Non-functional
- **Principle:** Adaptive
- **Source:** AI_SKILL_BASED.md

**Acceptance criteria**
- [ ] The bundle installs into a target repository under `.quorfee/`, and installing twice changes nothing.
- [ ] Upgrade and rollback leave a valid installation.

### M1-01.R3: The bundle holds no sample-domain content and no adapters
- **Type:** Requirement
- **Kind:** Constraint
- **Principle:** Minimalistic

**Acceptance criteria**
- [ ] Adapters are installed separately, as the profile selects them.
- [ ] No sample-domain concept appears in the bundle.

### M1-01.T1: Write the bundle spec and schema
- **Type:** Task
- **Owning role:** architect
- **Responsibility:** guard-contracts
- **Area:** contracts
- **Implements:** M1-01.R1, M1-01.R3

### M1-01.T2: Implement bundle install, upgrade and rollback in the core
- **Type:** Task
- **Owning role:** application-developer
- **Responsibility:** build-app
- **Area:** core
- **Implements:** M1-01.R2

### M1-01.V1: Unit tests for install, upgrade and rollback
- **Type:** Test
- **Verifies:** M1-01.R2, M1-01.R1
- **Test level:** Unit

Install into an empty repository, install again (no change), upgrade, roll back. Verify the integrity hash at each step and that a tampered bundle is refused.

### M1-01.V2: Bundle contents check
- **Type:** Test
- **Verifies:** M1-01.R3
- **Test level:** Contract

The bundle validates against its schema, contains no adapter, and a scan finds no sample-domain term from `samples/`.

## M1-02: Command line tool `quorfee` (init, status, upgrade)
- **Type:** Feature
- **Milestone:** Iteration 1 – "Pull in the stack"
- **Labels:** cli
- **Owning role:** application-developer
- **Layer:** Core
- **Depends on:** M1-01
- **Context:** EXAMPLES.md

The command line way in: `quorfee init`, `quorfee status`, `quorfee upgrade`, and `quorfee chat` (stub).

### M1-02.R1: A project can be initialised, inspected and upgraded from the command line on every major desktop OS
- **Type:** Requirement
- **Kind:** Functional
- **Principle:** Open
- **Source:** EXAMPLES.md

**Acceptance criteria**
- [ ] `init`, `status`, `upgrade` and a `chat` stub work on Linux, macOS and Windows.
- [ ] Nobody needs Quorfee's implementation language installed to use the tool.
- [ ] `init` provisions a suite repository through the profile's repository adapter (proposing a free, local option if the owner has no preference), or initialises an app repository from an existing suite; either way it installs the bundle and provides a hook for the profile interview. Until M2-01 lands the hook writes a placeholder profile. Until M2-07 lands, `init` works in an existing repository.

### M1-02.R2: Every command can be automated
- **Type:** Requirement
- **Kind:** Non-functional
- **Principle:** Adaptive
- **Source:** EXAMPLES.md

**Acceptance criteria**
- [ ] `--help` is documented, and non-interactive flags exist for automation.

### M1-02.T1: Implement the `quorfee` CLI commands
- **Type:** Task
- **Owning role:** application-developer
- **Responsibility:** build-app
- **Area:** core
- **Implements:** M1-02.R1, M1-02.R2

### M1-02.T2: Build self-contained binaries per OS in CI
- **Type:** Task
- **Owning role:** release-engineer
- **Responsibility:** maintain-pipeline
- **Area:** .github
- **Implements:** M1-02.R1

### M1-02.V1: Empty folder to a valid suite repository on all three OSs
- **Type:** Test
- **Verifies:** M1-02.R1, M1-02.R2
- **Test level:** Integration

On Linux, macOS and Windows runners without the core's language installed: empty folder → `quorfee init` with non-interactive flags → a suite repository with a valid `.quorfee/`; then `status` and `upgrade` succeed and `--help` lists every flag.

## M1-03: AI-platform adapters (instruction packs)
- **Type:** Feature
- **Milestone:** Iteration 1 – "Pull in the stack"
- **Labels:** platform
- **Owning role:** architect
- **Layer:** Adapters
- **Depends on:** M1-01
- **Context:** README.md, ADAPTERS.md

Native instruction files for at least two AI development platforms (for example GitHub Copilot custom instructions/agents and Claude Code `CLAUDE.md`/skills), each telling the tool "use the Quorfee stack" and pointing to the bundle. The AI platform is a capability like any other.

### M1-03.R1: One prompt configures a repository on at least two AI platforms
- **Type:** Requirement
- **Kind:** Functional
- **Principle:** Open
- **Source:** README.md

**Acceptance criteria**
- [ ] A single prompt "pull in the Quorfee stack" results in a configured repo on both platforms.

### M1-03.R2: Supporting a new AI platform needs only a new adapter
- **Type:** Requirement
- **Kind:** Constraint
- **Principle:** Minimalistic
- **Source:** ADAPTERS.md

**Acceptance criteria**
- [ ] Platform adapters are thin and generated from one source.
- [ ] Adding a new platform requires only a new adapter template.

### M1-03.R3: Every instruction pack starts with the two rules
- **Type:** Requirement
- **Kind:** Constraint
- **Principle:** Goal focused

**Acceptance criteria**
- [ ] Every generated instruction pack starts with: examples are not specifications, and requirements stay free of technology.

### M1-03.T1: Write the single-source instruction pack and two platform adapters
- **Type:** Task
- **Owning role:** application-developer
- **Responsibility:** build-app
- **Area:** adapters
- **Implements:** M1-03.R1, M1-03.R2, M1-03.R3

### M1-03.V1: Documented manual test on both platforms
- **Type:** Test
- **Verifies:** M1-03.R1
- **Test level:** Demonstration

On each platform, in an empty repository, give the single prompt and confirm a configured repository. Record the transcript.

### M1-03.V2: Generated packs start with the two rules, and a third platform needs only a template
- **Type:** Test
- **Verifies:** M1-03.R3, M1-03.R2
- **Test level:** Unit

Generate every pack and assert the first rules. Add a dummy platform template and confirm a pack is generated with no other change.

## M1-04: Chat tool server (bot interface)
- **Type:** Feature
- **Milestone:** Iteration 1 – "Pull in the stack"
- **Labels:** bot
- **Owning role:** application-developer
- **Layer:** Core
- **Depends on:** M1-02
- **Context:** EXAMPLES.md

The same capabilities exposed as a tool server (for example Model Context Protocol) and a simple chat endpoint so any chat client can drive Quorfee. Tools: `profile.get/set`, `project.create`, `requirements.draft`, `change.request`, `status`.

### M1-04.R1: Any chat client can drive Quorfee through published tool schemas
- **Type:** Requirement
- **Kind:** Functional
- **Principle:** Open
- **Source:** EXAMPLES.md, ETHOS.md (The vision)

**Acceptance criteria**
- [ ] Tool schemas are published as language-neutral contracts.

### M1-04.R2: Only authorised callers can use the tools
- **Type:** Requirement
- **Kind:** Non-functional
- **Principle:** Governed
- **Source:** SECURITY_MANAGEMENT.md

**Acceptance criteria**
- [ ] Every call is authenticated.
- [ ] Until roles exist (M3-01) only the owner may call tools, through a single authorisation hook that M3-01 later extends to responsibility checks.

### M1-04.T1: Implement the tool server, chat endpoint and authorisation hook
- **Type:** Task
- **Owning role:** application-developer
- **Responsibility:** build-app
- **Area:** core
- **Implements:** M1-04.R1, M1-04.R2

### M1-04.V1: Tool contract tests
- **Type:** Test
- **Verifies:** M1-04.R1
- **Test level:** Contract

Every tool's request and response validate against its published schema.

### M1-04.V2: Unauthenticated and non-owner calls are refused
- **Type:** Test
- **Verifies:** M1-04.R2
- **Test level:** Integration

An unauthenticated call and a call from someone other than the owner are refused and logged; the owner's call succeeds.

## M1-05: Quick-start documentation and demo script
- **Type:** Feature
- **Milestone:** Iteration 1 – "Pull in the stack"
- **Labels:** docs
- **Owning role:** architect
- **Layer:** Quorfee project
- **Depends on:** M1-03, M1-04
- **Context:** README.md

### M1-05.R1: Anyone can get from an empty repo to a Quorfee-enabled project in five minutes
- **Type:** Requirement
- **Kind:** Non-functional
- **Principle:** Minimalistic
- **Source:** README.md

**Acceptance criteria**
- [ ] A quick start exists for each supported platform.

### M1-05.T1: Write `docs/QUICKSTART.md` and the demo script
- **Type:** Task
- **Owning role:** support-technician
- **Responsibility:** support-users
- **Area:** docs
- **Implements:** M1-05.R1

### M1-05.V1: Follow the quick start from a clean machine
- **Type:** Test
- **Verifies:** M1-05.R1
- **Test level:** Demonstration

On a clean machine, for each platform, follow the steps exactly and time them.

---

## M2-01: Setup interview engine
- **Type:** Feature
- **Milestone:** Iteration 2 – Profiles, adapters, rules and change records
- **Labels:** profile
- **Owning role:** architect
- **Layer:** Suite level
- **Depends on:** M1-02
- **Context:** EXAMPLES.md (Example 1), ORGANISATIONS.md, INDIVIDUALS.md

A data-driven question flow for **suite-level** choices: owner type (organisation / individual) → storage location → form factors → data platform and format → authentication → framework → look and feel → project method → change method.

### M2-01.R1: The interview is defined as data and adapts to earlier answers
- **Type:** Requirement
- **Kind:** Functional
- **Principle:** Adaptive
- **Source:** EXAMPLES.md (Example 1)

**Acceptance criteria**
- [ ] The flow is defined as data (not code) and validated by schema.
- [ ] Questions adapt to earlier answers and can be skipped with defaults.

### M2-01.R2: Individuals are not asked corporate-only questions
- **Type:** Requirement
- **Kind:** Functional
- **Principle:** Governed
- **Source:** INDIVIDUALS.md

**Acceptance criteria**
- [ ] An individual owner never sees a corporate-only question.

### M2-01.R3: Technology answers become adapters, never requirements, and no technology is a default
- **Type:** Requirement
- **Kind:** Constraint
- **Principle:** Goal focused
- **Source:** ADAPTERS.md

**Acceptance criteria**
- [ ] Technology answers are recorded as adapters in the profile and never written into any app's requirements.
- [ ] The interview offers technology options from the adapters that are installed. No technology is hard-coded as the default.

### M2-01.T1: Define the interview flow schema and the default flow
- **Type:** Task
- **Owning role:** architect
- **Responsibility:** guard-contracts
- **Area:** contracts
- **Implements:** M2-01.R1, M2-01.R2

### M2-01.T2: Implement the interview engine and wire it to `quorfee init`
- **Type:** Task
- **Owning role:** application-developer
- **Responsibility:** build-app
- **Area:** core
- **Implements:** M2-01.R1, M2-01.R3

### M2-01.V1: Example 1 transcript and a different-technology variant
- **Type:** Test
- **Verifies:** M2-01.R1, M2-01.R3
- **Test level:** Integration

Reproduce the Example 1 transcript as a test. Run a variant with different technology answers and confirm a different set of adapters through the same flow, with options drawn only from installed adapters.

### M2-01.V2: Individual owner path
- **Type:** Test
- **Verifies:** M2-01.R2
- **Test level:** Integration

Answer "individual" and assert no corporate-only question is asked.

## M2-02: Profile schema and storage
- **Type:** Feature
- **Milestone:** Iteration 2 – Profiles, adapters, rules and change records
- **Labels:** profile
- **Owning role:** architect
- **Layer:** Suite level
- **Depends on:** M2-01, M2-06, M2-07
- **Context:** ORGANISATIONS.md, HI_PROCESS_BASED.md, LIFECYCLE.md

The versioned Profile (organisation, personal), stored in the suite repository. This is the suite-level record. Locked-in choices carry to future apps.

### M2-02.R1: The profile records the owner's suite-level choices, versioned
- **Type:** Requirement
- **Kind:** Functional
- **Principle:** Governed
- **Source:** ORGANISATIONS.md, HI_PROCESS_BASED.md

**Acceptance criteria**
- [ ] Records the owner's **technology profile** (the adapters for repository, app framework, hosting, storage, identity and target platforms) and who holds each gate's responsibility.
- [ ] Schema, validator, and migration between profile versions.
- [ ] Profile diff shown in plain English.

### M2-02.R2: Profile changes are change-controlled, and an adapter change never edits requirements
- **Type:** Requirement
- **Kind:** Constraint
- **Principle:** Layered
- **Source:** LIFECYCLE.md

**Acceptance criteria**
- [ ] Changes create a Change record (M2-06); the profile says whether that change needs approval.
- [ ] Changing an adapter is a suite-level change that marks every affected app for regeneration. It never edits requirements.

### M2-02.R3: New owner types can be added without changing the core
- **Type:** Requirement
- **Kind:** Constraint
- **Principle:** Adaptive

**Acceptance criteria**
- [ ] A new owner type (for example creative, for the games stream) can be added through a versioned contract change, without changing the core.

### M2-02.T1: Write the profile schema and its migrations
- **Type:** Task
- **Owning role:** architect
- **Responsibility:** guard-contracts
- **Area:** contracts
- **Implements:** M2-02.R1, M2-02.R3

### M2-02.T2: Implement profile storage, validation, plain-English diff and change hooks
- **Type:** Task
- **Owning role:** application-developer
- **Responsibility:** build-app
- **Area:** core
- **Implements:** M2-02.R1, M2-02.R2

### M2-02.V1: Profile migration and plain-English diff
- **Type:** Test
- **Verifies:** M2-02.R1
- **Test level:** Unit

A version N profile migrates to N+1 and validates; a diff between two profiles reads in plain English.

### M2-02.V2: Adapter change creates a Change and marks apps, with no requirement edits
- **Type:** Test
- **Verifies:** M2-02.R2
- **Test level:** Integration

Change an adapter in a profile with two apps. Assert a Change record, both apps marked for regeneration, and an empty diff of their requirements files.

### M2-02.V3: Add an owner type by contract change only
- **Type:** Test
- **Verifies:** M2-02.R3
- **Test level:** Contract

Add a test-only owner type through a new contract version and confirm the core accepts it unchanged. (No game-specific type is shipped.)

## M2-03: Document ingestion for rules and requirements
- **Type:** Feature
- **Milestone:** Iteration 2 – Profiles, adapters, rules and change records
- **Labels:** ai
- **Owning role:** business-analyst
- **Layer:** Suite level
- **Depends on:** M2-02
- **Context:** ORGANISATIONS.md, EXAMPLES.md (Example 3)

Accept supporting documents (Word, PDF, Markdown, text, spreadsheets) and extract candidate rules (branding, security policy, naming, process), with a plain-English summary and source references.

### M2-03.R1: Every extracted rule is traceable to its source passage
- **Type:** Requirement
- **Kind:** Functional
- **Principle:** Governed
- **Source:** ORGANISATIONS.md

**Acceptance criteria**
- [ ] Each extracted rule links to its source passage.
- [ ] Contradictions between documents are flagged.

### M2-03.R2: Rules become active only when confirmed by the responsibility the profile names
- **Type:** Requirement
- **Kind:** Constraint
- **Principle:** Governed
- **Source:** ETHOS.md (Governed)

**Acceptance criteria**
- [ ] Extracted rules stay candidates until confirmed by whoever the profile names (by default, the owner).

### M2-03.R3: Documents stay within the owner's chosen boundaries
- **Type:** Requirement
- **Kind:** Compliance
- **Principle:** Open
- **Source:** DATA_STORAGE.md

**Acceptance criteria**
- [ ] Documents are processed locally or by the owner-chosen AI provider only.

### M2-03.T1: Implement document ingestion and rule extraction
- **Type:** Task
- **Owning role:** application-developer
- **Responsibility:** build-app
- **Area:** core
- **Implements:** M2-03.R1, M2-03.R2, M2-03.R3

### M2-03.V1: Extraction with source links and a contradiction
- **Type:** Test
- **Verifies:** M2-03.R1, M2-03.R2
- **Test level:** Integration

Ingest two policy documents that contradict on one point, using the mock AI provider. Every candidate rule links to a passage, the contradiction is flagged, and nothing is active until confirmed.

### M2-03.V2: No document leaves the boundary
- **Type:** Test
- **Verifies:** M2-03.R3
- **Test level:** Integration

With a profile naming one provider, assert no request reaches any other provider.

## M2-04: Machine-checkable rules engine
- **Type:** Feature
- **Milestone:** Iteration 2 – Profiles, adapters, rules and change records
- **Labels:** governance
- **Owning role:** change-controller
- **Layer:** Core
- **Depends on:** M2-02, M2-06
- **Context:** ORGANISATIONS.md, SECURITY_MANAGEMENT.md, LAYERS.md

Confirmed rules in a checkable form (ADR M0-02), and `quorfee check` to evaluate a project or pull request against them.

### M2-04.R1: Confirmed rules can be checked, with readable violations
- **Type:** Requirement
- **Kind:** Functional
- **Principle:** Governed
- **Source:** ORGANISATIONS.md

**Acceptance criteria**
- [ ] Rules cover branding, auth method, data location, allowed frameworks and process gates.
- [ ] Violations are human-readable.

### M2-04.R2: Technology in requirements is flagged, open standards are allowed
- **Type:** Requirement
- **Kind:** Constraint
- **Principle:** Goal focused
- **Source:** ETHOS.md (Goal focused), LAYERS.md

**Acceptance criteria**
- [ ] A built-in rule flags product, vendor and implementation terms (named storage providers, ORMs, column types, frameworks, languages, hosts) in requirements files, with a suggested goal-focused rewording.
- [ ] Open standards and compliance goals (for example OAuth 2.0, WCAG, GDPR) are allowed, from an owner-maintained list.

### M2-04.R3: A breach can be recorded and approved, never hidden
- **Type:** Requirement
- **Kind:** Functional
- **Principle:** Governed
- **Source:** HI_PROCESS_BASED.md, SECURITY_MANAGEMENT.md

**Acceptance criteria**
- [ ] Breaches are logged with who approved them.

### M2-04.T1: Implement the rules representation and `quorfee check`
- **Type:** Task
- **Owning role:** application-developer
- **Responsibility:** build-app
- **Area:** core
- **Implements:** M2-04.R1, M2-04.R3

### M2-04.T2: Write the technology-free rule and the open-standards list
- **Type:** Task
- **Owning role:** business-analyst
- **Responsibility:** keep-requirements-technology-free
- **Area:** contracts
- **Implements:** M2-04.R2

### M2-04.V1: Each rule kind finds its violation
- **Type:** Test
- **Verifies:** M2-04.R1, M2-04.R3
- **Test level:** Integration

For each rule kind, a fixture project with one violation fails with a readable message; recording an approved breach passes and logs the approver.

### M2-04.V2: Technology terms flagged, open standards allowed
- **Type:** Test
- **Verifies:** M2-04.R2
- **Test level:** Unit
- **Sample domains:** Both

"Store members in SQL Server" is flagged with a suggested rewording; "sign-in must be OAuth 2.0 compliant" passes. Both sample requirement sets pass once written (M4-07).

## M2-05: Theme definition from branding
- **Type:** Feature
- **Milestone:** Iteration 2 – Profiles, adapters, rules and change records
- **Labels:** ui
- **Owning role:** ux-designer
- **Layer:** Suite level
- **Depends on:** M2-02
- **Context:** USER_INTERFACE.md

Convert a branding description or guide into a design-token file (colours, type, radius, effects such as "frosted glass").

### M2-05.R1: Branding becomes a validated, previewable set of design tokens
- **Type:** Requirement
- **Kind:** Functional
- **Principle:** Adaptive
- **Source:** USER_INTERFACE.md

**Acceptance criteria**
- [ ] Tokens are validated against a schema and previewable as a static page.

### M2-05.T1: Write the token schema and the branding-to-tokens step
- **Type:** Task
- **Owning role:** ux-designer
- **Responsibility:** design-user-experience
- **Area:** contracts
- **Implements:** M2-05.R1

### M2-05.V1: Branding description to valid tokens and preview
- **Type:** Test
- **Verifies:** M2-05.R1
- **Test level:** Integration

A branding description produces tokens that validate and render on the preview page.

## M2-06: Minimal change record and decision log
- **Type:** Feature
- **Milestone:** Iteration 2 – Profiles, adapters, rules and change records
- **Labels:** governance
- **Owning role:** change-controller
- **Layer:** Core
- **Depends on:** M1-01, M1-04
- **Context:** HI_PROCESS_BASED.md, ORGANISATIONS.md, MANAGERIAL.md, LIFECYCLE.md, CONSISTENCY.md

The Change entity (what, why, who requested, who approved, status) and an append-only, tamper-evident decision log, kept as plain text in the suite or app repository it governs. Used from now on for profiles, rules, processes, roles and skills; later used by role challenges (M3-05), the app audit log (M4-04) and full change control (M7-01).

### M2-06.R1: Every change to a profile or rule is recorded
- **Type:** Requirement
- **Kind:** Functional
- **Principle:** Governed
- **Source:** HI_PROCESS_BASED.md, ETHOS.md (Governed)

**Acceptance criteria**
- [ ] Changing a profile or rule creates a Change record and a log entry.
- [ ] The log is queryable from the CLI and chat.

### M2-06.R2: The decision log is tamper-evident
- **Type:** Requirement
- **Kind:** Non-functional
- **Principle:** Governed
- **Source:** SECURITY_MANAGEMENT.md

**Acceptance criteria**
- [ ] Log entries can't be edited or removed without detection.

### M2-06.R3: Each app has a memory of build decisions, kept apart from governance decisions
- **Type:** Requirement
- **Kind:** Functional
- **Principle:** Layered
- **Source:** CONSISTENCY.md

**Acceptance criteria**
- [ ] The app memory format is defined: plain text in the app repository, recording decisions made during build that the requirements don't cover.
- [ ] It is kept separate from the decision log, which records governance decisions.

### M2-06.T1: Write the Change, decision log and app memory schemas
- **Type:** Task
- **Owning role:** architect
- **Responsibility:** guard-contracts
- **Area:** contracts
- **Implements:** M2-06.R1, M2-06.R3

### M2-06.T2: Implement the change record and tamper-evident log, with CLI and chat queries
- **Type:** Task
- **Owning role:** application-developer
- **Responsibility:** build-app
- **Area:** core
- **Implements:** M2-06.R1, M2-06.R2

### M2-06.V1: Profile change creates a record and a queryable entry
- **Type:** Test
- **Verifies:** M2-06.R1
- **Test level:** Integration

Change a profile and a rule; query the log from the CLI and from chat and find both.

### M2-06.V2: Tampering is detected
- **Type:** Test
- **Verifies:** M2-06.R2
- **Test level:** Unit

Edit one entry and delete another; verification reports both.

### M2-06.V3: App memory format review
- **Type:** Test
- **Verifies:** M2-06.R3
- **Owning role:** architect
- **Responsibility:** guard-contracts
- **Test level:** Inspection

The format is plain text, lives in the app repository, holds nothing already in requirements, theme or adapters, and is not part of the decision log.

## M2-07: Suite repository and app inheritance
- **Type:** Feature
- **Milestone:** Iteration 2 – Profiles, adapters, rules and change records
- **Labels:** platform, suite
- **Owning role:** architect
- **Layer:** Suite level
- **Depends on:** M1-02, M2-06
- **Context:** SUITE_REPOSITORY.md, LAYERS.md, CONSISTENCY.md, ADAPTERS.md

A suite lives in a suite repository, and each app lives in it or in an app repository that inherits the suite's files. The repository is a capability met by an adapter.

### M2-07.R1: The repository is a capability chosen through an adapter
- **Type:** Requirement
- **Kind:** Constraint
- **Principle:** Minimalistic
- **Source:** SUITE_REPOSITORY.md, ADAPTERS.md

**Acceptance criteria**
- [ ] The repository capability contract (M0-02.R5) is written as a language-neutral schema under `contracts/capabilities/`.
- [ ] The core binds to the capability, never to a version control system or hosting service.
- [ ] Hosting-service features (issue tracking, review, protected branches, permissions) are separate, optional capabilities. A suite works with none of them.
- [ ] Where a repository adapter can't meet a gate or need, it raises an informer instead of weakening it.

### M2-07.R2: A suite repository can be provisioned with nothing to buy
- **Type:** Requirement
- **Kind:** Functional
- **Principle:** Open
- **Source:** SUITE_REPOSITORY.md, INFORMED_CHOICE.md

**Acceptance criteria**
- [ ] `quorfee init` provisions a suite repository holding the profile, rules, roles, skills and decision log.
- [ ] With no owner preference, the proposed repository adapter is free and runs on the owner's own machine. Hosted or paid options are offered as informed choices.
- [ ] The suite repository is provisioned before the profile is written, using the owner's stated preference or, with none, the free, local adapter. Choosing another repository adapter in the interview later is a suite-level Change that moves the whole history.
- [ ] The owner can export the whole repository, history included, at any time.

### M2-07.R3: An app repository inherits a pinned copy and stands alone
- **Type:** Requirement
- **Kind:** Constraint
- **Principle:** Layered
- **Source:** SUITE_REPOSITORY.md, LAYERS.md

**Acceptance criteria**
- [ ] An app can be created inside the suite repository or as a standalone app repository, and can be moved out later with its history.
- [ ] A standalone app repository holds a pinned copy of what it inherits, with the suite version and an integrity hash, and validates with the suite unreachable.
- [ ] Inheritance is one-way. An app may add rules, roles or skills. An app file that contradicts an inherited one fails `quorfee check` and raises an informer.

### M2-07.R4: Suite changes reach apps through each app's own gate
- **Type:** Requirement
- **Kind:** Functional
- **Principle:** Governed
- **Source:** SUITE_REPOSITORY.md, LIFECYCLE.md

**Acceptance criteria**
- [ ] A new suite version is offered to each app repository as a Change, through the app's gate.
- [ ] `quorfee status` shows the suite version each app is on, and what an update would change, in plain English.
- [ ] Until M3-10 lands, the app's gate is the owner's approval, recorded in the app's Change record.

### M2-07.R5: Secrets and live data never enter a repository
- **Type:** Requirement
- **Kind:** Constraint
- **Principle:** Governed
- **Source:** SUITE_REPOSITORY.md, SECURITY_MANAGEMENT.md, DATA_STORAGE.md

**Acceptance criteria**
- [ ] `quorfee check` fails when a suite or app repository contains a secret or the owner's live data.
- [ ] Secrets are referenced only through the owner's secret store.

### M2-07.T1: Write the repository capability and inheritance schemas
- **Type:** Task
- **Owning role:** architect
- **Responsibility:** guard-contracts
- **Area:** contracts
- **Implements:** M2-07.R1, M2-07.R3

### M2-07.T2: Implement provisioning, inheritance, update offers and checks in the core
- **Type:** Task
- **Owning role:** application-developer
- **Responsibility:** build-app
- **Area:** core
- **Implements:** M2-07.R2, M2-07.R3, M2-07.R4, M2-07.R5

### M2-07.T3: Write the reference repository adapter, wrapping a distributed version control system
- **Type:** Task
- **Owning role:** application-developer
- **Responsibility:** build-app
- **Area:** adapters
- **Implements:** M2-07.R1, M2-07.R2

Wraps existing tooling (proposed: git). It is a proof, not a default. It runs out of process, like every adapter.

### M2-07.V1: Swap the repository adapter with no other change
- **Type:** Test
- **Verifies:** M2-07.R1
- **Test level:** Contract

The capability contract tests pass on the reference adapter and on a test-only second adapter (for example a plain folder with an append-only change log). Moving a suite from one to the other keeps its history and changes no profile entry other than the adapter.

### M2-07.V2: Empty folder to suite repository, then export
- **Type:** Test
- **Verifies:** M2-07.R2
- **Test level:** Integration

With no preference given, `quorfee init` proposes a free, local adapter and provisions a suite repository. Export it and confirm that the full history is present.

### M2-07.V3: A standalone app inherits, stands alone and takes updates through its gate
- **Type:** Test
- **Verifies:** M2-07.R3, M2-07.R4
- **Test level:** Integration
- **Sample domains:** Both

Create one sample app inside the suite and one standalone. Make the suite unreachable and confirm that the standalone app validates. Add an app-level rule (accepted) and a contradicting override (fails check, informer raised). Publish a new suite version and confirm that it waits for each app's gate, and that `status` shows both apps' versions.

### M2-07.V4: Secrets and live data are refused
- **Type:** Test
- **Verifies:** M2-07.R5
- **Test level:** Integration

Add a credential and a sample data export to a suite repository and to an app repository. `quorfee check` fails on each and names the file.

## M2-08: Starting points: the starter repository and pinned technology
- **Type:** Feature
- **Milestone:** Iteration 2 – Profiles, adapters, rules and change records
- **Labels:** platform, suite
- **Owning role:** architect
- **Layer:** Suite level
- **Depends on:** M1-01, M1-02, M2-02, M2-07
- **Context:** SUITE_REPOSITORY.md, ADAPTERS.md, LAYERS.md, LICENSING_INTENT.md

A team can start from a ready-made starter repository instead of running `quorfee init`, with the same result. Once the owner has chosen adapters, the suite pins them and the libraries they bring, and every app inherits the pins.

### M2-08.R1: The starter repository is the bundle, already installed, never a second source
- **Type:** Requirement
- **Kind:** Constraint
- **Principle:** Minimalistic
- **Source:** SUITE_REPOSITORY.md

**Acceptance criteria**
- [ ] A starter is generated from each bundle release by the same steps as a non-interactive `quorfee init` with no answers given.
- [ ] It carries the bundle version and integrity hash, and `quorfee status` and `quorfee upgrade` work on it as on a fresh `init`.
- [ ] It holds no adapter, technology library, profile answer or sample-domain content.
- [ ] On first use it starts the profile interview (M2-01).

### M2-08.R2: The starter can be had with nothing to buy, and no hosting service is assumed
- **Type:** Requirement
- **Kind:** Functional
- **Principle:** Open
- **Source:** SUITE_REPOSITORY.md, INFORMED_CHOICE.md

**Acceptance criteria**
- [ ] Each repository adapter declares whether, and in what form, it can offer the starter.
- [ ] At least one form needs nothing to buy and works offline.
- [ ] A hosting service's template feature, where used, is offered through that service's adapter and is never the only way.

### M2-08.R3: A suite pins its adapters and their libraries, and its apps inherit the pins
- **Type:** Requirement
- **Kind:** Functional
- **Principle:** Governed
- **Source:** SUITE_REPOSITORY.md, ADAPTERS.md

**Acceptance criteria**
- [ ] The profile records each selected adapter with its version and integrity hash, and each library that adapter brings into an app with its version and licence.
- [ ] An app inherits the pins through its pinned copy of the suite (M2-07.R3).
- [ ] An app may add an adapter. Changing an inherited pin fails `quorfee check` and raises an informer, unless it comes through a suite-level Change.
- [ ] `quorfee status` lists the pins and shows which apps are behind the suite's pins.

### M2-08.T1: Write the starter specification and the pin schema
- **Type:** Task
- **Owning role:** architect
- **Responsibility:** guard-contracts
- **Area:** contracts
- **Needs owner approval:** Yes
- **Implements:** M2-08.R1, M2-08.R3

Includes the owner's choice on where an app's libraries come from at build time (see the informer in Change 0002).

### M2-08.T2: Generate and publish the starter with each bundle release
- **Type:** Task
- **Owning role:** release-engineer
- **Responsibility:** maintain-pipeline
- **Area:** .github
- **Implements:** M2-08.R1, M2-08.R2

### M2-08.T3: Implement pin recording, inheritance and status in the core
- **Type:** Task
- **Owning role:** application-developer
- **Responsibility:** build-app
- **Area:** core
- **Implements:** M2-08.R3

### M2-08.T4: Declare starter forms in the reference repository adapter
- **Type:** Task
- **Owning role:** application-developer
- **Responsibility:** build-app
- **Area:** adapters
- **Implements:** M2-08.R2

Offers at least the offline form. A hosting service's template feature, if offered, is an addition.

### M2-08.V1: The starter and a fresh `init` give the same suite
- **Type:** Test
- **Verifies:** M2-08.R1, M2-08.R2
- **Test level:** Integration

Run a non-interactive `quorfee init` in an empty folder. Separately, unpack the offline starter for the same bundle release. Apart from ids and timestamps, `.quorfee/` is the same in both. `quorfee status` and `quorfee upgrade` succeed on both, and a tampered starter is refused.

### M2-08.V2: The starter holds no technology
- **Type:** Test
- **Verifies:** M2-08.R1
- **Test level:** Contract

The starter validates against its schema, contains no adapter and no technology library, has an empty profile, and a scan finds no sample-domain term from `samples/`.

### M2-08.V3: Apps inherit the pins, and an override is refused
- **Type:** Test
- **Verifies:** M2-08.R3
- **Test level:** Integration
- **Sample domains:** Both

In a suite with one adapter pinned, create one app inside the suite and one standalone. Both show the pin in `quorfee status`. Adding a second adapter in one app is accepted. Changing the inherited pin in an app fails `quorfee check` and raises an informer. A new pin made through a suite-level Change is offered to both apps through their gates, and `status` shows each app behind until it accepts.

---

## M3-01: Role definition model and registry
- **Type:** Feature
- **Milestone:** Iteration 3 – The AI team
- **Labels:** roles
- **Owning role:** architect
- **Layer:** Roles
- **Depends on:** M1-01
- **Context:** AI_ROLE_BASED.md, MANAGERIAL.md, SUPPORTIVE.md, OPERATIONAL.md

Roles as data: name, responsibilities, permitted actions, inputs/outputs, who may challenge it. Ship a default set, grouped as Managerial, Supportive and Operational: Product Owner, Project Manager, Architect, Change Controller; Business Analyst, Security Officer, Privacy and Compliance Officer, Tester, Support Technician; UX Designer, Database Developer, ORM Developer, Application Developer, Database Administrator, Data Analyst, Release Engineer.

### M3-01.R1: The default roles and responsibilities ship as data
- **Type:** Requirement
- **Kind:** Functional
- **Principle:** Role based

**Acceptance criteria**
- [ ] A default responsibility catalogue, including its incompatible pairs, is shipped in `contracts/responsibilities/`. It covers every responsibility id used in this backlog.
- [ ] Every default role is a manifest grouping those responsibilities and referencing process skills by id.
- [ ] Custom roles can be added, and roles can be split, merged or renamed by editing manifests, with no change to the core or any workflow.

### M3-01.R2: Separation of duties is kept unless the owner records an informed choice
- **Type:** Requirement
- **Kind:** Constraint
- **Principle:** Governed
- **Source:** INFORMED_CHOICE.md

**Acceptance criteria**
- [ ] Holding an incompatible pair in one role, or with one actor, is rejected unless recorded as an informed choice.
- [ ] A role change that leaves a responsibility with no role, or a profile naming a role that no longer exists, is rejected or raised by an informer.

### M3-01.R3: The owner decides who fills each role, human or AI
- **Type:** Requirement
- **Kind:** Functional
- **Principle:** Role based
- **Source:** AI_ROLE_BASED.md, HI_RESPONSIBILITY_BASED.md

**Acceptance criteria**
- [ ] A profile can map the owner's own job titles and people onto roles.
- [ ] Any role can be assigned to an AI model/provider or a human.

### M3-01.R4: Role definitions are change-controlled and govern access
- **Type:** Requirement
- **Kind:** Constraint
- **Principle:** Governed
- **Source:** ETHOS.md (Governed)

**Acceptance criteria**
- [ ] Role definitions are change-controlled through M2-06.
- [ ] The M1-04 authorisation hook now checks that the caller's role holds the responsibility the tool needs.

### M3-01.T1: Write the role manifest and responsibility catalogue contracts
- **Type:** Task
- **Owning role:** architect
- **Responsibility:** guard-contracts
- **Area:** contracts
- **Implements:** M3-01.R1, M3-01.R2

Formats as confirmed in the M0-02 roles ADR.

### M3-01.T2: Write the default responsibility catalogue
- **Type:** Task
- **Owning role:** architect
- **Responsibility:** guard-contracts
- **Area:** contracts
- **Implements:** M3-01.R1

The default responsibility catalogue in `contracts/responsibilities/`, covering every responsibility id used in this backlog and its incompatible pairs (at least testing against building).

### M3-01.T4: Write the default role manifests
- **Type:** Task
- **Owning role:** architect
- **Responsibility:** guard-contracts
- **Area:** roles
- **Implements:** M3-01.R1

One `roles/<role-id>/role.yaml` per default role listed in the Feature, holding the responsibilities this backlog gives it, all taken from the catalogue written in M3-01.T2.

### M3-01.T3: Implement the role registry, profile mapping, separation-of-duties checks and authorisation
- **Type:** Task
- **Owning role:** application-developer
- **Responsibility:** build-app
- **Area:** core
- **Implements:** M3-01.R2, M3-01.R3, M3-01.R4

### M3-01.V1: Catalogue round trip
- **Type:** Test
- **Verifies:** M3-01.R1
- **Test level:** Contract

Every responsibility id used in this backlog is in `contracts/responsibilities/`, with its incompatible pairs; every default role manifest validates and holds only catalogued responsibilities. Add, split, merge and rename a role and confirm no core or workflow file changes.

### M3-01.V2: Separation-of-duties and orphan checks
- **Type:** Test
- **Verifies:** M3-01.R2
- **Test level:** Unit

Merging `build-app` and `verify-app` into one role is rejected; the same with a recorded informed choice is accepted and logged. Removing the only role holding a responsibility is rejected. A profile naming a removed role is rejected.

### M3-01.V3: Profile mapping, assignment and authorisation
- **Type:** Test
- **Verifies:** M3-01.R3, M3-01.R4
- **Test level:** Integration

Map a job title and a person to a role, assign another role to a mock AI provider, change a role through M2-06, and confirm a tool call is refused for a caller whose role lacks the responsibility.

## M3-02: Skill packs
- **Type:** Feature
- **Milestone:** Iteration 3 – The AI team
- **Labels:** skills
- **Owning role:** architect
- **Layer:** Roles
- **Depends on:** M3-01
- **Context:** AI_SKILL_BASED.md, HI_TRAINING_BASED.md

Skill format and initial packs, in two kinds. **Process skills**: ITIL change, PRINCE project, BPMN analysis, secure coding, in the shared `skills/` area. **Technology skills**: for example .NET development and React development, shipped with their adapter. These are examples of the format, not a commitment to those technologies.

### M3-02.R1: Skills are enabling guidance, loaded by profile
- **Type:** Requirement
- **Kind:** Functional
- **Principle:** Role based
- **Source:** AI_SKILL_BASED.md

**Acceptance criteria**
- [ ] Skills are enabling guidance (what to do), not long prohibition lists.
- [ ] A role can load and unload skills by profile.
- [ ] Human training records map to the same skill names but are tracked separately.

### M3-02.R2: Technology skills never reach requirements
- **Type:** Requirement
- **Kind:** Constraint
- **Principle:** Layered
- **Source:** LAYERS.md

**Acceptance criteria**
- [ ] Technology skills are loaded only when an adapter in the profile calls for them.
- [ ] Technology skills are only active in the adapter and generation steps, never while requirements are being drafted.

### M3-02.T1: Write the skill manifest contract and the initial packs
- **Type:** Task
- **Owning role:** architect
- **Responsibility:** guard-contracts
- **Area:** skills
- **Implements:** M3-02.R1, M3-02.R2

### M3-02.T2: Implement skill loading by profile and by step
- **Type:** Task
- **Owning role:** application-developer
- **Responsibility:** build-app
- **Area:** core
- **Implements:** M3-02.R1, M3-02.R2

### M3-02.V1: Skill loading by profile and step
- **Type:** Test
- **Verifies:** M3-02.R1, M3-02.R2
- **Test level:** Integration

Load and unload a process skill by profile. With a technology adapter in the profile, its skill is active during generation and absent during requirements drafting; without the adapter it never loads.

### M3-02.V2: Skill content review
- **Type:** Test
- **Verifies:** M3-02.R1
- **Owning role:** business-analyst
- **Responsibility:** keep-requirements-technology-free
- **Test level:** Inspection

Each pack reads as enabling guidance, not a prohibition list.

## M3-03: Workflow and gate engine for the development process
- **Type:** Feature
- **Milestone:** Iteration 3 – The AI team
- **Labels:** workflow
- **Owning role:** architect
- **Layer:** Core
- **Depends on:** M3-01, M2-06
- **Context:** AI_WORKFLOW_BASED.md, HI_PROCESS_BASED.md, LIFECYCLE.md

Iterative workflow patterns with gates (for example requirements approved, security approved, tests passed) following the Lifecycle stages. The process itself is change-controlled through M2-06.

### M3-03.R1: Workflow patterns are data, selectable by profile
- **Type:** Requirement
- **Kind:** Functional
- **Principle:** Adaptive
- **Source:** AI_WORKFLOW_BASED.md

**Acceptance criteria**
- [ ] At least two patterns shipped (corporate and lightweight), and a further pattern can be added as data without changing the engine.

### M3-03.R2: Gates name responsibilities, and the profile decides who holds them
- **Type:** Requirement
- **Kind:** Constraint
- **Principle:** Governed
- **Source:** ETHOS.md (Governed)

**Acceptance criteria**
- [ ] Every gate names a responsibility, never a role name.
- [ ] A gate can be satisfied by an AI role or a human holding the responsibility, as the profile sets.

### M3-03.R3: Work goes to whoever is best suited to it
- **Type:** Requirement
- **Kind:** Functional
- **Principle:** Role based
- **Source:** OPERATIONAL.md, AI_WORKFLOW_BASED.md

**Acceptance criteria**
- [ ] Task-type routing to human or AI is configurable per pattern (for example UI design to a human, change documentation to AI).

### M3-03.T1: Write the workflow contract and the corporate and lightweight patterns
- **Type:** Task
- **Owning role:** architect
- **Responsibility:** guard-contracts
- **Area:** contracts
- **Implements:** M3-03.R1, M3-03.R2

### M3-03.T2: Implement the workflow and gate engine
- **Type:** Task
- **Owning role:** application-developer
- **Responsibility:** build-app
- **Area:** core
- **Implements:** M3-03.R1, M3-03.R2, M3-03.R3

### M3-03.V1: Patterns, a third pattern as data, and routing
- **Type:** Test
- **Verifies:** M3-03.R1, M3-03.R3
- **Test level:** Integration

Run both shipped patterns. Add a third pattern as data only and run it. Route UI design to a human and change documentation to AI in one pattern.

### M3-03.V2: Gates bind to responsibilities
- **Type:** Test
- **Verifies:** M3-03.R2
- **Test level:** Integration

A lint finds no role name in any workflow file. Rename a role and confirm every gate still resolves. The same gate is satisfied once by an AI role and once by a human, as two profiles set.

## M3-04: AI provider abstraction
- **Type:** Feature
- **Milestone:** Iteration 3 – The AI team
- **Labels:** ai
- **Owning role:** architect
- **Layer:** Adapters
- **Depends on:** M3-01, M3-09
- **Context:** AI_ROLE_BASED.md, DATA_STORAGE.md, LICENSING_INTENT.md

A pluggable model/provider interface so each role may use a different model, including local models.

### M3-04.R1: Each role can use any model, including local ones
- **Type:** Requirement
- **Kind:** Functional
- **Principle:** Open
- **Source:** AI_ROLE_BASED.md

**Acceptance criteria**
- [ ] Two providers implemented, plus a mock for tests.
- [ ] Roles on either side of an incompatible pair can be put on different models or providers, as an option.

### M3-04.R2: Prompts, data and keys stay within the owner's choices
- **Type:** Requirement
- **Kind:** Compliance
- **Principle:** Open
- **Source:** DATA_STORAGE.md, SECURITY_MANAGEMENT.md

**Acceptance criteria**
- [ ] No prompts or data are sent to providers not named in the profile.
- [ ] Keys are read from owner-controlled secret stores only.

### M3-04.R3: Providers' terms are respected
- **Type:** Requirement
- **Kind:** Compliance
- **Principle:** Open
- **Source:** LICENSING_INTENT.md (point 4)

**Acceptance criteria**
- [ ] Each provider adapter links the provider's terms and usage policies.
- [ ] Where a planned use of a model may conflict with them, an informer (M3-09) is raised before the use.

### M3-04.T1: Write the AI provider capability contract and two provider adapters plus a mock
- **Type:** Task
- **Owning role:** application-developer
- **Responsibility:** build-app
- **Area:** adapters
- **Implements:** M3-04.R1, M3-04.R2, M3-04.R3

### M3-04.V1: Per-role models and the mock provider
- **Type:** Test
- **Verifies:** M3-04.R1
- **Test level:** Integration

Two roles on two providers, and the mock, each complete a task.

### M3-04.V2: No unnamed provider, no stray keys, terms informer
- **Type:** Test
- **Verifies:** M3-04.R2, M3-04.R3
- **Test level:** Integration

With one provider named, assert no traffic to another and no key read outside the secret store. A planned use flagged as conflicting with a provider's terms raises an informer before any call.

## M3-05: Role challenge mechanism
- **Type:** Feature
- **Milestone:** Iteration 3 – The AI team
- **Labels:** governance
- **Owning role:** change-controller
- **Layer:** Roles
- **Depends on:** M3-03, M2-06
- **Context:** AI_ROLE_BASED.md, SECURITY_MANAGEMENT.md, HI_RESPONSIBILITY_BASED.md

Roles can raise a structured challenge when another actor, AI or human, oversteps or behaves riskily. Resolution goes to the designated arbiter (role or human).

### M3-05.R1: Any actor, human or AI, can be challenged, and the gate waits for resolution
- **Type:** Requirement
- **Kind:** Functional
- **Principle:** Role based
- **Source:** AI_ROLE_BASED.md, HI_RESPONSIBILITY_BASED.md

**Acceptance criteria**
- [ ] A challenge blocks the affected gate until the arbiter resolves it.
- [ ] Human actors acting outside their role are challenged the same way as AI.
- [ ] All challenges are recorded in the decision log.

### M3-05.T1: Implement structured challenges in the workflow engine
- **Type:** Task
- **Owning role:** application-developer
- **Responsibility:** build-app
- **Area:** core
- **Implements:** M3-05.R1

### M3-05.V1: Security Officer challenges a UX change that weakens auth
- **Type:** Test
- **Verifies:** M3-05.R1
- **Test level:** Integration

The role holding `review-security` challenges a UX change that weakens authentication; the gate blocks until resolved, and the challenge is in the log.

### M3-05.V2: A human outside their role is challenged
- **Type:** Test
- **Verifies:** M3-05.R1
- **Test level:** Integration

A human actor acts outside their role and is challenged the same way.

## M3-06: Human responsibility mapping
- **Type:** Feature
- **Milestone:** Iteration 3 – The AI team
- **Labels:** governance
- **Owning role:** change-controller
- **Layer:** Roles
- **Depends on:** M3-01, M1-04
- **Context:** HI_RESPONSIBILITY_BASED.md, HI_TRAINING_BASED.md

A responsibility register ("I am responsible for / you are responsible for") covering humans and AI, built on the responsibility catalogue.

### M3-06.R1: Everyone can see who is responsible for what, and vague responsibility is flagged
- **Type:** Requirement
- **Kind:** Functional
- **Principle:** Role based
- **Source:** HI_RESPONSIBILITY_BASED.md

**Acceptance criteria**
- [ ] The register is queryable from the CLI and chat.
- [ ] Vague or overly restrictive responsibility produces a warning, not a block.

### M3-06.T1: Implement the responsibility register and its queries
- **Type:** Task
- **Owning role:** application-developer
- **Responsibility:** build-app
- **Area:** core
- **Implements:** M3-06.R1

### M3-06.V1: Query the register and get a warning
- **Type:** Test
- **Verifies:** M3-06.R1
- **Test level:** Integration

Query from the CLI and chat. A profile with an unassigned or over-restricted responsibility warns but still runs.

## M3-07: Architect role, ethics and strategy guidance
- **Type:** Feature
- **Milestone:** Iteration 3 – The AI team
- **Labels:** governance
- **Owning role:** architect
- **Layer:** Suite level
- **Depends on:** M3-01, M3-03
- **Context:** MANAGERIAL.md, README.md

The architecture approval gate (`approve-app-design`, held by the Architect by default): each app's design is approved against the profile and ADRs. Plus owner-approved guidance for high-level branding, ethics and strategy that every role loads.

### M3-07.R1: Each app's design is approved against the profile and decisions
- **Type:** Requirement
- **Kind:** Functional
- **Principle:** Governed
- **Source:** MANAGERIAL.md

**Acceptance criteria**
- [ ] Architecture approval (`approve-app-design`) is a gate in the corporate and lightweight patterns, collapsible for individuals.

### M3-07.R2: Ethics and strategy guidance is change-controlled and used in challenges
- **Type:** Requirement
- **Kind:** Functional
- **Principle:** Governed
- **Source:** MANAGERIAL.md, README.md

**Acceptance criteria**
- [ ] Every role loads the guidance.
- [ ] The guidance is change-controlled, and cited when a challenge (M3-05) uses it.

### M3-07.T1: Add the architecture approval gate and the guidance documents
- **Type:** Task
- **Owning role:** architect
- **Responsibility:** approve-app-design
- **Area:** contracts
- **Implements:** M3-07.R1, M3-07.R2

### M3-07.V1: Architecture gate in both patterns, collapsed for an individual
- **Type:** Test
- **Verifies:** M3-07.R1
- **Test level:** Integration

The gate blocks in the corporate pattern until approved, and collapses to a quick confirmation for an individual profile.

### M3-07.V2: A challenge cites the guidance
- **Type:** Test
- **Verifies:** M3-07.R2
- **Test level:** Integration

Change the guidance through M2-06, then raise a challenge against conflicting work and confirm it cites the guidance version.

## M3-08: Cost tracking and budgets
- **Type:** Feature
- **Milestone:** Iteration 3 – The AI team
- **Labels:** cost
- **Owning role:** project-manager
- **Layer:** Core
- **Depends on:** M3-04, M3-09
- **Context:** README.md, MANAGERIAL.md

AI usage cost per project, role and task through the provider abstraction; hosting cost estimates where known. Budgets per project/role, cost estimates before building, and cost reports used by every later iteration's demo. Alongside cost, the Project Manager reports where the work stands (`report-progress`).

### M3-08.R1: Every workflow run reports its cost
- **Type:** Requirement
- **Kind:** Functional
- **Principle:** Minimalistic
- **Source:** README.md

**Acceptance criteria**
- [ ] Each workflow run produces a cost report, per project, role and task.
- [ ] A cost estimate is given before building.

### M3-08.R2: A budget is never exceeded without an informed choice
- **Type:** Requirement
- **Kind:** Constraint
- **Principle:** Adaptive
- **Source:** INFORMED_CHOICE.md

**Acceptance criteria**
- [ ] When the budget would be exceeded, an informer (M3-09) sets out the options (reduce scope, use a cheaper model, raise the budget) and whoever the profile names decides.

### M3-08.R3: The team and owner can always see where the work stands
- **Type:** Requirement
- **Kind:** Functional
- **Principle:** Role based

**Acceptance criteria**
- [ ] A progress report shows, per project, the planned tasks and which are done, in progress or waiting, against the plan.
- [ ] Anything holding the work up is named: a gate waiting for its holder, an open informer or an open challenge, and who it is waiting on.
- [ ] Progress is shown in plain English with the cost so far, and is queryable from the CLI and chat.
- [ ] For an individual profile, it is a short summary rather than a formal report.

### M3-08.T1: Implement cost measurement, budgets, estimates and reports
- **Type:** Task
- **Owning role:** application-developer
- **Responsibility:** build-app
- **Area:** core
- **Implements:** M3-08.R1, M3-08.R2

### M3-08.T2: Implement progress reporting from the workflow engine
- **Type:** Task
- **Owning role:** project-manager
- **Responsibility:** report-progress
- **Area:** core
- **Implements:** M3-08.R3

### M3-08.V2: Progress report names what the work is waiting on
- **Type:** Test
- **Verifies:** M3-08.R3
- **Test level:** Integration

Run a workflow with the mock provider and stop it with one gate unapproved and one informer open. The progress report, from the CLI and from chat, shows done and waiting tasks against the plan, names the gate and the informer and who each waits on, and includes the cost so far. With an individual profile, the same state gives a short summary.

### M3-08.V1: Cost report and budget informer
- **Type:** Test
- **Verifies:** M3-08.R1, M3-08.R2
- **Test level:** Integration

With the mock provider's priced usage, a run produces an estimate and a report. A low budget raises an informer with the three options and waits for the choice.

## M3-09: Informers and informed choice
- **Type:** Feature
- **Milestone:** Iteration 3 – The AI team
- **Labels:** governance
- **Owning role:** change-controller
- **Layer:** Core
- **Depends on:** M3-01, M3-03, M2-06
- **Context:** INFORMED_CHOICE.md, INFORMERS.md, ADAPTERS.md, SECURITY_MANAGEMENT.md, OPEN_ADAPTATION.md, CONSISTENCY.md

Every role specialist, human or AI, gets a structured way to inform the team when a technological or logical limit is hit and a choice must be made. Sources include adapter limits, contradictory requirements, budgets (M3-08), security trade-offs, publication requirements (for example a paid store account), a better tool becoming available (Open Adaptation), and incidental changes a role believes are improvements (Consistency and Memory).

Informers differ from challenges (M3-05). A challenge says "this shouldn't happen". An informer says "a choice is needed".

### M3-09.R1: An informer sets out the limit, the options and their consequences
- **Type:** Requirement
- **Kind:** Functional
- **Principle:** Adaptive
- **Source:** INFORMERS.md, INFORMED_CHOICE.md

**Acceptance criteria**
- [ ] A notice states the limit and the need it affects, the options (including changing the need rather than the technology), the consequences of each for cost, security, lock-in, effort and time, and a recommendation.
- [ ] Informers and their decisions are queryable from the CLI and chat, and are shown in plain English.

### M3-09.R2: The choice goes to whoever the profile names, and is recorded
- **Type:** Requirement
- **Kind:** Functional
- **Principle:** Governed
- **Source:** INFORMERS.md, ETHOS.md (Governed)

**Acceptance criteria**
- [ ] The workflow engine routes the notice to whoever the profile names, waits for the choice where it blocks the work, and records the outcome in the decision log.

### M3-09.R3: Never "get the wallet out"
- **Type:** Requirement
- **Kind:** Constraint
- **Principle:** Open
- **Source:** INFORMED_CHOICE.md, ETHOS.md (The vision)

**Acceptance criteria**
- [ ] Every notice lists at least one option that keeps the owner free and costs low, where such an option exists.
- [ ] A paid option is never chosen without an explicit decision.

### M3-09.R4: Security trade-offs are never decided silently
- **Type:** Requirement
- **Kind:** Constraint
- **Principle:** Governed
- **Source:** SECURITY_MANAGEMENT.md, ETHOS.md (Governed)

**Acceptance criteria**
- [ ] Security trade-offs always produce an informer, routed to whoever holds `approve-security` (by default the Security Officer) or whoever the profile names.

### M3-09.T1: Write the informer notice contract
- **Type:** Task
- **Owning role:** architect
- **Responsibility:** guard-contracts
- **Area:** contracts
- **Implements:** M3-09.R1, M3-09.R3

### M3-09.T2: Implement informer routing, waiting, recording and queries
- **Type:** Task
- **Owning role:** application-developer
- **Responsibility:** build-app
- **Area:** core
- **Implements:** M3-09.R1, M3-09.R2, M3-09.R3, M3-09.R4

### M3-09.V1: Contradictory requirements raise a logical-limit informer
- **Type:** Test
- **Verifies:** M3-09.R1, M3-09.R2
- **Test level:** Integration

Two contradictory requirements raise a logical-limit informer, the choice is recorded, and the requirements are updated through a Change. The informer is queryable from the CLI and chat.

### M3-09.V2: An unmeetable need raises a technological-limit informer
- **Type:** Test
- **Verifies:** M3-09.R1, M3-09.R3
- **Test level:** Integration

A need the current adapter can't meet raises a technological-limit informer with at least two options, one of them free and low cost; a paid option isn't taken without an explicit decision.

### M3-09.V3: A security trade-off is routed to `approve-security`
- **Type:** Test
- **Verifies:** M3-09.R4
- **Test level:** Integration

A security trade-off produces an informer routed to the holder of `approve-security`, and the work waits.

## M3-10: Changes are proposed, gated and applied in the repository
- **Type:** Feature
- **Milestone:** Iteration 3 – The AI team
- **Labels:** governance, suite
- **Owning role:** change-controller
- **Layer:** Suite level
- **Depends on:** M2-06, M2-07, M3-03, M3-09
- **Context:** SUITE_REPOSITORY.md, LIFECYCLE.md, INFORMERS.md, LAYERS.md

Every change to a suite or app repository is proposed apart from the current state, and applied only when the gate its workflow pattern names has passed. It works on the repository capability alone. A hosting service's review features, such as pull requests, are an optional review adapter. Later governance work (M7-01, M7-04) builds on this.

### M3-10.R1: Every change is held apart until its gate passes
- **Type:** Requirement
- **Kind:** Functional
- **Principle:** Governed
- **Source:** SUITE_REPOSITORY.md, LIFECYCLE.md

**Acceptance criteria**
- [ ] A change to a suite or app repository (profile, rules, roles, skills, adapters, pins or requirements) is held apart as a proposal, with its Change record, until the gate its workflow pattern names (M3-03) passes.
- [ ] Applying it records who approved it, and when, in the Change record and the decision log.
- [ ] `quorfee check` flags any change applied without a passed gate, and names the files.

### M3-10.R2: Gating needs only the repository capability, and review features are an optional adapter
- **Type:** Requirement
- **Kind:** Constraint
- **Principle:** Minimalistic
- **Source:** SUITE_REPOSITORY.md, ADAPTERS.md

**Acceptance criteria**
- [ ] Proposing, gating and applying work on any repository adapter that meets the capability contract (M2-07.R1), with no hosting service.
- [ ] A review adapter can show proposals and collect approvals through a hosting service's own review features. It is optional, and the approvals it collects are recorded in the Change record like any other.
- [ ] Where an adapter can't show who approved a change, or can't stop a change being applied directly, it raises an informer (M3-09) instead of weakening the gate.

### M3-10.T1: Write the proposal and review adapter contracts
- **Type:** Task
- **Owning role:** architect
- **Responsibility:** guard-contracts
- **Area:** contracts
- **Implements:** M3-10.R1, M3-10.R2

### M3-10.T2: Implement proposing, gating, applying and the check in the core
- **Type:** Task
- **Owning role:** application-developer
- **Responsibility:** build-app
- **Area:** core
- **Implements:** M3-10.R1, M3-10.R2

### M3-10.T3: Write the reference review adapter
- **Type:** Task
- **Owning role:** application-developer
- **Responsibility:** build-app
- **Area:** adapters
- **Implements:** M3-10.R2

Wraps a hosting service's review features (proposed: pull requests on the hosting service Quorfee's own suite uses). It is a proof, not a default. It runs out of process, like every adapter.

### M3-10.V1: A change waits for its gate, then is applied and recorded
- **Type:** Test
- **Verifies:** M3-10.R1
- **Test level:** Integration

Propose a profile change and a rule change in a suite repository. Neither is applied until the gate passes. When each passes, it is applied, and the Change record and decision log name who approved it and when. A change applied directly, without a passed gate, makes `quorfee check` fail and name the files.

### M3-10.V2: Gating with no hosting service, and with the review adapter
- **Type:** Test
- **Verifies:** M3-10.R2
- **Test level:** Integration

Run M3-10.V1 on the reference repository adapter with no hosting service. Run it again with the reference review adapter: approvals given through the hosting service's review features appear in the Change record. A test-only repository adapter that can't stop direct changes raises an informer when the suite is set up.

---

## M4-01: Technology-free requirements and data model language
- **Type:** Feature
- **Milestone:** Iteration 4 – Define an app
- **Labels:** data
- **Owning role:** business-analyst
- **Layer:** Contracts
- **Depends on:** M0-02
- **Context:** DATA_MANAGEMENT.md

A language for describing entities, fields, relationships, validation, data quality and integrity rules in the users' terms (for example "a Member has an Age between 1 and 117"). Data management concerns from `DATA_MANAGEMENT.md` (CRUD, quality, integrity, upgrades) are expressed here neutrally and made real by adapters (M4-03).

### M4-01.R1: The requirements language has no technology concepts
- **Type:** Requirement
- **Kind:** Constraint
- **Principle:** Goal focused
- **Source:** ETHOS.md (Goal focused), LAYERS.md

**Acceptance criteria**
- [ ] The schema has no tables, column types, ORM mappings, keys, frameworks or providers.
- [ ] The `quorfee check` rule (M2-04) passes on every file under `samples/`.
- [ ] Goals can reference open standards and compliance requirements (for example "sign-in must be OAuth 2.0 compliant") without naming any product.

### M4-01.R2: The language is as small as the sample domains need
- **Type:** Requirement
- **Kind:** Constraint
- **Principle:** Minimalistic
- **Source:** ETHOS.md (Minimalistic)

**Acceptance criteria**
- [ ] Each construct is justified by a sample requirement.
- [ ] Anything only one stack can do is left to adapters.

### M4-01.R3: One set of definitions is written to drive every adapter, with rules defined once
- **Type:** Requirement
- **Kind:** Functional
- **Principle:** Layered
- **Source:** ADAPTERS.md, DATA_MANAGEMENT.md

**Acceptance criteria**
- [ ] Definitions say what must be true, never how it is done, so any adapter can consume them unchanged. Two adapters consuming them is verified in M4-03.
- [ ] Each validation rule is defined once, in the definitions, never per screen, interface or adapter.

### M4-01.R4: The language can express both sample domains without domain-specific constructs
- **Type:** Requirement
- **Kind:** Functional
- **Principle:** Goal focused

**Acceptance criteria**
- [ ] Expressive enough for both sample domains (M4-07), including business analysis's many-to-many relationships, free-text discussion and change history.
- [ ] No domain-specific construct is in the language.

### M4-01.T1: Write the requirements and model language contract
- **Type:** Task
- **Owning role:** business-analyst
- **Responsibility:** capture-requirements
- **Area:** contracts
- **Implements:** M4-01.R1, M4-01.R2, M4-01.R4

`contracts/requirements/`, as decided in the M0-02 requirements-language ADR, with a justification for each construct.

### M4-01.T2: Validate requirements files in the core
- **Type:** Task
- **Owning role:** application-developer
- **Responsibility:** build-app
- **Area:** core
- **Implements:** M4-01.R3

### M4-01.V1: Schema and samples are technology-free
- **Type:** Test
- **Verifies:** M4-01.R1
- **Test level:** Contract
- **Sample domains:** Both

`quorfee check` passes on every file under `samples/`; a review of the schema finds no technology concept; an OAuth 2.0 compliance goal validates.

### M4-01.V2: Construct justification review
- **Type:** Test
- **Verifies:** M4-01.R2, M4-01.R4
- **Owning role:** architect
- **Responsibility:** guard-contracts
- **Test level:** Inspection
- **Sample domains:** Both

Every construct traces to a sample requirement; none is domain-specific; both sample sets are expressible.

### M4-01.V3: Rules are defined once, and definitions say what, not how
- **Type:** Test
- **Verifies:** M4-01.R3
- **Test level:** Contract
- **Sample domains:** Both

Every validation rule in both sample sets appears once in the definitions. The core rejects a requirements file that repeats a rule per interface, or says how a rule is enforced.

## M4-07: Sample domain requirement sets
- **Type:** Feature
- **Milestone:** Iteration 4 – Define an app
- **Labels:** testing, samples
- **Owning role:** tester
- **Layer:** Samples
- **Depends on:** M4-01
- **Context:** EXAMPLES.md

The two sample domains as technology-free requirement sets under `samples/`, with no code. They are the shared test data for every later iteration.

- `samples/golf-society/`: members (including Age 1–117), fixtures, scores and committee permissions, drawn from the examples. Includes a fixture change approval workflow: a member proposes a change and a committee member approves or rejects it.
- `samples/business-analysis/`: actors, processes, requirements, entities, measures and metrics, and how they relate (for example a process involves actors, a requirement concerns entities, a metric measures a process). Every item keeps a record of the discussion about it and the changes made to it. Includes a requirement approval workflow: a requirement is drafted, submitted for review, then approved and baselined or returned with a comment.

### M4-07.R1: Both sample sets are technology-free and verifiable by every adapter
- **Type:** Requirement
- **Kind:** Constraint
- **Principle:** Goal focused
- **Source:** EXAMPLES.md

**Acceptance criteria**
- [ ] Both sets pass the M2-04 technology-free rule.
- [ ] Each set has requirement IDs and acceptance tests written in domain terms, so every adapter can be verified against the same tests.
- [ ] Each set includes one approval workflow, described in domain terms, as test data for M4-05.

### M4-07.R2: The business analysis sample never becomes Quorfee's own record
- **Type:** Requirement
- **Kind:** Constraint
- **Principle:** Layered
- **Source:** LAYERS.md

**Acceptance criteria**
- [ ] The business analysis sample's own discussion and change history are app-level features of the sample. They are not wired into Quorfee's decision log (M2-06) or change records.

### M4-07.T1: Write the golf society requirement set
- **Type:** Task
- **Owning role:** business-analyst
- **Responsibility:** capture-requirements
- **Area:** samples
- **Implements:** M4-07.R1

### M4-07.T2: Write the business analysis requirement set
- **Type:** Task
- **Owning role:** business-analyst
- **Responsibility:** capture-requirements
- **Area:** samples
- **Implements:** M4-07.R1, M4-07.R2

### M4-07.T3: Write the domain-language acceptance tests for both sets
- **Type:** Task
- **Owning role:** tester
- **Responsibility:** derive-tests
- **Area:** samples
- **Implements:** M4-07.R1

### M4-07.V1: Sample sets pass the technology-free rule and have IDs and tests
- **Type:** Test
- **Verifies:** M4-07.R1
- **Test level:** Contract
- **Sample domains:** Both

`quorfee check` passes on both sets; every requirement has an ID and at least one domain-language acceptance test.

### M4-07.V2: No wiring between the sample and Quorfee's own records
- **Type:** Test
- **Verifies:** M4-07.R2
- **Test level:** Unit
- **Sample domains:** Business analysis

A dependency check finds no reference from the core, contracts or decision log to `samples/business-analysis/`, and no write to the decision log when the sample records a change.

## M4-08: Ready to build: when a suite is set up and an app is defined
- **Type:** Feature
- **Milestone:** Iteration 4 – Define an app
- **Labels:** lifecycle, suite
- **Owning role:** project-manager
- **Layer:** Suite level
- **Depends on:** M2-07, M2-08, M3-03, M3-10, M4-01
- **Context:** LIFECYCLE.md, SUITE_REPOSITORY.md, INFORMED_CHOICE.md, INDIVIDUALS.md

`quorfee status` says when a suite is set up and when an app is defined well enough to build, and what is missing in each case. What "set up" and "ready" mean is data in the profile's workflow pattern, so each owner sets their own.

### M4-08.R1: A suite says when it is set up, and what is missing
- **Type:** Requirement
- **Kind:** Functional
- **Principle:** Governed
- **Source:** LIFECYCLE.md, SUITE_REPOSITORY.md

**Acceptance criteria**
- [ ] What "set up" means is data in the workflow pattern (M3-03). Each shipped pattern has a default.
- [ ] The corporate default includes at least: the profile is valid; every responsibility a gate names is held by someone; every selected adapter is pinned (M2-08); no open informer is waiting on a suite-level decision.
- [ ] The lightweight default asks only what an individual needs.
- [ ] `quorfee status` reports the suite as set up, or lists what is missing in plain English.

### M4-08.R2: An app says when it is ready to build, and what is missing
- **Type:** Requirement
- **Kind:** Functional
- **Principle:** Goal focused
- **Source:** LIFECYCLE.md, INFORMED_CHOICE.md

**Acceptance criteria**
- [ ] "Ready to build" is a gate named in the workflow pattern, satisfied by whoever holds the responsibility the pattern names.
- [ ] The default requires: the suite is set up; the app's requirements pass `quorfee check`; they have been accepted through their gate; the app is on a pinned suite version; no open informer is waiting on a requirement.
- [ ] `quorfee status` reports the app as ready to build, or lists what is missing in plain English.

### M4-08.R3: Readiness is re-checked when things change
- **Type:** Requirement
- **Kind:** Functional
- **Principle:** Adaptive
- **Source:** LIFECYCLE.md

**Acceptance criteria**
- [ ] Applying a Change to an app's requirements, or to its suite, re-checks readiness and reports what changed. Nothing has to be defined again from the start.

### M4-08.T1: Add readiness to the workflow contract and the shipped patterns
- **Type:** Task
- **Owning role:** project-manager
- **Responsibility:** plan-work
- **Area:** contracts
- **Implements:** M4-08.R1, M4-08.R2

### M4-08.T2: Implement readiness checks in the core and `quorfee status`
- **Type:** Task
- **Owning role:** application-developer
- **Responsibility:** build-app
- **Area:** core
- **Implements:** M4-08.R1, M4-08.R2, M4-08.R3

### M4-08.V1: A new suite becomes set up, on both patterns
- **Type:** Test
- **Verifies:** M4-08.R1
- **Test level:** Integration

Start a suite with the corporate pattern. `status` lists what is missing. Complete each item through a Change until the suite reports as set up. Repeat with an individual profile on the lightweight pattern, and confirm it asks for less and asks no corporate-only question.

### M4-08.V2: An app becomes ready to build, and is re-checked after a change
- **Type:** Test
- **Verifies:** M4-08.R2, M4-08.R3
- **Test level:** Integration
- **Sample domains:** Both

For each sample domain, draft requirements in a set-up suite. Before acceptance, `status` reports the app as not ready and lists why. Accept the requirements through their gate: the app reports as ready. Apply a Change to one requirement: readiness is re-checked and the change is reported.

## M5-01: Requirements drafting (chat, document, or by example)
- **Type:** Feature
- **Milestone:** Iteration 4 – Define an app
- **Labels:** ai
- **Owning role:** business-analyst
- **Layer:** Requirements
- **Depends on:** M2-03, M3-02, M3-03
- **Context:** EXAMPLES.md (Examples 2, 3), SUPPORTIVE.md, INDIVIDUALS.md

The Business Analyst role (`capture-requirements`) produces structured, **technology-free** requirements in the M4-01 language, through conversation, uploaded documents, or researching an example app. The user may review or skip to a prototype. Where the profile's workflow pattern calls for it, the analyst also describes the business processes the app supports (`model-processes`).

### M5-01.R1: Requirements can be drafted from a conversation, documents or an example app
- **Type:** Requirement
- **Kind:** Functional
- **Principle:** Goal focused
- **Source:** EXAMPLES.md (Examples 2, 3)

**Acceptance criteria**
- [ ] The requirements file has IDs so tests and code trace back to them.
- [ ] The user can review the requirements before they are accepted.

### M5-01.R2: Drafted requirements stay technology-free, and technology talk becomes an adapter change
- **Type:** Requirement
- **Kind:** Constraint
- **Principle:** Layered
- **Source:** LAYERS.md

**Acceptance criteria**
- [ ] Drafted requirements pass the M2-04 technology-free rule.
- [ ] If the user mentions technology while describing requirements ("store it in SQL Server"), the analyst offers to record it as a suite-level adapter change instead.

### M5-01.R3: The analyst knows nothing about any particular domain
- **Type:** Requirement
- **Kind:** Constraint
- **Principle:** Goal focused

**Acceptance criteria**
- [ ] Re-creates both sample requirement sets (M4-07) from a conversation, with nothing specific to either domain in the analyst's role or skills.

### M5-01.R4: Business processes are described only where the profile calls for it
- **Type:** Requirement
- **Kind:** Functional
- **Principle:** Governed
- **Source:** SUPPORTIVE.md (Process analysis), INDIVIDUALS.md

**Acceptance criteria**
- [ ] Where the profile's workflow pattern calls for process modelling, the analyst describes the processes the app supports, in users' language, and links each to the requirements and workflows that serve it.
- [ ] The modelling method is a process skill loaded by the profile (for example BPMN, M3-02), never built into the role.
- [ ] Process models are technology-free and pass the M2-04 rule.
- [ ] With an individual profile, or the lightweight pattern unless the owner switches it on, no process modelling is asked for or produced.

### M5-01.T1: Implement requirements drafting in the Business Analyst role and skills
- **Type:** Task
- **Owning role:** business-analyst
- **Responsibility:** capture-requirements
- **Area:** roles
- **Implements:** M5-01.R1, M5-01.R2, M5-01.R3

### M5-01.T2: Implement process modelling in the Business Analyst role, switched by the workflow pattern
- **Type:** Task
- **Owning role:** business-analyst
- **Responsibility:** model-processes
- **Area:** roles
- **Implements:** M5-01.R4

### M5-01.V1: Re-create both sample sets from conversation
- **Type:** Test
- **Verifies:** M5-01.R1, M5-01.R3
- **Test level:** Integration
- **Sample domains:** Both

With the mock AI provider, drive a scripted conversation for each domain; the result has IDs and matches the M4-07 set. A scan finds no domain term in the analyst's role or skills.

### M5-01.V2: Technology mentioned in conversation becomes an adapter offer
- **Type:** Test
- **Verifies:** M5-01.R2
- **Test level:** Integration

Say "store it in SQL Server" while describing a need: the requirement stays technology-free, passes `quorfee check`, and an adapter change is offered.

### M5-01.V3: Process models for an organisation, none for an individual
- **Type:** Test
- **Verifies:** M5-01.R4
- **Test level:** Integration
- **Sample domains:** Both

With an organisation profile on the corporate pattern and the BPMN skill loaded, each sample conversation produces process models linked to their requirements, and they pass `quorfee check`. Unloading the skill leaves the role unchanged. With an individual profile, the same conversation produces no process model and asks no process question.

---

## M4-02: Versioned migrations
- **Type:** Feature
- **Milestone:** Iteration 5 – Technology-neutral core and adapters
- **Labels:** data
- **Owning role:** database-developer
- **Layer:** Adapters
- **Depends on:** M4-01, M4-03
- **Context:** DATA_MANAGEMENT.md

Detect, in domain terms, how the model changed between versions (field added, rule tightened, entity split). Each adapter turns that change into its own technology-specific migration.

### M4-02.R1: Model changes are described in domain terms and migrated without data loss
- **Type:** Requirement
- **Kind:** Functional
- **Principle:** Layered
- **Source:** DATA_MANAGEMENT.md

**Acceptance criteria**
- [ ] The core detects the change in domain terms; each adapter produces its own migration and verifies data is preserved.
- [ ] Dry-run and rollback are supported.

### M4-02.R2: The owner can swap a storage adapter and keep their data
- **Type:** Requirement
- **Kind:** Functional
- **Principle:** Open
- **Source:** ETHOS.md (Open), DATA_STORAGE.md

**Acceptance criteria**
- [ ] Moving a sample app's data from one storage adapter to the other preserves all data.

### M4-02.T1: Implement domain-level model diff in the core
- **Type:** Task
- **Owning role:** application-developer
- **Responsibility:** build-app
- **Area:** core
- **Implements:** M4-02.R1

### M4-02.T2: Implement migrations, dry-run, rollback and adapter-to-adapter transfer in both storage adapters
- **Type:** Task
- **Owning role:** database-developer
- **Responsibility:** build-database
- **Area:** adapters
- **Implements:** M4-02.R1, M4-02.R2

### M4-02.V1: Adding a field migrates without loss on both adapters
- **Type:** Test
- **Verifies:** M4-02.R1
- **Test level:** Integration
- **Sample domains:** Both
- **Technology profiles:** Both

Add a field to a sample entity (for example Nickname) with data present; dry-run, migrate, verify no loss, roll back, on both reference adapters.

### M4-02.V2: Data moves between storage adapters intact
- **Type:** Test
- **Verifies:** M4-02.R2
- **Test level:** Integration
- **Sample domains:** Both
- **Technology profiles:** Both

Move each sample app's data from one storage adapter to the other and compare every record.

## M4-03: Adapter interface and the two reference profiles' storage adapters
- **Type:** Feature
- **Milestone:** Iteration 5 – Technology-neutral core and adapters
- **Labels:** data
- **Owning role:** architect
- **Layer:** Adapters
- **Depends on:** M4-01, M4-04, M4-07, M3-09
- **Context:** DATA_STORAGE.md, ADAPTERS.md, LICENSING_INTENT.md

The adapter interface from ADR M0-02 (`contracts/adapter/` and `contracts/capabilities/`): an adapter consumes technology-free requirements and produces code, schema, migrations and configuration for one technology choice. Storage adapters are driven only by the data management concerns and governed by security. Implement the storage adapters for the two **reference technology profiles**, wrapping existing technology: **A: .NET** (proposed: Entity Framework Core over a relational database, built first) and **B: TypeScript** (proposed: file-based storage from Node.js). They prove the adapters can be swapped. They are not defaults. Quorfee does not implement its own ORM or storage engine.

### M4-03.R1: Switching adapters is one profile change, with no requirement changes
- **Type:** Requirement
- **Kind:** Constraint
- **Principle:** Layered
- **Source:** ADAPTERS.md

**Acceptance criteria**
- [ ] Both sample domains pass the same requirement-derived test suite on both reference profiles.
- [ ] Both reference adapters consume the same requirement definitions without change, and each validation rule is enforced by both on every interface (moved here from M4-01.R3).
- [ ] Switching adapters is a single profile change. No requirement file changes.
- [ ] The core binds to capabilities, never to a particular adapter.

### M4-03.R2: Generated apps reach storage only through their adapter
- **Type:** Requirement
- **Kind:** Constraint
- **Principle:** Layered
- **Source:** LAYERS.md

**Acceptance criteria**
- [ ] No generated app code touches storage except through its adapter.

### M4-03.R3: Anyone can add an adapter without touching or knowing the core
- **Type:** Requirement
- **Kind:** Non-functional
- **Principle:** Minimalistic
- **Source:** LAYERS.md

**Acceptance criteria**
- [ ] A short guide explains how to add a new adapter (for example another database or ORM) without touching the core, and without needing to know the core's language.

### M4-03.R4: Adapters declare their limits, and exceeding one raises an informer
- **Type:** Requirement
- **Kind:** Functional
- **Principle:** Adaptive
- **Source:** ADAPTERS.md, INFORMERS.md

**Acceptance criteria**
- [ ] Each adapter declares its limits in a machine-readable form (for example simultaneous writers, transactions, offline support, size).
- [ ] Requirements that exceed a declared limit raise an informer (M3-09) instead of failing or silently degrading.

### M4-03.R5: Adapters respect the terms of the technology they wrap
- **Type:** Requirement
- **Kind:** Compliance
- **Principle:** Open
- **Source:** LICENSING_INTENT.md (point 3)

**Acceptance criteria**
- [ ] Each adapter declares the licence and terms of the technology it wraps.
- [ ] Choices with licence or cost consequences (for example a paid database edition, or a copyleft library inside a closed app) raise an informer. An adapter never gets around a third party's licence intent.

### M4-03.T1: Write the adapter manifest, protocol and capability catalogue contracts
- **Type:** Task
- **Owning role:** architect
- **Responsibility:** guard-contracts
- **Area:** contracts
- **Implements:** M4-03.R1, M4-03.R4, M4-03.R5

The starting capabilities from `ADAPTERS.md`, without game engine (deferred to the games stream).

### M4-03.T2: Implement capability resolution and the out-of-process adapter protocol in the core
- **Type:** Task
- **Owning role:** application-developer
- **Responsibility:** build-app
- **Area:** core
- **Implements:** M4-03.R1, M4-03.R4

### M4-03.T3: Build the reference storage adapters for profiles A and B
- **Type:** Task
- **Owning role:** database-developer
- **Responsibility:** build-database
- **Area:** adapters
- **Implements:** M4-03.R1, M4-03.R2, M4-03.R4, M4-03.R5

### M4-03.T4: Write the adapter authoring guide
- **Type:** Task
- **Owning role:** architect
- **Responsibility:** guard-contracts
- **Area:** docs
- **Implements:** M4-03.R3

### M4-03.V1: Same test suite, both profiles, both domains
- **Type:** Test
- **Verifies:** M4-03.R1, M4-03.R2
- **Test level:** Integration
- **Sample domains:** Both
- **Technology profiles:** Both

Run the requirement-derived suite for both domains on both profiles; switch by one profile change and confirm an empty requirements diff. A lint finds no storage access in generated code outside the adapter, and no adapter id in the core. Both profiles consume the same unchanged definitions, and a validation rule rejects bad input through every interface on both.

### M4-03.V2: Many simultaneous editors raise an informer on file storage only
- **Type:** Test
- **Verifies:** M4-03.R4
- **Test level:** Integration
- **Sample domains:** Both
- **Technology profiles:** Both

A sample requirement for many simultaneous editors raises an informer on the file-based adapter but not on the relational one.

### M4-03.V3: Licence declarations and a licence-consequence informer
- **Type:** Test
- **Verifies:** M4-03.R5
- **Test level:** Contract

Every adapter manifest declares the wrapped technology's licence and terms. Selecting an option marked as paid or copyleft-in-closed-app raises an informer.

### M4-03.V4: Follow the adapter guide in another language
- **Type:** Test
- **Verifies:** M4-03.R3
- **Owning role:** tester
- **Test level:** Demonstration

Someone who doesn't know the core's language follows the guide and adds a trivial adapter in a different language, with no change to `core/`.

## M4-04: Security layer – authentication, authorisation, audit
- **Type:** Feature
- **Milestone:** Iteration 5 – Technology-neutral core and adapters
- **Labels:** security
- **Owning role:** security-officer
- **Layer:** Core
- **Depends on:** M0-02, M0-04, M2-06
- **Context:** SECURITY_MANAGEMENT.md, ORGANISATIONS.md

Security requirements expressed neutrally ("only Committee members may edit fixtures"), made real by identity adapters such as OAuth2/OpenID Connect and directory-based sign-in (for example Entra ID/LDAP), chosen in the profile; role-based authorisation; a tamper-evident audit log for generated apps (built on the same design as the M2-06 decision log); low-level data security (field encryption, row-level rules).

### M4-04.R1: Security needs are written neutrally and made real by identity adapters
- **Type:** Requirement
- **Kind:** Constraint
- **Principle:** Goal focused
- **Source:** SECURITY_MANAGEMENT.md

**Acceptance criteria**
- [ ] Security requirements name no identity product; the identity adapter comes from the profile.

### M4-04.R2: Every data operation is authorised and audited
- **Type:** Requirement
- **Kind:** Non-functional
- **Principle:** Governed
- **Source:** SECURITY_MANAGEMENT.md, ORGANISATIONS.md

**Acceptance criteria**
- [ ] Every data operation is authorised and audited in a tamper-evident log.
- [ ] Field-level encryption and row-level rules can be required and are enforced.

### M4-04.R3: The security design is threat-modelled
- **Type:** Requirement
- **Kind:** Non-functional
- **Principle:** Governed
- **Source:** SECURITY_MANAGEMENT.md

**Acceptance criteria**
- [ ] A threat model document is included.

### M4-04.T1: Write the neutral security requirements constructs and identity capability contract
- **Type:** Task
- **Owning role:** architect
- **Responsibility:** guard-contracts
- **Area:** contracts
- **Implements:** M4-04.R1

### M4-04.T2: Build authorisation, audit and data-security support, and the reference identity adapters
- **Type:** Task
- **Owning role:** application-developer
- **Responsibility:** build-app
- **Area:** adapters
- **Implements:** M4-04.R1, M4-04.R2

### M4-04.T3: Write the threat model
- **Type:** Task
- **Owning role:** security-officer
- **Responsibility:** review-security
- **Area:** docs
- **Implements:** M4-04.R3

### M4-04.V1: Unauthorised operations refused and every operation audited
- **Type:** Test
- **Verifies:** M4-04.R1, M4-04.R2
- **Test level:** Integration
- **Sample domains:** Both
- **Technology profiles:** Both

For each sample domain's permission rule, an unauthorised operation is refused, an authorised one succeeds, and both are in the audit log; tampering with the log is detected; an encrypted field is unreadable at rest; a row-level rule hides rows.

### M4-04.V2: Threat model review
- **Type:** Test
- **Verifies:** M4-04.R3
- **Owning role:** security-officer
- **Responsibility:** approve-security
- **Test level:** Inspection

The threat model covers authentication, authorisation, audit and data security, with mitigations traced to the design.

## M4-05: Standard workflow steps for applications
- **Type:** Feature
- **Milestone:** Iteration 5 – Technology-neutral core and adapters
- **Labels:** workflow
- **Owning role:** business-analyst
- **Layer:** Requirements
- **Depends on:** M4-01, M4-04, M4-07
- **Context:** WORKFLOW.md

Technology-free state, step and approval primitives for the apps Quorfee builds, definable from a requirements description and persisted through whichever storage adapter the profile selects (an app database, or a shared file with manual approvals).

### M4-05.R1: App workflows are described in domain terms and run on any storage adapter
- **Type:** Requirement
- **Kind:** Functional
- **Principle:** Goal focused
- **Source:** WORKFLOW.md

**Acceptance criteria**
- [ ] A workflow can be built from a text description, with no technology terms.
- [ ] It runs on both reference storage adapters.
- [ ] The same primitives express an approval workflow in each sample domain, with no domain-specific construct.

### M4-05.T1: Add workflow primitives to the requirements language and adapters
- **Type:** Task
- **Owning role:** application-developer
- **Responsibility:** build-app
- **Area:** contracts
- **Implements:** M4-05.R1

### M4-05.V1: An approval workflow from each sample domain on both storage adapters
- **Type:** Test
- **Verifies:** M4-05.R1
- **Test level:** Integration
- **Sample domains:** Both
- **Technology profiles:** Both

Build each workflow from its text description in the sample set (M4-07) and run it on both reference storage adapters:

- **Golf society, fixture change approval:** a member proposes a change to a fixture; it stays proposed until a committee member approves or rejects it, and only then does the fixture change.
- **Business analysis, requirement approval:** a requirement is drafted and submitted for review; a reviewer approves it, which baselines it, or returns it with a comment in its discussion; every step is kept in the requirement's change history.

For each, an approval by someone without permission is refused, and a rejected item is unchanged. The business analysis workflow stays part of the sample app; it is never wired into Quorfee's own change records (M4-07.R2).

## M4-06: Themed UI component set and tokens
- **Type:** Feature
- **Milestone:** Iteration 5 – Technology-neutral core and adapters
- **Labels:** ui
- **Owning role:** ux-designer
- **Layer:** Requirements
- **Depends on:** M2-05, M0-04
- **Context:** USER_INTERFACE.md, CONSISTENCY.md

A technology-free UI definition (forms, lists, navigation, dialogs, derived from requirements) driven by design tokens. Each UI framework (for example React, MAUI or Blazor, M6-02) is an adapter that renders it. The first UI adapter is whichever framework the owner records in the profile for the first slice. This is separate from Quorfee's own implementation language (M0-02).

### M4-06.R1: The whole app re-themes from its tokens
- **Type:** Requirement
- **Kind:** Functional
- **Principle:** Adaptive
- **Source:** USER_INTERFACE.md

**Acceptance criteria**
- [ ] Changing tokens re-themes the whole sample app.

### M4-06.R2: Generated UIs meet WCAG 2 AA
- **Type:** Requirement
- **Kind:** Compliance
- **Principle:** Governed
- **Source:** USER_INTERFACE.md, ETHOS.md (Goal focused)

**Acceptance criteria**
- [ ] Accessibility checks (WCAG AA) run in CI.

### M4-06.R3: Layout, wording, navigation and defaults survive a rebuild, even on another UI adapter
- **Type:** Requirement
- **Kind:** Non-functional
- **Principle:** Layered
- **Source:** CONSISTENCY.md

**Acceptance criteria**
- [ ] Layout, wording, navigation and default decisions are held in the technology-free UI definition, so rebuilding a sample app, even with a different UI adapter, reproduces them.

### M4-06.T1: Write the technology-free UI definition contract
- **Type:** Task
- **Owning role:** ux-designer
- **Responsibility:** design-user-experience
- **Area:** contracts
- **Implements:** M4-06.R1, M4-06.R3

### M4-06.T2: Build the first UI adapter from the owner's profile
- **Type:** Task
- **Owning role:** application-developer
- **Responsibility:** build-app
- **Area:** adapters
- **Implements:** M4-06.R1, M4-06.R2

### M4-06.V1: Re-theme by tokens
- **Type:** Test
- **Verifies:** M4-06.R1
- **Test level:** Integration
- **Sample domains:** Both

Change the tokens and confirm every screen of each sample app takes the new theme.

### M4-06.V2: WCAG AA checks in CI
- **Type:** Test
- **Verifies:** M4-06.R2
- **Test level:** Integration
- **Sample domains:** Both

Automated accessibility checks at WCAG AA pass on every screen of both sample apps.

### M4-06.V3: Rebuild reproduces layout, wording, navigation and defaults
- **Type:** Test
- **Verifies:** M4-06.R3
- **Owning role:** tester
- **Responsibility:** compare-with-release
- **Test level:** Integration
- **Sample domains:** Both

Rebuild a sample app from its UI definition and compare structure (screens, actions, navigation, wording, defaults) with the previous build: no differences.

---

## M5-02: Plan-and-build orchestration
- **Type:** Feature
- **Milestone:** Iteration 6 – First end-to-end vertical slice
- **Labels:** orchestration
- **Owning role:** project-manager
- **Layer:** Core
- **Depends on:** M5-01, M4-01, M4-06, M4-07, M2-08, M4-08
- **Context:** EXAMPLES.md, CONSISTENCY.md

The Project Manager plans tasks; the Database Developer, ORM Developer, UX Designer and Application Developer roles generate model, data layer and screens **through the adapters in the owner's profile**, using the workflow engine. The output is a runnable app in the owner's repo.

### M5-02.R1: A short conversation produces a runnable prototype
- **Type:** Requirement
- **Kind:** Functional
- **Principle:** Role based
- **Source:** EXAMPLES.md

**Acceptance criteria**
- [ ] A prototype of each sample domain is generated from a short conversation and runs locally on reference profile A (.NET).

### M5-02.R2: Orchestration knows nothing about any domain or technology
- **Type:** Requirement
- **Kind:** Constraint
- **Principle:** Layered
- **Source:** LAYERS.md

**Acceptance criteria**
- [ ] No sample-domain or adapter-specific logic exists in the orchestration code.

### M5-02.R3: Builds remember their decisions
- **Type:** Requirement
- **Kind:** Functional
- **Principle:** Adaptive
- **Source:** CONSISTENCY.md

**Acceptance criteria**
- [ ] Roles write the decisions they make beyond the requirements to the app memory, and read it before every later build.

### M5-02.R4: Generated apps build from the suite's pins and never need Quorfee
- **Type:** Requirement
- **Kind:** Constraint
- **Principle:** Layered
- **Source:** LAYERS.md, SUITE_REPOSITORY.md

**Acceptance criteria**
- [ ] A generated app's build takes its libraries only from its suite's pins (M2-08.R3), never from the bundle.
- [ ] With Quorfee and the suite removed, the app still builds and runs.

### M5-02.R5: Building starts from a ready app, or from a prototype by informed choice
- **Type:** Requirement
- **Kind:** Functional
- **Principle:** Adaptive
- **Source:** INFORMED_CHOICE.md, LIFECYCLE.md

**Acceptance criteria**
- [ ] Plan-and-build starts for an app that is ready to build (M4-08).
- [ ] For an app that isn't ready, whoever the profile names can choose to build a prototype anyway, as an informed choice. What is missing is listed, the choice is recorded, and the result is marked as a prototype until the app is ready.
- [ ] The user can skip reviewing requirements and go straight to a prototype this way.

### M5-02.T1: Implement plan-and-build orchestration through the workflow engine
- **Type:** Task
- **Owning role:** application-developer
- **Responsibility:** build-app
- **Area:** core
- **Implements:** M5-02.R1, M5-02.R2, M5-02.R3, M5-02.R4, M5-02.R5

### M5-02.V1: Prototype of each sample domain on profile A
- **Type:** Test
- **Verifies:** M5-02.R1
- **Test level:** End-to-end
- **Sample domains:** Both
- **Technology profiles:** A (.NET)

With the mock AI provider, a short conversation per domain produces an app that starts and serves its screens locally.

### M5-02.V2: Orchestration lint
- **Type:** Test
- **Verifies:** M5-02.R2
- **Test level:** Unit

A lint finds no sample-domain term and no adapter id in the orchestration code.

### M5-02.V3: Second build reads the memory
- **Type:** Test
- **Verifies:** M5-02.R3
- **Test level:** Integration
- **Sample domains:** Both

After a build, the app memory holds the decisions made; a second build reads it and makes the same decisions.

### M5-02.V4: A generated app builds from its pins and without Quorfee
- **Type:** Test
- **Verifies:** M5-02.R4
- **Test level:** End-to-end
- **Sample domains:** Both
- **Technology profiles:** A (.NET)

Generate each sample app, then copy the app repository to a machine with neither Quorfee nor the suite present. It builds and starts. Every library it uses matches a pin, and none comes from the bundle.

### M5-02.V5: An unready app builds only as a recorded prototype
- **Type:** Test
- **Verifies:** M5-02.R5
- **Test level:** Integration
- **Sample domains:** Both

For each sample domain, ask to build an app that isn't ready: the build doesn't start, and what is missing is listed. Choose a prototype: the choice is recorded as an informed choice, and the result is marked as a prototype. Once the app is ready, a build is no longer marked as a prototype.

## M5-03: Security review gate
- **Type:** Feature
- **Milestone:** Iteration 6 – First end-to-end vertical slice
- **Labels:** security
- **Owning role:** security-officer
- **Layer:** Core
- **Depends on:** M5-02, M4-04
- **Context:** SECURITY_MANAGEMENT.md

The Security Officer role (`review-security`) runs static analysis, dependency checks and authorisation review, and whoever holds `approve-security` passes or blocks the release.

### M5-03.R1: An insecure app can't be released
- **Type:** Requirement
- **Kind:** Non-functional
- **Principle:** Governed
- **Source:** SECURITY_MANAGEMENT.md

**Acceptance criteria**
- [ ] Static analysis, dependency checks and authorisation review run on every build.
- [ ] Failures block release through the `approve-security` gate.

### M5-03.T1: Implement the security review step and gate
- **Type:** Task
- **Owning role:** security-officer
- **Responsibility:** review-security
- **Area:** roles
- **Implements:** M5-03.R1

### M5-03.V1: Deliberately vulnerable sample is rejected
- **Type:** Test
- **Verifies:** M5-03.R1
- **Test level:** Integration
- **Sample domains:** Both

A sample app with a known-vulnerable dependency and a missing authorisation check is blocked; the fixed app passes.

## M5-04: Test generation and verification
- **Type:** Feature
- **Milestone:** Iteration 6 – First end-to-end vertical slice
- **Labels:** testing
- **Owning role:** tester
- **Layer:** Core
- **Depends on:** M5-02
- **Context:** SUPPORTIVE.md, CONSISTENCY.md

The Tester role derives tests from requirements (`derive-tests`), runs them (`verify-app`), and compares each build with the last release (`compare-with-release`).

### M5-04.R1: Every requirement shows pass or fail
- **Type:** Requirement
- **Kind:** Functional
- **Principle:** Goal focused
- **Source:** SUPPORTIVE.md, LIFECYCLE.md

**Acceptance criteria**
- [ ] Tests are derived from requirements and run.
- [ ] Each requirement shows pass/fail in the final report, with requirement coverage.

### M5-04.R2: Nothing changes that the change didn't ask for
- **Type:** Requirement
- **Kind:** Non-functional
- **Principle:** Adaptive
- **Source:** CONSISTENCY.md

**Acceptance criteria**
- [ ] A structural comparison against the last release (screens, actions, navigation, wording; not pixels) lists every difference and classifies it as intended, consequential or incidental.
- [ ] Incidental differences fail verification unless accepted through an informer.

### M5-04.T1: Implement test derivation, execution and the coverage report
- **Type:** Task
- **Owning role:** tester
- **Responsibility:** derive-tests
- **Area:** roles
- **Implements:** M5-04.R1

### M5-04.T2: Implement the structural release comparison
- **Type:** Task
- **Owning role:** tester
- **Responsibility:** compare-with-release
- **Area:** core
- **Implements:** M5-04.R2

### M5-04.V1: Per-requirement report
- **Type:** Test
- **Verifies:** M5-04.R1
- **Owning role:** change-controller
- **Responsibility:** keep-change-record
- **Test level:** Integration
- **Sample domains:** Both

For each sample app, every requirement ID appears in the report with pass or fail; break one rule and see exactly that requirement fail. (Owned outside the Tester, which built the step.)

### M5-04.V2: Incidental difference fails verification
- **Type:** Test
- **Verifies:** M5-04.R2
- **Owning role:** change-controller
- **Responsibility:** keep-change-record
- **Test level:** Integration
- **Sample domains:** Both

Make a requirement change and also move a button; the comparison classifies the field as intended and the button as incidental, and verification fails until the button move is reverted or accepted through an informer.

## M5-05: End-to-end demo and report
- **Type:** Feature
- **Milestone:** Iteration 6 – First end-to-end vertical slice
- **Labels:** testing, docs
- **Owning role:** tester
- **Layer:** Quorfee project
- **Depends on:** M5-03, M5-04, M5-06, M5-09, M5-10, M5-11, M3-08

### M5-05.R1: The whole chat-to-app journey is proven automatically on every change
- **Type:** Requirement
- **Kind:** Non-functional
- **Principle:** Governed

**Acceptance criteria**
- [ ] An automated end-to-end test of the whole chat-to-app journey, including deployment, runs in CI with the mock AI provider.
- [ ] A recorded demo script and cost report exist.

### M5-05.T1: Write the end-to-end test, demo script and cost report
- **Type:** Task
- **Owning role:** release-engineer
- **Responsibility:** maintain-pipeline
- **Area:** .github
- **Implements:** M5-05.R1

### M5-05.V1: End-to-end journey in CI
- **Type:** Test
- **Verifies:** M5-05.R1
- **Test level:** End-to-end
- **Sample domains:** Both
- **Technology profiles:** A (.NET)

Chat → requirements → gates → build → security review → tests → privacy review → acceptance → deployment to a local target → "here's your app", in CI with the mock provider, producing a cost report.

## M5-06: Deploy generated apps to owner-chosen hosting, with a generated pipeline
- **Type:** Feature
- **Milestone:** Iteration 6 – First end-to-end vertical slice
- **Labels:** deploy
- **Owning role:** release-engineer
- **Layer:** Adapters
- **Depends on:** M5-02, M4-03, M4-04
- **Context:** EXAMPLES.md (Examples 1–3), DATA_STORAGE.md, OPERATIONAL.md (Deployment and release), LIFECYCLE.md (Release)

Provision the owner's chosen hosting, database and identity through their adapters (Example 1's Azure, SQL Server and OAuth2 is one illustration, not a target) and deploy the generated app. Generate a CI/CD pipeline in the owner's repo that builds, tests, security-scans and deploys the app. Start with one hosting target plus local run; others are added as adapters.

### M5-06.R1: "Here's your app" returns a working URL
- **Type:** Requirement
- **Kind:** Functional
- **Principle:** Goal focused
- **Source:** EXAMPLES.md (Examples 1–3)

**Acceptance criteria**
- [ ] Deployment returns a working URL.
- [ ] The owner's repo gets a pipeline that builds, tests, security-scans and deploys the app.

### M5-06.R2: Nothing is provisioned outside the owner's profile, and no credential leaves their secret store
- **Type:** Requirement
- **Kind:** Compliance
- **Principle:** Open
- **Source:** DATA_STORAGE.md, SECURITY_MANAGEMENT.md

**Acceptance criteria**
- [ ] Infrastructure is described as code in the owner's repo; nothing is provisioned outside the profile's boundaries.
- [ ] Credentials come from the owner's secret store only.

### M5-06.R3: Deployment passes the release gate the profile sets
- **Type:** Requirement
- **Kind:** Constraint
- **Principle:** Governed
- **Source:** LIFECYCLE.md (Release)

**Acceptance criteria**
- [ ] Deployment (`deploy-app`) waits for the release gate (`approve-release`), and the two are held by different actors unless the profile records an informed choice.

### M5-06.T1: Build the hosting capability, one hosting adapter plus local run, and the pipeline generator
- **Type:** Task
- **Owning role:** release-engineer
- **Responsibility:** maintain-pipeline
- **Area:** adapters
- **Implements:** M5-06.R1, M5-06.R2, M5-06.R3

### M5-06.V1: Deploy a sample app and get a URL
- **Type:** Test
- **Verifies:** M5-06.R1, M5-06.R3
- **Test level:** End-to-end
- **Sample domains:** Both
- **Technology profiles:** A (.NET)

Deploy to the local target after release approval; the URL serves the app and the generated pipeline runs green. Without approval, deployment waits.

### M5-06.V2: Boundaries and secrets
- **Type:** Test
- **Verifies:** M5-06.R2
- **Owning role:** security-officer
- **Responsibility:** review-security
- **Test level:** Inspection

Every provisioned resource is in the infrastructure code in the owner's repo and inside the profile's boundaries; no credential appears outside the secret store.

## M5-07: Browser-based way in for non-developers
- **Type:** Feature
- **Milestone:** Iteration 6 – First end-to-end vertical slice
- **Labels:** ux
- **Owning role:** ux-designer
- **Layer:** Core
- **Depends on:** M1-04, M5-02
- **Context:** README.md, INDIVIDUALS.md, EXAMPLES.md (Examples 1, 2, 5)

A simple, self-hostable browser front end over the chat tool server (M1-04): sign in, run the setup interview, chat to build an app, and open a preview of it. No development tools needed. Themed with Quorfee's own design tokens.

### M5-07.R1: A non-developer can build an app from a browser alone
- **Type:** Requirement
- **Kind:** Functional
- **Principle:** Minimalistic
- **Source:** INDIVIDUALS.md

**Acceptance criteria**
- [ ] A non-developer can complete Example 1 and Example 2 from a browser alone.

### M5-07.R2: Previews are isolated from production and the owner's data
- **Type:** Requirement
- **Kind:** Non-functional
- **Principle:** Governed
- **Source:** EXAMPLES.md (Example 5), SECURITY_MANAGEMENT.md

**Acceptance criteria**
- [ ] Draft previews are isolated from production and the owner's data.

### M5-07.R3: The browser way in runs wherever the owner chooses
- **Type:** Requirement
- **Kind:** Constraint
- **Principle:** Open
- **Source:** ETHOS.md (Open)

**Acceptance criteria**
- [ ] Runs locally or on the owner's own hosting.

### M5-07.T1: Build the browser front end over the tool server
- **Type:** Task
- **Owning role:** ux-designer
- **Responsibility:** design-user-experience
- **Area:** core
- **Implements:** M5-07.R1, M5-07.R2, M5-07.R3

### M5-07.V1: Non-developer walkthrough of Examples 1 and 2
- **Type:** Test
- **Verifies:** M5-07.R1
- **Test level:** Demonstration

Someone with no development tools completes Example 1 and Example 2 from a browser, run locally and on a self-hosted instance.

### M5-07.V2: Preview isolation
- **Type:** Test
- **Verifies:** M5-07.R2, M5-07.R3
- **Test level:** Integration

A preview can't reach production data or resources; the front end starts locally and on a second host.

## M5-08: Individual path check
- **Type:** Feature
- **Milestone:** Iteration 6 – First end-to-end vertical slice
- **Labels:** testing, individual
- **Owning role:** tester
- **Layer:** Quorfee project
- **Depends on:** M5-02, M3-03
- **Context:** INDIVIDUALS.md

Run a small individual's app (for example a club sign-up form or a family website) through the same chat-to-app path using an individual profile and the lightweight workflow pattern. Record which framework pieces fit and which are business-shaped, and raise issues for the gaps. Replaces the creative path check, which is deferred to the games stream (see "Deferred: games stream").

### M5-08.R1: An individual reaches "here's your app" without corporate process
- **Type:** Requirement
- **Kind:** Functional
- **Principle:** Governed
- **Source:** INDIVIDUALS.md, ETHOS.md (Governed)

**Acceptance criteria**
- [ ] The individual's app reaches "here's your app" with no BPMN or corporate gates.
- [ ] Gates collapse to a single quick confirmation, as the individual profile sets.

### M5-08.R2: Business-shaped gaps are found and proposed for the owner
- **Type:** Requirement
- **Kind:** Functional
- **Principle:** Adaptive

**Acceptance criteria**
- [ ] The gap list is written up and turned into proposed issues for owner approval.

### M5-08.T1: Run the individual path and write up the gaps
- **Type:** Task
- **Owning role:** tester
- **Responsibility:** verify-app
- **Area:** docs
- **Needs owner approval:** Yes
- **Implements:** M5-08.R1, M5-08.R2

### M5-08.V1: Individual path end to end
- **Type:** Test
- **Verifies:** M5-08.R1
- **Owning role:** product-owner
- **Responsibility:** accept-app
- **Test level:** End-to-end
- **Technology profiles:** A (.NET)

With an individual profile and the lightweight pattern, a club sign-up form reaches a working URL; the run log shows no BPMN step and a single quick confirmation per gate.

### M5-08.V2: Gap list review
- **Type:** Test
- **Verifies:** M5-08.R2
- **Owning role:** owner
- **Responsibility:** approve-suite-change
- **Test level:** Inspection

Every business-shaped piece found is in the gap list and has a proposed issue awaiting the owner.

## M5-09: Technology swap proof
- **Type:** Feature
- **Milestone:** Iteration 6 – First end-to-end vertical slice
- **Labels:** testing, architecture
- **Owning role:** tester
- **Layer:** Quorfee project
- **Depends on:** M5-02, M5-04, M4-03
- **Context:** DATA_STORAGE.md, CONSISTENCY.md

The test that matters most for the vision. Take one sample app's requirements, generate and verify it under reference profile A (.NET), change the profile to reference profile B (TypeScript/React: different language, UI and storage adapters), regenerate and verify again. Do this for both sample domains.

### M5-09.R1: Changing technology changes no requirement
- **Type:** Requirement
- **Kind:** Constraint
- **Principle:** Layered

**Acceptance criteria**
- [ ] The swap is a single suite-level Change record. The diff of the requirements files is empty.
- [ ] The same requirement-derived test suite passes under both profiles.
- [ ] Data is carried across by the M4-02 adapter migration.

### M5-09.R2: The swapped app is the same app
- **Type:** Requirement
- **Kind:** Non-functional
- **Principle:** Adaptive
- **Source:** CONSISTENCY.md

**Acceptance criteria**
- [ ] The structural comparison (M5-04) between the two profiles' apps shows no incidental differences: same screens, actions, navigation and wording.

### M5-09.T1: Automate the swap proof in CI
- **Type:** Task
- **Owning role:** release-engineer
- **Responsibility:** maintain-pipeline
- **Area:** .github
- **Implements:** M5-09.R1, M5-09.R2

### M5-09.V1: Swap A to B for both domains
- **Type:** Test
- **Verifies:** M5-09.R1, M5-09.R2
- **Test level:** End-to-end
- **Sample domains:** Both
- **Technology profiles:** Both

In CI with the mock AI provider, for each domain: generate and verify on A, make one suite-level Change to B, regenerate, migrate data, verify again. Assert an empty requirements diff, the same passing suite, all data present, and no incidental differences in the structural comparison.

## M5-10: Product acceptance gate
- **Type:** Feature
- **Milestone:** Iteration 6 – First end-to-end vertical slice
- **Labels:** governance
- **Owning role:** product-owner
- **Layer:** Core
- **Depends on:** M5-02, M5-04, M3-03
- **Context:** LIFECYCLE.md (Verification, Release), INDIVIDUALS.md

The Product Owner's responsibilities, `own-app-goals` and `accept-app`, get somewhere to work: each app records what it is for, and before release whoever holds `accept-app` confirms the app meets those goals, from evidence prepared for them.

### M5-10.R1: Every app has stated goals, scope and priorities
- **Type:** Requirement
- **Kind:** Functional
- **Principle:** Goal focused
- **Source:** ETHOS.md (Goal focused)

**Acceptance criteria**
- [ ] Each app records its goals, scope and priorities in users' language, set by whoever holds `own-app-goals`.
- [ ] Every requirement can be traced to a goal, and a requirement serving no stated goal is flagged.
- [ ] Goals are change-controlled through M2-06, like requirements.

### M5-10.R2: No app is released until its goals are accepted
- **Type:** Requirement
- **Kind:** Constraint
- **Principle:** Governed
- **Source:** LIFECYCLE.md

**Acceptance criteria**
- [ ] Acceptance (`accept-app`) is a gate before release in the corporate and lightweight patterns, and names the responsibility, never a role.
- [ ] The acceptance evidence (goals, per-requirement test results from M5-04, the structural comparison, open informers) is prepared for the holder, who reviews it rather than starting from nothing.
- [ ] `accept-app` can't be held with `build-app`, `build-database` or `build-data-access` by the same actor unless the profile records an informed choice.

### M5-10.R3: For individuals, acceptance is one quick confirmation
- **Type:** Requirement
- **Kind:** Functional
- **Principle:** Governed
- **Source:** INDIVIDUALS.md

**Acceptance criteria**
- [ ] With an individual profile, acceptance collapses to a single quick confirmation by the owner.

### M5-10.T1: Add app goals to the requirements contract and the acceptance gate to both workflow patterns
- **Type:** Task
- **Owning role:** architect
- **Responsibility:** guard-contracts
- **Area:** contracts
- **Implements:** M5-10.R1, M5-10.R2, M5-10.R3

### M5-10.T2: Implement goal tracing and the acceptance evidence pack
- **Type:** Task
- **Owning role:** application-developer
- **Responsibility:** build-app
- **Area:** core
- **Implements:** M5-10.R1, M5-10.R2

### M5-10.V1: Goal tracing flags a requirement with no goal
- **Type:** Test
- **Verifies:** M5-10.R1
- **Test level:** Integration
- **Sample domains:** Both

Each sample app's requirements trace to its goals; adding a requirement that serves no goal is flagged; changing a goal creates a Change record.

### M5-10.V2: Release waits for acceptance, with an evidence pack
- **Type:** Test
- **Verifies:** M5-10.R2
- **Test level:** Integration
- **Sample domains:** Both

With a corporate profile, release waits until the holder of `accept-app` accepts. The evidence pack holds the goals, per-requirement results, the structural comparison and open informers. Giving `accept-app` and `build-app` to one actor is rejected without a recorded informed choice.

### M5-10.V3: Individual acceptance is one confirmation
- **Type:** Test
- **Verifies:** M5-10.R3
- **Test level:** Integration

With an individual profile, acceptance is a single quick confirmation by the owner.

## M5-11: Privacy and compliance review gate
- **Type:** Feature
- **Milestone:** Iteration 6 – First end-to-end vertical slice
- **Labels:** privacy, security
- **Owning role:** privacy-compliance-officer
- **Layer:** Core
- **Depends on:** M5-02, M4-01, M4-04, M3-03, M3-09
- **Context:** SECURITY_MANAGEMENT.md, DATA_STORAGE.md, ETHOS.md (Open, Goal focused)

The Privacy and Compliance Officer's responsibilities, `assess-privacy`, `approve-data-processing` and `check-compliance-goals`, get somewhere to work: each app's personal data is inventoried from its requirements and data model, checked against the owner's rules and the compliance goals the requirements name, and passed or blocked before release.

### M5-11.R1: Every app has an inventory of the personal data it handles
- **Type:** Requirement
- **Kind:** Compliance
- **Principle:** Open
- **Source:** ETHOS.md (Open)

**Acceptance criteria**
- [ ] Personal data is identified from the requirements and data model, with its purpose, retention and where it is stored.
- [ ] Personal data with no stated purpose is flagged.
- [ ] The inventory is written in technology-free terms and kept with the app's requirements.

### M5-11.R2: Data handling is checked against the owner's rules and named compliance goals
- **Type:** Requirement
- **Kind:** Compliance
- **Principle:** Goal focused
- **Source:** ETHOS.md (Goal focused)

**Acceptance criteria**
- [ ] Retention, deletion and storage location are checked against the owner's rules and profile.
- [ ] Compliance goals named in requirements or rules (for example GDPR) are checked, with findings in plain English.
- [ ] Data leaving the owner's chosen boundaries, or a conflict between a requirement and a compliance goal, raises an informer (M3-09).

### M5-11.R3: No app is released until its data processing is approved
- **Type:** Requirement
- **Kind:** Constraint
- **Principle:** Governed

**Acceptance criteria**
- [ ] `approve-data-processing` is a gate before release in the corporate and lightweight patterns, and names the responsibility, never a role.
- [ ] Where the law requires a named person, the profile names one.
- [ ] Quorfee gives no legal advice; findings that need legal judgement say so.

### M5-11.T1: Add the privacy inventory to the requirements contract and the gate to both workflow patterns
- **Type:** Task
- **Owning role:** architect
- **Responsibility:** guard-contracts
- **Area:** contracts
- **Implements:** M5-11.R1, M5-11.R3

### M5-11.T2: Implement the privacy assessment and compliance checks in the Privacy and Compliance Officer role
- **Type:** Task
- **Owning role:** privacy-compliance-officer
- **Responsibility:** assess-privacy
- **Area:** roles
- **Implements:** M5-11.R1, M5-11.R2, M5-11.R3

### M5-11.V1: Inventory and purpose check on both sample apps
- **Type:** Test
- **Verifies:** M5-11.R1
- **Test level:** Integration
- **Sample domains:** Both

Each sample app gets an inventory listing its personal data (for example a member's age, an actor's contact details) with purpose, retention and location. A field added with no purpose is flagged.

### M5-11.V2: Retention breach, boundary breach and a compliance conflict
- **Type:** Test
- **Verifies:** M5-11.R2
- **Test level:** Integration
- **Sample domains:** Both

Retention longer than the owner's rule is found. A profile change storing data outside the owner's boundary raises an informer. A requirement that conflicts with a named compliance goal raises an informer.

### M5-11.V3: Release waits for data processing approval
- **Type:** Test
- **Verifies:** M5-11.R3
- **Test level:** Integration
- **Sample domains:** Both

Release is blocked until the holder of `approve-data-processing` passes it; a lint finds no role name in the gate.

---

## M6-01: Form-factor abstraction
- **Type:** Feature
- **Milestone:** Iteration 7 – Any platform
- **Labels:** platform
- **Owning role:** architect
- **Layer:** Suite level
- **Depends on:** M5-02
- **Context:** FORM_FACTOR.md, USER_INTERFACE.md

Target definitions (web/PWA, Windows, Linux, Android, iOS) and per-target adaptation rules (for example rotation on phones).

### M6-01.R1: Target platforms are chosen by the profile, not hard-coded
- **Type:** Requirement
- **Kind:** Constraint
- **Principle:** Open
- **Source:** FORM_FACTOR.md

**Acceptance criteria**
- [ ] Targets and their adaptation rules are data, chosen by profile.

### M6-01.T1: Write the target definitions and adaptation rules
- **Type:** Task
- **Owning role:** architect
- **Responsibility:** guard-contracts
- **Area:** contracts
- **Implements:** M6-01.R1

### M6-01.V1: Targets come from the profile
- **Type:** Test
- **Verifies:** M6-01.R1
- **Test level:** Unit

Two profiles with different targets produce different target sets; a lint finds no target hard-coded in the core.

## M6-02: Cross-framework UI generation
- **Type:** Feature
- **Milestone:** Iteration 7 – Any platform
- **Labels:** ui
- **Owning role:** ux-designer
- **Layer:** Adapters
- **Depends on:** M6-01, M4-06
- **Context:** USER_INTERFACE.md, CONSISTENCY.md

Each supported UI framework (for example React, MAUI or Blazor; the list is open) is a UI adapter. All of them render the same technology-free UI definition (M4-06) with consistent code, layout and style.

### M6-02.R1: Every UI adapter renders the same app with the same theme
- **Type:** Requirement
- **Kind:** Non-functional
- **Principle:** Layered
- **Source:** USER_INTERFACE.md, CONSISTENCY.md

**Acceptance criteria**
- [ ] Visual regression tests show theme parity between targets.

### M6-02.R2: Adding a UI framework needs only a new adapter
- **Type:** Requirement
- **Kind:** Constraint
- **Principle:** Minimalistic
- **Source:** ADAPTERS.md

**Acceptance criteria**
- [ ] No requirement or UI definition changes when a UI framework is added.

### M6-02.T1: Build further UI adapters against the UI definition
- **Type:** Task
- **Owning role:** application-developer
- **Responsibility:** build-app
- **Area:** adapters
- **Implements:** M6-02.R1, M6-02.R2

### M6-02.V1: Theme parity across UI adapters
- **Type:** Test
- **Verifies:** M6-02.R1, M6-02.R2
- **Test level:** Integration
- **Sample domains:** Both

Render each sample app with every UI adapter; visual regression shows theme parity, and the requirements and UI definition are unchanged by adding the last adapter.

## M6-03: Windows and Linux desktop packaging
- **Type:** Feature
- **Milestone:** Iteration 7 – Any platform
- **Labels:** native
- **Owning role:** release-engineer
- **Layer:** Adapters
- **Depends on:** M6-02
- **Context:** NATIVE_APPS.md

### M6-03.R1: Apps can be delivered as Windows (x86 and ARM) and Linux desktop packages
- **Type:** Requirement
- **Kind:** Functional
- **Principle:** Open
- **Source:** NATIVE_APPS.md, FORM_FACTOR.md

**Acceptance criteria**
- [ ] Windows x86/ARM executables and Linux .deb/.flatpak packages are produced.

### M6-03.T1: Build the Windows and Linux packaging adapters
- **Type:** Task
- **Owning role:** release-engineer
- **Responsibility:** deploy-app
- **Area:** adapters
- **Implements:** M6-03.R1

### M6-03.V1: Build and smoke-test each desktop artefact in CI
- **Type:** Test
- **Verifies:** M6-03.R1
- **Test level:** End-to-end
- **Sample domains:** Both

## M6-04: Android packaging
- **Type:** Feature
- **Milestone:** Iteration 7 – Any platform
- **Labels:** native
- **Owning role:** release-engineer
- **Layer:** Adapters
- **Depends on:** M6-02
- **Context:** NATIVE_APPS.md

### M6-04.R1: Apps can be delivered as signing-ready Android packages, with keys in the owner's secret store
- **Type:** Requirement
- **Kind:** Functional
- **Principle:** Open
- **Source:** NATIVE_APPS.md, SECURITY_MANAGEMENT.md

**Acceptance criteria**
- [ ] A signing-ready APK/AAB is produced, with keys held in the owner's secret store.

### M6-04.T1: Build the Android packaging adapter
- **Type:** Task
- **Owning role:** release-engineer
- **Responsibility:** deploy-app
- **Area:** adapters
- **Implements:** M6-04.R1

### M6-04.V1: Android app installs on an emulator and passes the smoke test
- **Type:** Test
- **Verifies:** M6-04.R1
- **Test level:** End-to-end
- **Sample domains:** Both

## M6-05: Progressive web app output
- **Type:** Feature
- **Milestone:** Iteration 7 – Any platform
- **Labels:** web
- **Owning role:** release-engineer
- **Layer:** Adapters
- **Depends on:** M6-01
- **Context:** FORM_FACTOR.md

### M6-05.R1: Apps can be installed as progressive web apps with an offline shell and secure caching
- **Type:** Requirement
- **Kind:** Functional
- **Principle:** Open
- **Source:** FORM_FACTOR.md

**Acceptance criteria**
- [ ] PWA output offers install, an offline shell and secure caching.

### M6-05.T1: Build PWA output
- **Type:** Task
- **Owning role:** application-developer
- **Responsibility:** build-app
- **Area:** adapters
- **Implements:** M6-05.R1

### M6-05.V1: Automated PWA checks pass
- **Type:** Test
- **Verifies:** M6-05.R1
- **Test level:** Integration
- **Sample domains:** Both

An automated PWA audit (for example Lighthouse's PWA checks) passes for each sample app.

## M6-06: iOS and macOS packaging
- **Type:** Feature
- **Milestone:** Iteration 7 – Any platform
- **Labels:** native
- **Owning role:** release-engineer
- **Layer:** Adapters
- **Depends on:** M6-02
- **Context:** FORM_FACTOR.md, NATIVE_APPS.md

### M6-06.R1: Apps can be delivered for iOS and macOS, with signing identities in the owner's secret store
- **Type:** Requirement
- **Kind:** Functional
- **Principle:** Open
- **Source:** FORM_FACTOR.md, NATIVE_APPS.md

**Acceptance criteria**
- [ ] iOS and macOS builds are produced with signing identities held in the owner's secret store.
- [ ] The Apple developer account and build-machine requirements the owner must provide are documented, and raised as an informer where they carry a cost.

### M6-06.T1: Build the iOS and macOS packaging adapters and document the owner's prerequisites
- **Type:** Task
- **Owning role:** release-engineer
- **Responsibility:** deploy-app
- **Area:** adapters
- **Implements:** M6-06.R1

### M6-06.V1: Runs on an iOS simulator and on macOS
- **Type:** Test
- **Verifies:** M6-06.R1
- **Test level:** End-to-end
- **Sample domains:** Both

The app passes the smoke test on an iOS simulator and on macOS. CI builds both where a macOS runner is available.

---

## M7-01: Change record and approval model
- **Type:** Feature
- **Milestone:** Iteration 8 – Governance and change
- **Labels:** governance
- **Owning role:** change-controller
- **Layer:** Core
- **Depends on:** M2-06, M3-03, M3-10, M4-04
- **Context:** EXAMPLES.md (Examples 4, 5), MANAGERIAL.md

Extend the M2-06 Change entity to apps, on the proposal and gate mechanism of M3-10: link it to issues, requirements, PRs, releases and approvals.

### M7-01.R1: App-level and suite-level changes each have their own gate
- **Type:** Requirement
- **Kind:** Functional
- **Principle:** Governed

**Acceptance criteria**
- [ ] **App-level** changes (requirements only) pass `approve-app-change`; **suite-level** changes (profile, adapters, rules, roles) pass `approve-suite-change`; the profile says who holds each.
- [ ] Approval authority comes from the responsibilities the profile assigns (for example "approve automatically under my role as change manager").

### M7-01.R2: Every release is traceable to its changes
- **Type:** Requirement
- **Kind:** Functional
- **Principle:** Governed
- **Source:** LIFECYCLE.md, CONSISTENCY.md

**Acceptance criteria**
- [ ] A Change links to its issues, requirements, PRs, releases and approvals.
- [ ] Every release lists the changes included.

### M7-01.R3: Self-approval only where the profile allows it, and always logged
- **Type:** Requirement
- **Kind:** Constraint
- **Principle:** Governed

**Acceptance criteria**
- [ ] Self-approval (`author-change` with an approval responsibility) is allowed only when the profile permits it as an informed choice, and is logged.

### M7-01.T1: Extend the Change contract and implement the app and suite gates
- **Type:** Task
- **Owning role:** application-developer
- **Responsibility:** build-app
- **Area:** core
- **Implements:** M7-01.R1, M7-01.R2, M7-01.R3

### M7-01.V1: App and suite changes take their own gates, and releases list their changes
- **Type:** Test
- **Verifies:** M7-01.R1, M7-01.R2
- **Test level:** Integration
- **Sample domains:** Both

An app-level change waits for `approve-app-change`, a suite-level change for `approve-suite-change`. A release lists both, each linked to its issue, requirement, PR and approval.

### M7-01.V2: Self-approval refused, then allowed and logged
- **Type:** Test
- **Verifies:** M7-01.R3
- **Test level:** Integration

An author approving their own change is refused; with the profile's informed choice it is allowed and logged.

## M7-02: Issue-driven change pipeline
- **Type:** Feature
- **Milestone:** Iteration 8 – Governance and change
- **Labels:** orchestration
- **Owning role:** change-controller
- **Layer:** Core
- **Depends on:** M7-01, M5-02
- **Context:** EXAMPLES.md (Example 4), CONSISTENCY.md

A user reports a change by chat → issue → Change Controller approval → team implements → tests → release candidate.

### M7-02.R1: An app-level change edits requirements only, and code is regenerated
- **Type:** Requirement
- **Kind:** Functional
- **Principle:** Layered
- **Source:** EXAMPLES.md (Example 4)

**Acceptance criteria**
- [ ] An app-level change runs end to end from chat to release candidate, editing requirements only, with code regenerated through the adapters.

### M7-02.R2: A release candidate differs only where the change says it should
- **Type:** Requirement
- **Kind:** Non-functional
- **Principle:** Adaptive
- **Source:** CONSISTENCY.md

**Acceptance criteria**
- [ ] Anything else is listed and either removed or raised as an informer.

### M7-02.R3: A suite-level adapter change regenerates every affected app without editing requirements
- **Type:** Requirement
- **Kind:** Constraint
- **Principle:** Layered

**Acceptance criteria**
- [ ] A suite-level adapter change regenerates and re-verifies every affected app without editing any requirement.

### M7-02.T1: Implement the issue-driven change pipeline
- **Type:** Task
- **Owning role:** application-developer
- **Responsibility:** build-app
- **Area:** core
- **Implements:** M7-02.R1, M7-02.R2, M7-02.R3

### M7-02.V1: "Add Nickname to Golfer Setup" end to end
- **Type:** Test
- **Verifies:** M7-02.R1, M7-02.R2
- **Test level:** End-to-end
- **Sample domains:** Both

With mock AI, an app-level change to each sample app (for example "Add Nickname to Golfer Setup", and an equivalent field on the business analysis sample) runs end to end. Only requirements files are edited; the structural comparison shows only intended and consequential differences.

### M7-02.V2: Suite-level adapter change regenerates every affected app
- **Type:** Test
- **Verifies:** M7-02.R3
- **Test level:** End-to-end
- **Sample domains:** Both
- **Technology profiles:** Both

Swap one adapter in a suite holding both sample apps; both regenerate and pass, and the requirements diff is empty.

## M7-03: Zero-code draft editing
- **Type:** Feature
- **Milestone:** Iteration 8 – Governance and change
- **Labels:** ux
- **Owning role:** ux-designer
- **Layer:** Core
- **Depends on:** M7-02, M5-07
- **Context:** EXAMPLES.md (Example 5)

Draft changes by instruction, view the draft app (using the M5-07 preview), and submit for approval.

### M7-03.R1: Anyone can draft, preview and submit a change without code
- **Type:** Requirement
- **Kind:** Functional
- **Principle:** Minimalistic
- **Source:** EXAMPLES.md (Example 5)

**Acceptance criteria**
- [ ] A change can be drafted by instruction, previewed and submitted for approval.
- [ ] Drafts are isolated from production and can be discarded.

### M7-03.T1: Implement draft editing on top of the preview
- **Type:** Task
- **Owning role:** ux-designer
- **Responsibility:** design-user-experience
- **Area:** core
- **Implements:** M7-03.R1

### M7-03.V1: Draft, preview, discard and submit
- **Type:** Test
- **Verifies:** M7-03.R1
- **Test level:** End-to-end
- **Sample domains:** Both

Draft a change by instruction and preview it; production is unchanged. Discard it, draft again, and submit; the change waits for approval.

## M7-04: Code-assisted editing and PR review
- **Type:** Feature
- **Milestone:** Iteration 8 – Governance and change
- **Labels:** devx
- **Owning role:** architect
- **Layer:** Core
- **Depends on:** M7-01, M2-04, M3-10
- **Context:** EXAMPLES.md (Examples 6, 7)

AI reviews pull requests against rules, offers to update the technology-free requirements (translating any technology in the change into requirement terms or an adapter change), and lets the human hand a module back to the AI developer role.

### M7-04.R1: Hand-written changes flow back into requirements, never technology into requirements
- **Type:** Requirement
- **Kind:** Functional
- **Principle:** Layered
- **Source:** EXAMPLES.md (Example 7), LAYERS.md

**Acceptance criteria**
- [ ] A pull request is reviewed against the rules.
- [ ] The reviewer offers a requirement update in technology-free terms, or an adapter change, for any technology in the change.

### M7-04.R2: Humans and AI can hand modules to each other, and ownership is recorded
- **Type:** Requirement
- **Kind:** Functional
- **Principle:** Role based
- **Source:** EXAMPLES.md (Examples 6, 7)

**Acceptance criteria**
- [ ] Ownership of each module (human or AI role) is recorded.
- [ ] A human can hand a module back to the AI developer role.

### M7-04.T1: Implement PR review, requirement back-translation and module ownership
- **Type:** Task
- **Owning role:** application-developer
- **Responsibility:** build-app
- **Area:** core
- **Implements:** M7-04.R1, M7-04.R2

### M7-04.T2: Propose a draft of Example 6
- **Type:** Task
- **Owning role:** business-analyst
- **Responsibility:** capture-requirements
- **Area:** root
- **Needs owner approval:** Yes
- **Implements:** M7-04.R2

Example 6 is currently "to be documented". Draft it for the owner to approve or rewrite, raised as a change, not merged directly.

### M7-04.V1: PR with technology is translated, and a module is handed back
- **Type:** Test
- **Verifies:** M7-04.R1, M7-04.R2
- **Test level:** Integration
- **Sample domains:** Both

A pull request that hard-codes a storage call gets a rule finding and an offered requirement or adapter change. A module is marked human-owned, then handed back to the AI role, and both changes are recorded.

## M7-05: Security challenge of changes and breach recording
- **Type:** Feature
- **Milestone:** Iteration 8 – Governance and change
- **Labels:** security
- **Owning role:** security-officer
- **Layer:** Core
- **Depends on:** M3-05, M7-01
- **Context:** SECURITY_MANAGEMENT.md, HI_PROCESS_BASED.md

Every change is security-reviewed; process breaches are recorded and need approval after the fact.

### M7-05.R1: Every change is security-reviewed, and every breach is approved after the fact
- **Type:** Requirement
- **Kind:** Non-functional
- **Principle:** Governed
- **Source:** SECURITY_MANAGEMENT.md, HI_PROCESS_BASED.md

**Acceptance criteria**
- [ ] Every change passes a security review (`review-security`), and the reviewer can challenge it (M3-05).
- [ ] Process breaches are recorded and need approval after the fact.
- [ ] An audit report shows challenges, breaches and approvals per release.

### M7-05.T1: Add security review to every change and the per-release audit report
- **Type:** Task
- **Owning role:** security-officer
- **Responsibility:** review-security
- **Area:** core
- **Implements:** M7-05.R1

### M7-05.V1: Audit report per release
- **Type:** Test
- **Verifies:** M7-05.R1
- **Owning role:** change-controller
- **Responsibility:** keep-change-record
- **Test level:** Integration
- **Sample domains:** Both

A release with one challenged change and one recorded breach shows both, with their approvals, in the audit report; the breach without approval blocks the report from closing.

---

## M8-01: Portal shell and shared master data
- **Type:** Feature
- **Milestone:** Iteration 9 – Suites, native and marketplace
- **Labels:** suite
- **Owning role:** architect
- **Layer:** Suite level
- **Depends on:** M5-02, M4-04
- **Context:** PORTAL_APPS.md

A suite shell with shared users, customers, suppliers and products, and per-app permissions.

### M8-01.R1: Apps in a suite share master data and sign-on, with per-app permissions
- **Type:** Requirement
- **Kind:** Functional
- **Principle:** Layered
- **Source:** PORTAL_APPS.md

**Acceptance criteria**
- [ ] Apps in a suite share users, customers, suppliers and products.
- [ ] Single sign-on across the suite, with per-app permissions.

### M8-01.T1: Build the portal shell and shared master data
- **Type:** Task
- **Owning role:** application-developer
- **Responsibility:** build-app
- **Area:** core
- **Implements:** M8-01.R1

### M8-01.V1: Two sample apps share master data and single sign-on
- **Type:** Test
- **Verifies:** M8-01.R1
- **Test level:** End-to-end
- **Sample domains:** Both

Sign in once and use both sample apps; a user added in one appears in the other; a permission granted in one app doesn't apply in the other.

## M8-02: Standalone app from a suite app
- **Type:** Feature
- **Milestone:** Iteration 9 – Suites, native and marketplace
- **Labels:** suite, native
- **Owning role:** architect
- **Layer:** Generated apps
- **Depends on:** M8-01, M6-03
- **Context:** NATIVE_APPS.md

### M8-02.R1: A suite app can run standalone with a synced offline copy
- **Type:** Requirement
- **Kind:** Functional
- **Principle:** Open
- **Source:** NATIVE_APPS.md

**Acceptance criteria**
- [ ] The owner can keep using suite master data or run standalone with a synced offline copy.
- [ ] Offline edits sync with documented conflict handling.

### M8-02.T1: Build the standalone option with offline sync
- **Type:** Task
- **Owning role:** application-developer
- **Responsibility:** build-app
- **Area:** adapters
- **Implements:** M8-02.R1

### M8-02.V1: Offline edits and a conflict sync as documented
- **Type:** Test
- **Verifies:** M8-02.R1
- **Test level:** End-to-end
- **Sample domains:** Both

## M8-03: Marketplace publication
- **Type:** Feature
- **Milestone:** Iteration 9 – Suites, native and marketplace
- **Labels:** publish
- **Owning role:** release-engineer
- **Layer:** Adapters
- **Depends on:** M6-04, M7-01
- **Context:** MARKETPLACE_APPS.md, EXAMPLES.md (Example 8)

Publish to Google Play first (others later, as adapters), only if owner policy allows and the publication gate is satisfied by whoever the profile names (by default, the owner confirms, as in Example 8).

### M8-03.R1: Nothing is published without a policy permit and an approved change
- **Type:** Requirement
- **Kind:** Constraint
- **Principle:** Governed
- **Source:** MARKETPLACE_APPS.md, EXAMPLES.md (Example 8)

**Acceptance criteria**
- [ ] Publication is blocked without a policy permit and an approved change.
- [ ] The publication gate names a responsibility, and its holder comes from the profile, not code.
- [ ] A store account or fee is raised as an informer, never assumed.

### M8-03.T1: Build the first store publication adapter and the publication gate
- **Type:** Task
- **Owning role:** release-engineer
- **Responsibility:** deploy-app
- **Area:** adapters
- **Implements:** M8-03.R1

### M8-03.V1: Publication blocked, then allowed by the profile's approver
- **Type:** Test
- **Verifies:** M8-03.R1
- **Test level:** Integration

Without a permit or approved change, publication is blocked. With both, it proceeds once the holder named in the profile approves. A store fee raises an informer.

## M8-04: Data exploitation and reporting
- **Type:** Feature
- **Milestone:** Iteration 9 – Suites, native and marketplace
- **Labels:** data
- **Owning role:** data-analyst
- **Layer:** Generated apps
- **Depends on:** M4-03, M4-04
- **Context:** DATA_EXPLOITATION.md

Secure ad hoc analysis, prescribed reports and scheduled statutory reports for humans and AI via the security layer, including speculative, AI-assisted exploration (asking questions of the data in plain language). Reports are built on measures and metrics defined first, in users' terms (`define-measures`).

### M8-04.R1: Reports and AI exploration respect row- and field-level security
- **Type:** Requirement
- **Kind:** Non-functional
- **Principle:** Governed
- **Source:** DATA_EXPLOITATION.md, SECURITY_MANAGEMENT.md

**Acceptance criteria**
- [ ] Ad hoc analysis, prescribed reports, scheduled statutory reports and AI exploration all go through the security layer.

### M8-04.R2: Every AI answer shows how it was derived
- **Type:** Requirement
- **Kind:** Functional
- **Principle:** Governed
- **Source:** DATA_EXPLOITATION.md

**Acceptance criteria**
- [ ] AI-generated answers show the query or calculation behind them and are marked as speculative where appropriate.

### M8-04.R3: Every measure has one agreed, technology-free definition
- **Type:** Requirement
- **Kind:** Functional
- **Principle:** Goal focused
- **Source:** DATA_EXPLOITATION.md

**Acceptance criteria**
- [ ] Measures and metrics an app or suite reports on are defined in users' terms (what is counted or calculated, from which data, over what period), with no technology terms, and pass the M2-04 rule.
- [ ] Every prescribed and scheduled report uses only defined measures, so the same measure gives the same answer in every report.
- [ ] Measure definitions are change-controlled through M2-06.
- [ ] A measure that needs data the app doesn't collect, or reporting that would need a separate data store, raises an informer (M3-09).

### M8-04.T1: Build reporting and AI exploration over the security layer
- **Type:** Task
- **Owning role:** data-analyst
- **Responsibility:** build-reports
- **Area:** adapters
- **Implements:** M8-04.R1, M8-04.R2

### M8-04.T2: Add measure definitions to the requirements language
- **Type:** Task
- **Owning role:** data-analyst
- **Responsibility:** define-measures
- **Area:** contracts
- **Implements:** M8-04.R3

This is a framework construct for any app's measures. The business analysis sample's own "measures and metrics" are app data in that sample, and are only test data for it.

### M8-04.V1: Reports and exploration hide what the viewer can't see, and show their working
- **Type:** Test
- **Verifies:** M8-04.R1, M8-04.R2
- **Test level:** Integration
- **Sample domains:** Both

A viewer restricted by row and field rules gets reports and AI answers without the hidden data; each AI answer includes its query or calculation and a speculative marker where appropriate.

### M8-04.V2: Reports use defined measures, and a missing-data measure raises an informer
- **Type:** Test
- **Verifies:** M8-04.R3
- **Test level:** Integration
- **Sample domains:** Both

Define one measure per sample domain (for example average score per fixture, requirements approved per month) and use it in two reports: both give the same figure. A report using an undefined calculation is refused. A measure needing data the app doesn't collect raises an informer. The definitions pass `quorfee check`.

---

## M9-01: In-app change request capture
- **Type:** Feature
- **Milestone:** Iteration 10 – Run, support and improve
- **Labels:** ux
- **Owning role:** support-technician
- **Layer:** Generated apps
- **Depends on:** M7-02
- **Context:** SELF_IMPROVING.md

An in-app AI widget capturing description, screenshot and context, creating an issue if permissions allow.

### M9-01.R1: Users can request a change from inside the app
- **Type:** Requirement
- **Kind:** Functional
- **Principle:** Adaptive
- **Source:** SELF_IMPROVING.md

**Acceptance criteria**
- [ ] The widget captures a description, screenshot and context, and creates an issue if the user's permissions allow.

### M9-01.R2: Screenshots never capture sensitive fields
- **Type:** Requirement
- **Kind:** Compliance
- **Principle:** Governed
- **Source:** SECURITY_MANAGEMENT.md

**Acceptance criteria**
- [ ] Screenshots redact fields marked sensitive.

### M9-01.T1: Build the in-app change request widget
- **Type:** Task
- **Owning role:** application-developer
- **Responsibility:** build-app
- **Area:** adapters
- **Implements:** M9-01.R1, M9-01.R2

### M9-01.V1: Change request with a redacted screenshot
- **Type:** Test
- **Verifies:** M9-01.R1, M9-01.R2
- **Test level:** End-to-end
- **Sample domains:** Both

A permitted user raises a request on a screen with a sensitive field: an issue is created with context and a screenshot in which the field is redacted. A user without permission can't create one.

## M9-02: Usage telemetry (opt-in)
- **Type:** Feature
- **Milestone:** Iteration 10 – Run, support and improve
- **Labels:** telemetry
- **Owning role:** privacy-compliance-officer
- **Layer:** Generated apps
- **Depends on:** M4-04
- **Context:** SELF_MEASURING.md

Feature-flagged, privacy-preserving usage telemetry stored where the owner chooses.

### M9-02.R1: Usage telemetry is off by default, privacy-preserving and stored where the owner chooses
- **Type:** Requirement
- **Kind:** Compliance
- **Principle:** Open
- **Source:** SELF_MEASURING.md, DATA_STORAGE.md

**Acceptance criteria**
- [ ] Off by default, behind a feature flag.
- [ ] The data collected is documented in a list.
- [ ] Stored only where the owner chooses.

### M9-02.T1: Build opt-in usage telemetry
- **Type:** Task
- **Owning role:** application-developer
- **Responsibility:** build-app
- **Area:** adapters
- **Implements:** M9-02.R1

### M9-02.V1: Telemetry off by default and matches the data list
- **Type:** Test
- **Verifies:** M9-02.R1
- **Test level:** Integration

A fresh app sends nothing. Switched on, it sends only what the data list names, to the owner's chosen store.

## M9-03: Exception and performance monitoring (opt-in)
- **Type:** Feature
- **Milestone:** Iteration 10 – Run, support and improve
- **Labels:** telemetry
- **Owning role:** support-technician
- **Layer:** Generated apps
- **Depends on:** M4-04
- **Context:** SELF_MONITORING.md

Collect errors and performance metrics with the same controls as M9-02.

### M9-03.R1: Monitoring has the same controls as telemetry, and scrubs personal data
- **Type:** Requirement
- **Kind:** Compliance
- **Principle:** Governed
- **Source:** SELF_MONITORING.md

**Acceptance criteria**
- [ ] Off by default, documented and stored where the owner chooses, as for M9-02.
- [ ] Personal data is scrubbed before storage.

### M9-03.T1: Build opt-in error and performance monitoring
- **Type:** Task
- **Owning role:** application-developer
- **Responsibility:** build-app
- **Area:** adapters
- **Implements:** M9-03.R1

### M9-03.V1: Personal data scrubbed before storage
- **Type:** Test
- **Verifies:** M9-03.R1
- **Test level:** Integration

An exception carrying an email address and a name is stored without them; monitoring is off by default.

## M9-04: Recommendation engine to change issues
- **Type:** Feature
- **Milestone:** Iteration 10 – Run, support and improve
- **Labels:** ai
- **Owning role:** support-technician
- **Layer:** Core
- **Depends on:** M9-02, M9-03, M7-02
- **Context:** SELF_MEASURING.md, SELF_MONITORING.md

Periodically analyse telemetry and raise evidence-backed change issues into the normal pipeline (`capture-feedback`).

### M9-04.R1: Recommendations are evidence-backed and not duplicated
- **Type:** Requirement
- **Kind:** Functional
- **Principle:** Adaptive
- **Source:** SELF_MEASURING.md, SELF_MONITORING.md

**Acceptance criteria**
- [ ] Each raised issue cites its data.
- [ ] Duplicates are merged.
- [ ] Issues enter the normal change pipeline (M7-02).

### M9-04.T1: Build the recommendation step
- **Type:** Task
- **Owning role:** application-developer
- **Responsibility:** build-app
- **Area:** core
- **Implements:** M9-04.R1

### M9-04.V1: Recommendations cite data and merge duplicates
- **Type:** Test
- **Verifies:** M9-04.R1
- **Test level:** Integration

Given telemetry with one repeated problem, one issue is raised, citing the data, into the change pipeline.

## M9-05: Application support workflow
- **Type:** Feature
- **Milestone:** Iteration 10 – Run, support and improve
- **Labels:** support
- **Owning role:** support-technician
- **Layer:** Roles
- **Depends on:** M7-02, M9-01
- **Context:** SUPPORTIVE.md, AI_ROLE_BASED.md (Support Technician), LIFECYCLE.md (Operation)

The Support Technician role gets a working queue (`support-users`, `manage-incidents`, `capture-feedback`): user questions and incidents from the in-app widget or chat are triaged, answered from the app's requirements and docs where possible, and turned into change issues when a fix is needed.

### M9-05.R1: Users get answers, and incidents become changes when a fix is needed
- **Type:** Requirement
- **Kind:** Functional
- **Principle:** Role based
- **Source:** SUPPORTIVE.md, LIFECYCLE.md (Operation)

**Acceptance criteria**
- [ ] Incidents and answers are logged and linked to any resulting change.

### M9-05.R2: Escalation to a human is set by the profile
- **Type:** Requirement
- **Kind:** Functional
- **Principle:** Governed
- **Source:** ETHOS.md (Governed)

**Acceptance criteria**
- [ ] The escalation path to a human is configurable in the profile.

### M9-05.T1: Build the support queue and escalation
- **Type:** Task
- **Owning role:** support-technician
- **Responsibility:** manage-incidents
- **Area:** roles
- **Implements:** M9-05.R1, M9-05.R2

### M9-05.V1: Question answered, incident escalated and turned into a change
- **Type:** Test
- **Verifies:** M9-05.R1, M9-05.R2
- **Test level:** Integration
- **Sample domains:** Both

A question is answered from the requirements and logged. An incident needing a fix is escalated to the human the profile names and becomes a change issue, linked to the incident.

## M9-06: Ongoing vulnerability management for deployed apps
- **Type:** Feature
- **Milestone:** Iteration 10 – Run, support and improve
- **Labels:** security
- **Owning role:** security-officer
- **Layer:** Generated apps
- **Depends on:** M5-06, M7-02
- **Context:** SECURITY_MANAGEMENT.md (Vulnerability Management), LIFECYCLE.md (Operation)

Scheduled dependency and vulnerability scanning of every deployed app after release (`manage-vulnerabilities`). Findings become security changes with severity, routed through the normal pipeline.

### M9-06.R1: Vulnerabilities in deployed apps become changes and patched releases
- **Type:** Requirement
- **Kind:** Non-functional
- **Principle:** Governed
- **Source:** SECURITY_MANAGEMENT.md (Vulnerability Management)

**Acceptance criteria**
- [ ] Every deployed app is scanned on a schedule; findings become security changes with severity.

### M9-06.R2: Expedited fixes are allowed only as the profile says, and recorded
- **Type:** Requirement
- **Kind:** Constraint
- **Principle:** Governed
- **Source:** HI_PROCESS_BASED.md

**Acceptance criteria**
- [ ] Critical fixes can use an expedited gate if the profile allows.
- [ ] Expedited fixes are recorded as procedure breaches if they skip normal gates.

### M9-06.T1: Build scheduled scanning and the expedited gate
- **Type:** Task
- **Owning role:** security-officer
- **Responsibility:** manage-vulnerabilities
- **Area:** core
- **Implements:** M9-06.R1, M9-06.R2

### M9-06.V1: Known-vulnerable dependency produces a patched release candidate
- **Type:** Test
- **Verifies:** M9-06.R1, M9-06.R2
- **Owning role:** tester
- **Test level:** End-to-end
- **Sample domains:** Both

A known-vulnerable dependency in a deployed sample app produces a change and a patched release candidate. Taking the expedited gate records a procedure breach.

## M9-07: Upgrade deployed apps when the framework changes
- **Type:** Feature
- **Milestone:** Iteration 10 – Run, support and improve
- **Labels:** lifecycle
- **Owning role:** release-engineer
- **Layer:** Generated apps
- **Depends on:** M4-02, M5-06, M1-01
- **Context:** DATA_MANAGEMENT.md, LIFECYCLE.md (Upgrade)

When a new Quorfee bundle, library or adapter version is released, assess each deployed app and raise an upgrade change. A library or adapter upgrade first changes the suite's pins (M2-08), which then reach each app through its own gate (M2-07.R4). Apply library and data migrations, and redeploy through the normal gates. How Quorfee runtime code, if any, is upgraded depends on the embedding model chosen in M0-04.

### M9-07.R1: Deployed apps can be upgraded with their data preserved
- **Type:** Requirement
- **Kind:** Functional
- **Principle:** Adaptive
- **Source:** LIFECYCLE.md (Upgrade), DATA_MANAGEMENT.md

**Acceptance criteria**
- [ ] An upgrade is raised as a change, migrates libraries and data, and redeploys through the normal gates, with no requirement edits.

### M9-07.R2: Owners can pin a version, and security fixes are flagged
- **Type:** Requirement
- **Kind:** Functional
- **Principle:** Open
- **Source:** ETHOS.md (Open)

**Acceptance criteria**
- [ ] Owners can pin a version and defer upgrades, with security fixes flagged.

### M9-07.T1: Build upgrade assessment, upgrade changes and version pinning
- **Type:** Task
- **Owning role:** release-engineer
- **Responsibility:** deploy-app
- **Area:** core
- **Implements:** M9-07.R1, M9-07.R2

### M9-07.V1: Upgrade N to N+1 with data preserved, and pinning
- **Type:** Test
- **Verifies:** M9-07.R1, M9-07.R2
- **Test level:** End-to-end
- **Sample domains:** Both
- **Technology profiles:** Both

A sample app on version N is upgraded to N+1 with data preserved. A pinned app is not upgraded, and a pending security fix is flagged to its owner.

## M9-08: Retirement and data retention
- **Type:** Feature
- **Milestone:** Iteration 10 – Run, support and improve
- **Labels:** lifecycle
- **Owning role:** release-engineer
- **Layer:** Generated apps
- **Depends on:** M5-06, M7-01
- **Context:** DATA_STORAGE.md, LIFECYCLE.md (Retirement)

Retire an app through an approved change: export the owner's data in an open format, apply the owner's retention rules, remove hosting, and archive the requirements, decision log and source.

### M9-08.R1: Retirement returns the owner's data and leaves nothing else behind
- **Type:** Requirement
- **Kind:** Compliance
- **Principle:** Open
- **Source:** LIFECYCLE.md (Retirement), DATA_STORAGE.md

**Acceptance criteria**
- [ ] Retirement happens only through an approved change.
- [ ] It leaves no hosted resources or data behind other than what the retention rules keep.
- [ ] Exported data is in an open format and can be re-imported into a new Quorfee app.

### M9-08.T1: Build retirement, export and archive
- **Type:** Task
- **Owning role:** release-engineer
- **Responsibility:** deploy-app
- **Area:** core
- **Implements:** M9-08.R1

### M9-08.V1: Retire a sample app and re-import its data
- **Type:** Test
- **Verifies:** M9-08.R1
- **Test level:** End-to-end
- **Sample domains:** Both

Retire a deployed sample app through an approved change: no hosted resources remain beyond the retention rules, and the export re-imports into a new app.

## M9-09: Live data operations
- **Type:** Feature
- **Milestone:** Iteration 10 – Run, support and improve
- **Labels:** data, lifecycle
- **Owning role:** database-administrator
- **Layer:** Adapters
- **Depends on:** M5-06, M4-02, M4-03, M3-09
- **Context:** DATA_STORAGE.md, DATA_MANAGEMENT.md, LIFECYCLE.md (Operation)

The Database Administrator's responsibility, `operate-database`, gets somewhere to work: the owner's live data is backed up, restorable and performant, through whichever storage adapter the profile selects.

### M9-09.R1: Live data is backed up and can be restored, tested
- **Type:** Requirement
- **Kind:** Non-functional
- **Principle:** Open
- **Source:** DATA_STORAGE.md

**Acceptance criteria**
- [ ] Every deployed app's data is backed up on a schedule the profile sets, to a location the owner chooses.
- [ ] Restores are tested on a schedule, and a failed restore test is reported.
- [ ] A release whose migration has no rollback, or that runs with no tested backup, is challenged.

### M9-09.R2: Backup and restore are expressed neutrally and done by the storage adapter
- **Type:** Requirement
- **Kind:** Constraint
- **Principle:** Layered
- **Source:** ADAPTERS.md, LAYERS.md

**Acceptance criteria**
- [ ] Backup and restore are part of the storage capability; each storage adapter implements them with the technology it wraps.
- [ ] Swapping the storage adapter changes no requirement and no backup schedule.

### M9-09.R3: Growth and performance limits are raised before they bite
- **Type:** Requirement
- **Kind:** Functional
- **Principle:** Adaptive
- **Source:** INFORMERS.md, INFORMED_CHOICE.md

**Acceptance criteria**
- [ ] Data size and performance are monitored against the storage adapter's declared limits.
- [ ] When growth will outrun the storage choice, or a hosting option carries a cost the owner hasn't chosen, an informer (M3-09) sets out the options.

### M9-09.T1: Add backup and restore to the storage capability contract
- **Type:** Task
- **Owning role:** architect
- **Responsibility:** guard-contracts
- **Area:** contracts
- **Implements:** M9-09.R2

### M9-09.T2: Implement backup, restore tests and limit monitoring in both reference storage adapters
- **Type:** Task
- **Owning role:** database-administrator
- **Responsibility:** operate-database
- **Area:** adapters
- **Implements:** M9-09.R1, M9-09.R2, M9-09.R3

### M9-09.V1: Back up, lose and restore a deployed sample app's data
- **Type:** Test
- **Verifies:** M9-09.R1, M9-09.R2
- **Test level:** End-to-end
- **Sample domains:** Both
- **Technology profiles:** Both

On both reference profiles, back up a deployed sample app, delete its data, restore it, and compare every record. Swap the storage adapter and confirm the schedule and requirements are unchanged. A release with a migration that has no rollback is challenged.

### M9-09.V2: Growth near a declared limit raises an informer
- **Type:** Test
- **Verifies:** M9-09.R3
- **Test level:** Integration
- **Technology profiles:** B (TypeScript/React)

Grow a sample app's data on the file-based adapter towards its declared size limit; an informer is raised with options before the limit is reached.

---

## M10-01: Security assessment of Quorfee itself
- **Type:** Feature
- **Milestone:** Iteration 11 – Harden and open up
- **Labels:** security
- **Owning role:** security-officer
- **Layer:** Quorfee project
- **Depends on:** M5-05
- **Context:** SECURITY_MANAGEMENT.md, SELF_APPLIED.md

Threat model, prompt-injection review (uploaded documents, issue text), supply-chain review, and fixes. Security covers Quorfee's own code and supply chain, not just the apps it helps build.

### M10-01.R1: Quorfee's own security findings are tracked to resolution or accepted by a named responsibility
- **Type:** Requirement
- **Kind:** Non-functional
- **Principle:** Governed
- **Source:** SECURITY_MANAGEMENT.md, ETHOS.md ("Quorfee applied to itself")

**Acceptance criteria**
- [ ] The threat model, prompt-injection review and supply-chain review are done.
- [ ] Findings are tracked with severity and resolved, or accepted by whoever holds `approve-security`.

### M10-01.T1: Assess Quorfee and fix findings
- **Type:** Task
- **Owning role:** security-officer
- **Responsibility:** review-security
- **Area:** docs
- **Implements:** M10-01.R1

### M10-01.V1: Findings review
- **Type:** Test
- **Verifies:** M10-01.R1
- **Owning role:** change-controller
- **Responsibility:** keep-change-record
- **Test level:** Inspection

Every finding has a severity and is either resolved (with its fix linked) or accepted (with the approver recorded).

## M10-02: Documentation and examples library
- **Type:** Feature
- **Milestone:** Iteration 11 – Harden and open up
- **Labels:** docs
- **Owning role:** architect
- **Layer:** Quorfee project
- **Depends on:** M8-01, M5-08
- **Context:** INDIVIDUALS.md, ORGANISATIONS.md

User guide, role/skill authoring guide, adapter authoring guide, and worked examples for organisation and individual owners, building on the M5-08 individual path check. The creative (game) example is deferred to the games stream.

### M10-02.R1: Organisations and individuals can each learn Quorfee from a worked example
- **Type:** Requirement
- **Kind:** Functional
- **Principle:** Minimalistic
- **Source:** INDIVIDUALS.md, ORGANISATIONS.md

**Acceptance criteria**
- [ ] User guide, role/skill authoring guide and adapter authoring guide exist.
- [ ] Worked examples exist for an organisation and an individual.
- [ ] The individual example works without any BPMN or corporate gates.

### M10-02.T1: Write the guides and worked examples
- **Type:** Task
- **Owning role:** support-technician
- **Responsibility:** support-users
- **Area:** docs
- **Implements:** M10-02.R1

### M10-02.V1: Follow the individual example
- **Type:** Test
- **Verifies:** M10-02.R1
- **Test level:** Demonstration

Follow the individual worked example from start to "here's your app" with no BPMN or corporate gate; check each guide exists and is linked from the README.

## M10-03: Release and versioning process
- **Type:** Feature
- **Milestone:** Iteration 11 – Harden and open up
- **Labels:** infra
- **Owning role:** release-engineer
- **Layer:** Quorfee project
- **Depends on:** M10-01
- **Context:** OPERATIONAL.md

Semantic versioning, signed releases, changelog and upgrade notes for the stack bundle.

### M10-03.R1: Bundle releases are versioned, signed and verified on upgrade
- **Type:** Requirement
- **Kind:** Non-functional
- **Principle:** Governed
- **Source:** SECURITY_MANAGEMENT.md

**Acceptance criteria**
- [ ] Releases follow semantic versioning, with a changelog and upgrade notes.
- [ ] Releases are signed, and `quorfee upgrade` verifies signatures.

### M10-03.T1: Set up signed, versioned bundle releases
- **Type:** Task
- **Owning role:** release-engineer
- **Responsibility:** maintain-pipeline
- **Area:** .github
- **Implements:** M10-03.R1

### M10-03.V1: Upgrade refuses an unsigned or tampered bundle
- **Type:** Test
- **Verifies:** M10-03.R1
- **Test level:** Integration

`quorfee upgrade` accepts a signed release and refuses an unsigned one and a tampered one.

---

## Deferred: games stream

Deferred by the owner on 13 December 2026. These are kept so the work isn't lost, not worked. They are not in the Feature / Requirement / Task / Test structure and use `###` headings with `G-` IDs, so they aren't loaded as issues. Whether the games stream becomes a branch of this repository or a separate fork is still open; when it starts, a Change brings these back with new IDs, in the same structure as the rest of the backlog.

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
