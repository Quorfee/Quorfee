# Quorfee glossary

One agreed definition for each term Quorfee uses. Where a term has its own document, the entry is a short summary and links to it, and that document wins if they ever disagree. The Vision documents ([ETHOS.md](../ETHOS.md) and those it lists) always win.

> Written for M0-01 (Feature issue M0-01, Task M0-01.T1). Owned by the Architect role (`guard-contracts`). Terms marked *provisional* depend on decisions not yet accepted: the role catalogue of M3-01 (the licensing decision of M0-04 was accepted on 15 December 2026). When those land, they update this file through the usual pull request. The decision records of M0-02 were accepted by the owner on 14 December 2026, and this file matches them.

The [architecture overview](ARCHITECTURE.md) shows how these terms fit together.

## The terms that draw the line

Two lines run through Quorfee: the **suite / app** line, and the **requirements / adapters** line. These terms are what keep them visible.

### Suite level
The slowly changing part of Quorfee, set up once and changed only through a [Change](#change): the [profile](#profile), [rules](#rule), [roles](#role), governance, [theme](#theme) and the [adapters](#adapter) the owner chose. Kept in the [suite repository](#suite-repository). See [ETHOS.md](../ETHOS.md) and [LAYERS.md](../LAYERS.md).

### App level
The fast-changing part, where the value is: an [app](#app)'s [requirements](#requirement), its [app memory](#app-memory), tests and generated code. An app inherits the suite level and may add to it, but never quietly overrides it ([SUITE_REPOSITORY.md](../SUITE_REPOSITORY.md)).

### Requirement
A goal or need written in the users' own language. It may name open standards and compliance goals (for example OAuth 2.0, WCAG, GDPR). It never names a product, vendor, framework or implementation, and never mentions tables, column types or *how* something is done. Changing technology changes no requirement. See principle 5 in [ETHOS.md](../ETHOS.md). Quorfee's own requirements follow the same rule (see [Quorfee's own backlog](#quorfees-own-backlog)).

### Requirements model
What the core reads an app's requirements into: a language-neutral document with a published schema under `contracts/`. Requirements are written as structured Markdown for people; adapters, checks and tests use the model, never the Markdown, so a change to how requirements are written never reaches an adapter. See [ADR 0002](../decisions/0002-requirements-language.md).

### Adapter
The piece that makes requirements work on one technology choice: a storage provider, data access, a UI framework, a host, an identity provider, a repository, an AI platform. It wraps existing technology rather than reinventing it, knows its own limits, and raises an [informer](#informer) when a need goes beyond them. Chosen at suite level and swappable without changing a requirement. An adapter meets one or more [capabilities](#capability). See [ADAPTERS.md](../ADAPTERS.md).

### Technology profile
The set of adapters a [profile](#profile) selects: in effect, the owner's technology choices for a suite. Swapping one adapter in it changes no requirement.

### Reference technology profile
One of the two technology profiles Quorfee uses to test itself: **A: .NET** and **B: TypeScript/React**. They prove adapters can be swapped. They are the owner's test choices, never defaults or recommendations ([SELF_APPLIED.md](../SELF_APPLIED.md), E3).

### Reference adapter
An adapter Quorfee provides as proof that a capability can be met, for example a repository adapter that wraps a distributed version control system. A proof, not a default ([SUITE_REPOSITORY.md](../SUITE_REPOSITORY.md)).

### Swap test
A test that proves the requirements / adapters line holds: changing an adapter changes no requirement, and the same requirements run on both [reference technology profiles](#reference-technology-profile) ([LAYERS.md](../LAYERS.md)).

### Feasibility spike
Feature M0-05: one set of technology-free requirements driving two stacks, built before Iteration 1 to test the approach. Its code is throwaway. The owner's decision on it is [Change 0005](../changes/0005-feasibility-spike-decision.md), and its report is in [spikes/feasibility/](../spikes/feasibility/REPORT.md).

### Informer
A message from any role, human or AI, saying that a technological or logical limit has been hit and a choice is needed. It sets out the limit, the options (including changing the need), the consequences of each, and a recommendation. See [INFORMERS.md](../INFORMERS.md).

### Informed choice
The approach when "it just works" isn't possible: the choice an [informer](#informer) asks for is made knowingly by whoever the profile names, and recorded like any other decision. A paid option is offered as a choice, never assumed. See [INFORMED_CHOICE.md](../INFORMED_CHOICE.md).

### It just works
The other half of that approach: [adapters](#adapter) hide the gap between needs and technology, so the user never needs to know it was there. The approach is always "it just works" or "informed choice", never "get the wallet out".

### Sample domain
A made-up business used only as test data, under `samples/`: the **golf society** and **business analysis**. A sample-domain concept never appears in Quorfee's core, contracts, roles or skills, and the business analysis sample is never used as Quorfee's own requirements or change records. See [EXAMPLES.md](../EXAMPLES.md) and [ISSUES.md](../ISSUES.md).

## Governance

### Owner
Whoever owns a suite or an app: an organisation, an individual or (later) a [creative](#creative-and-the-games-stream). These are the **owner types**, and the **areas** in [IDEAS.md](../IDEAS.md). The owner sets the terms for their apps, data and users, and decides through their profile who satisfies each gate. Quorfee's own owner owns Quorfee's own suite.

### Creative and the games stream
A creative is an owner whose work, such as games development, doesn't fit business processes like BPMN modelling ([CREATIVES.md](../CREATIVES.md)). Support for creatives is deferred to the **games stream**, a later, separate stream (possibly a branch or a fork). Until it starts, no game-specific features, owner types or adapters are built ([ISSUES.md](../ISSUES.md)).

### Profile
The owner's suite-level answers, captured once by the [setup interview](#setup-interview) and change-controlled after that: who they are, their governance, who fills each role, who satisfies each gate, their technology profile, rules and theme. Kept in the suite repository. Feature M2-02.

### Rule
A suite-level constraint the owner's apps must keep, such as "requirements contain no technology". Rules are machine-checkable where possible (`quorfee check`) and change-controlled like everything else. Feature M2-04. See [ORGANISATIONS.md](../ORGANISATIONS.md).

### Fact
A named value the core and adapters publish about a suite, an app or a change, with a schema: for example `storage.location`, `adapters.in-use` or `change.approvals`. A [rule](#rule)'s check compares facts with what the rule allows, so rules never need to know the technology behind them. See [ADR 0006](../decisions/0006-rules-expression.md).

### Change
The single way anything in Quorfee changes: apps, profiles, adapters, rules, processes, roles, skills and the Vision itself. A Change records what, why, who asked, who approved and its status, and passes the gate the profile sets. Quorfee's own Changes are in [changes/](../changes/). The record format is settled by M2-06.

### Change record
The written record of one [Change](#change).

### Decision log
The append-only, tamper-evident record of governance decisions (Changes, informed choices, challenges and their outcomes) kept in the repository it governs. Separate from [app memory](#app-memory). Feature M2-06.

### Gate
A point work must pass before moving on, such as a Lifecycle stage boundary or a pull request merge. A gate is bound to a [responsibility](#responsibility), never to a role name or to "a human". The profile decides who satisfies it, an AI role, a human or both. For individuals, most gates collapse into one quick confirmation. See [LIFECYCLE.md](../LIFECYCLE.md).

### Workflow
Two meanings, always qualified in use:
- **Development workflow:** the governed steps and gates by which roles take requirements to a finished app ([AI_WORKFLOW_BASED.md](../AI_WORKFLOW_BASED.md), Feature M3-03).
- **App workflow:** states, steps and approvals inside a generated app, defined as requirements and built into it ([WORKFLOW.md](../WORKFLOW.md), Feature M4-05). It is also one of the [concerns](#concern).

### Process
An agreed way of working that humans and AI roles both follow, defined formally and change-controlled like an app. Breaches are recorded, discussed and approved ([HI_PROCESS_BASED.md](../HI_PROCESS_BASED.md)).

### Decision record (ADR)
A record of one architecture decision: its options, their trade-offs, a recommendation and its status (proposed until the owner accepts it by approving its pull request). Quorfee's own are written in Feature M0-02.

### Challenge
A structured objection from one role to another actor, human or AI, who oversteps or acts riskily: "this shouldn't happen". It blocks the affected gate until the [arbiter](#arbiter) resolves it, and is recorded. Compare [informer](#informer): "a choice is needed". Feature M3-05.

### Arbiter
The designated role or human who resolves a [challenge](#challenge). Feature M3-05.

### Exception (to the principles)
A part of Quorfee's own design that looks like a break from its principles but is legitimate because it sits in the layer whose job it is, is declared, and is contained. Listed in [SELF_APPLIED.md](../SELF_APPLIED.md). Anything that fails the test is a [leak](#leak).

### Vision
[ETHOS.md](../ETHOS.md) and the documents it lists, including [Open Adaptation](#open-adaptation) and the [Licensing Intent](#licensing-intent). Settled; it changes only through an owner-approved [Change](#change).

### The seven principles
The principles in [ETHOS.md](../ETHOS.md), cited by number: 1 **Minimalistic**, 2 **Adaptive**, 3 **Open**, 4 **Governed**, 5 **Goal focused**, 6 **Role based** and 7 **Layered**. ETHOS.md holds their wording.

### Open Adaptation
The Vision's commitment to bake in today's good governance without freezing it, so the best tool for the job at the time can always be used, through [informed choice](#informed-choice). See [OPEN_ADAPTATION.md](../OPEN_ADAPTATION.md).

### Licensing Intent
The Vision's statement of what Quorfee's licence must deliver, in five points: open, with Quorfee as the root; credit always kept, with the intent carried forward; adapters respect the intent of the technology they wrap; providers' terms are respected; and no guarantees, no liability. It is not itself a licence. See [LICENSING_INTENT.md](../LICENSING_INTENT.md); Feature M0-04.

### Idea document
[README.md](../README.md), [IDEAS.md](../IDEAS.md), [EXAMPLES.md](../EXAMPLES.md) and each idea file (for example [CONSISTENCY.md](../CONSISTENCY.md)), as [ISSUES.md](../ISSUES.md) defines them. Working documents such as ISSUES.md, CLAUDE.md and the register in SELF_APPLIED.md are not idea documents. It expresses the owner's intent. Agents may propose changes to it but never edit it on their own. Some are still drafts pending owner approval, such as [LIFECYCLE.md](../LIFECYCLE.md) and [OPERATIONAL.md](../OPERATIONAL.md).

## Roles and actors

### Actor
Whoever does a piece of work: a human or an AI. Any role can be filled by either. [IDEAS.md](../IDEAS.md) groups the ideas about them as **Artificial Intelligence (AI)**: role, skill and workflow based, and **Human Intelligence (HI)**: responsibility, training and process based.

### Role
A distinct set of [responsibilities](#responsibility), with the skills to carry them out, defined as data (a role manifest). The owner decides who fills each role, human or AI, and can add, split, merge or rename roles. Roles can challenge and inform each other, but never do another role's job. The default roles are in [AI_ROLE_BASED.md](../AI_ROLE_BASED.md); Feature M3-01.

### Role group
One of three groups of roles: **Managerial** (approve and direct), **Supportive** (verify and sustain) and **Operational** (do the day-to-day work). They are groups of people and agents, not technical layers. See [MANAGERIAL.md](../MANAGERIAL.md), [SUPPORTIVE.md](../SUPPORTIVE.md), [OPERATIONAL.md](../OPERATIONAL.md).

### Responsibility
*Provisional until M3-01.* One thing a role is answerable for, with a stable id such as `build-app`, `verify-app` or `approve-security`. Gates and tool permissions bind to responsibilities, so roles can be reshaped without touching a workflow. The catalogue of responsibilities, with their [incompatible pairs](#separation-of-duties), will live in `contracts/responsibilities/`.

### Separation of duties
Some pairs of responsibilities are **incompatible**: one role or one actor must not hold both, for example building an app (`build-app`) and verifying it (`verify-app`). Holding an incompatible pair is rejected unless the owner records it as an informed choice. Feature M3-01.

### The `host` route
How an AI role's work goes to the AI tool the person is already using (through its [instruction pack](#instruction-pack) or the [chat tool server](#chat-tool-server)), with no key and no extra provider. It is a route in the core, not an adapter, and the one provider name the core may know. AI roles the profile doesn't assign to a provider use it. For [separation of duties](#separation-of-duties), two AI roles on the same provider and model, `host` included, count as one [actor](#actor). See [ADR 0007](../decisions/0007-ai-provider-abstraction.md).

### Skill
What a role uses to do its work: a method, known framework or technique (for example ITIL change management or BPMN process modelling for an AI role). Quorfee prefers enabling skills to long lists of prohibitions. For a human, skills come from training and are respected, not assigned. See [AI_SKILL_BASED.md](../AI_SKILL_BASED.md), [HI_TRAINING_BASED.md](../HI_TRAINING_BASED.md). Feature M3-02.

### Skill pack
A packaged, versioned set of skills a role can be given. Feature M3-02.

## Structure

### Layer
One of the parts of Quorfee that each own their own concerns: suite level, requirements, adapters, core, roles, samples and generated apps. Layers meet only through [contracts](#contract). See [LAYERS.md](../LAYERS.md).

### Leak
Anything that crosses a layer boundary other than through a declared contract, such as a product name in a requirement or a core-language type in a contract. A leak that seems necessary is raised as a challenge or an informer, never made quietly.

### Contract
The declared, versioned, change-controlled agreement where two layers meet: a plain, open, language-neutral format with a schema (never a type in the core's language). Examples: the [requirements model](#requirements-model), the profile, role manifests, the responsibility catalogue, the adapter interface, each capability and an app's [test interface](#test-interface). Every contract is a JSON Schema with its document, under `contracts/` ([ADR 0004](../decisions/0004-document-formats.md), [ADR 0008](../decisions/0008-quorfee-repository-layout.md)).

### Test interface
How tests drive an app: declared by each adapter for the apps it builds, in a language-neutral format, and versioned as a [contract](#contract), so the same test adapter keeps working between builds. Feature M4-03 (M4-03.R6), from [Change 0005](../changes/0005-feasibility-spike-decision.md).

### Capability
Something an app or suite needs from technology, stated without naming any: for example storage, hosting, identity, repository, or an AI provider. Each capability is a [contract](#contract) under `contracts/capabilities/`; an [adapter](#adapter) declares which capabilities it meets, and the core binds to capabilities, never to a particular adapter. See [ADR 0003](../decisions/0003-adapter-mechanism.md).

### Core (Quorfee core)
Quorfee's own engine: the CLI, checks, and the role and workflow engine. Written in .NET (an owner decision, [SELF_APPLIED.md](../SELF_APPLIED.md) E2), which must never leak out of it. Kept thin enough to be rewritten in weeks.

### Concern
One of the five technical concerns of every app: **Data Storage**, **Data Management**, **Security**, **User Interface** and **Workflow**. Each is stated as goals at app level and met by adapters. They are five of the seven Targets in [IDEAS.md](../IDEAS.md); the other two are [Form factor](#form-factor) (where an app runs) and [Data Exploitation](#data-exploitation) (built later, on top of the concerns).

A concern is not a [layer](#layer): a concern is part of every app, while a layer is a part of Quorfee with its own lane. (Earlier wording in some idea documents called the concerns "layers"; [Change 0006](../changes/0006-role-groups-lifecycle-concerns.md) changed it.)

### Data Exploitation
Turning an app's data into information and using it for decisions, from short-lived analysis to statutory reporting, with robust security. One of the Targets in [IDEAS.md](../IDEAS.md). See [DATA_EXPLOITATION.md](../DATA_EXPLOITATION.md); Feature M8-04.

### Area
Three meanings, always clear from context:
- **Repository area:** one of the separate parts of Quorfee's own code (`contracts/`, `core/`, `adapters/`, `roles/`, `skills/`, `workflows/`, `templates/`, `samples/`, `conformance/`, and the support areas `scripts/`, `spikes/` and `docs/`), with a dependency rule between them ([architecture](ARCHITECTURE.md), section 3; [ADR 0008](../decisions/0008-quorfee-repository-layout.md)).
- **Areas** in [IDEAS.md](../IDEAS.md): the [owner types](#owner) (organisations, individuals, creatives).
- **Area** of a Task in [ISSUES.md](../ISSUES.md): which part of the work a Task touches.

### Lifecycle
The stages every app (and every profile, rule, process, role and skill) moves through: Inception, Definition, Build, Verification, Release, Operation, Improvement, Upgrade, Retirement. Moving between stages passes a gate. See [LIFECYCLE.md](../LIFECYCLE.md) (draft).

## Repositories and starting points

### Repository
To Quorfee, anything that can keep full history with attribution, be shared with access the owner controls, hold a proposed change apart until it passes its gate, and be copied in full by its owner. It is a [capability](#capability), met by a repository adapter. See [SUITE_REPOSITORY.md](../SUITE_REPOSITORY.md).

### Neutral history format
The one language-neutral format every repository adapter can export to and import from: for each change in order, its id, its parent changes, who made it, when and why, and the files it changed; plus proposals and their state. It is how an owner can always take everything and leave, and how a suite moves between repository adapters with its history. See [ADR 0010](../decisions/0010-repository-capability.md).

### Purge
The removal of information revealed by accident, such as a credential, someone's personal details or confidential business news, from everything a suite holds, history included. Unlike deactivating or archiving, it leaves nothing to read. A purge is a gated [Change](#change) whose record never repeats what it removed, and an [informer](#informer) names every copy it couldn't reach. Feature M2-09, [ADR 0013](../decisions/0013-purging-recorded-history.md).

### Suite
A set of apps sharing one owner, profile, rules, roles, adapters and theme, and optionally a [portal](#portal) and [master data](#master-data).

### Suite repository
The repository that holds a suite's suite level, and may also hold its apps. Quorfee's own repository is Quorfee's first suite.

### App repository
A repository for one app, holding its requirements, memory, issues, change records, tests and code, with a pinned copy of what it inherits from its suite.

### Inheritance
How an app takes the suite level: one way, from suite to app, as a pinned copy stamped with the suite version and an integrity check. An app may add to it but never quietly override it.

### Pinned copy (`inherited.json`)
What a standalone app holds of its suite: the suite's files as they were at one suite version, under `.quorfee/inherited/`, with `inherited.json` recording the suite's id and version, every file's path and hash, and one hash over that list. `quorfee check` validates the app against the copy alone, so nothing needs the suite to be reachable. See [ADR 0009](../decisions/0009-suite-and-app-repository-layouts.md).

### Bundle (Quorfee bundle, stack bundle)
The installable package of Quorfee's skills, role definitions, workflows, schemas and templates. It holds no technology, adapter or profile answer. `quorfee init` installs it into a new suite repository, under `.quorfee/`. Its **manifest**, `bundle.json`, gives its id, version and every file's hash, with one integrity hash over the whole ([bundle contract](../contracts/bundle/README.md)). Feature M1-01.

### Instruction pack
An AI-platform adapter: the native instruction files for one AI development platform, telling it to use the Quorfee stack and pointing it to the bundle. It is how the chat [way in](#way-in) reaches Quorfee. Feature M1-03.

### Starter
A ready-made suite repository, generated from each bundle release, equivalent to a fresh `quorfee init`. Never a second source. Feature M2-08.

### Pin
The exact version of an adapter, and of the runtime, libraries and build tools it brings, recorded in the suite. Apps inherit the pins, so they build and run without Quorfee or the suite. A pin that can't be met raises an [informer](#informer) to whoever holds `recommend-adapters` rather than being worked around. Feature M2-08.

### Framework libraries
The libraries a generated app uses at run time, pinned and shipped with it: the libraries its adapters bring, under their own licences. No Quorfee runtime library ships in an app by default; one does only where a Feature needs it and the owner approves, pinned and Apache 2.0, so the app can keep it or replace it without Quorfee ([ADR 0012](../decisions/0012-licensing-and-embedding.md), the embedding model). Someone changing an app by hand works with them, as in Example 7 of [EXAMPLES.md](../EXAMPLES.md). They never hold a requirement.

### Setup interview
The conversation that captures an owner's profile, once, at suite level, in the Inception stage. A major re-inception is a new suite, migrated from the original. Also called the profile interview. Feature M2-01.

## Apps and what they reach

### App
An application built with Quorfee, owned entirely by its owner, code and data included. A generated app never needs Quorfee to run or be maintained.

### Way in
How someone reaches Quorfee: **chat** (an AI chat tool), the **CLI** (`quorfee`), a **bot** (through the chat tool server) and the **browser** way in for non-developers. Features M1-02, M1-03, M1-04 and M5-07.

### Chat tool server
The part of the core that exposes what Quorfee can do as tools any chat client or bot can call, plus a simple chat endpoint. Feature M1-04.

### Form factor
Where an app runs: web, progressive web app, desktop (Windows, Linux, macOS) or mobile (Android, iOS). Which form factors an app targets is the owner's choice, not a technical limitation. See [FORM_FACTOR.md](../FORM_FACTOR.md).

### Portal
A suite's shared shell that brings its apps together, with single sign-on and shared [master data](#master-data). See [PORTAL_APPS.md](../PORTAL_APPS.md).

### Master data
Data shared across the apps of a suite, such as user accounts, customers, suppliers and products. A standalone app can keep using the suite's master data or a standalone copy of it. See [PORTAL_APPS.md](../PORTAL_APPS.md), [NATIVE_APPS.md](../NATIVE_APPS.md).

### Native app
An app built to run standalone on a platform (for example a Windows executable or an Android package), outside a portal. See [NATIVE_APPS.md](../NATIVE_APPS.md).

### Marketplace app
A native app published to an app store or marketplace, if the owner's policy allows. See [MARKETPLACE_APPS.md](../MARKETPLACE_APPS.md).

### Self-measuring, self-monitoring and self-improving
The three abilities in [IDEAS.md](../IDEAS.md), each only where permissions allow. A **self-measuring** app collects usage telemetry, and a **self-monitoring** app collects exception and performance telemetry, when the feature is enabled. Both use it to recommend changes. A **self-improving** app lets its users request changes from inside it. Every recommendation or request goes through the usual development process. See [SELF_MEASURING.md](../SELF_MEASURING.md), [SELF_MONITORING.md](../SELF_MONITORING.md) and [SELF_IMPROVING.md](../SELF_IMPROVING.md); Features M9-01 to M9-04.

### Theme
A suite's look, from its branding, as design tokens every app follows on every form factor. Feature M2-05. See [USER_INTERFACE.md](../USER_INTERFACE.md).

## Consistency and memory

### App memory
The decisions made while building an app that the requirements don't cover, kept in the app repository so the next build keeps them. It has two parts ([Change 0005](../changes/0005-feasibility-spike-decision.md), M2-06.R3):
- the **technology-free decisions** (layout, wording, field order, defaults), recorded in terms users see, including the [structure of each screen](#structural-comparison);
- each adapter's **technology state**: its schema and migration history, data format version, and the names in any interface it exposes. It stays in the adapter's layer, never in the requirements.

Kept apart from the [decision log](#decision-log). See [CONSISTENCY.md](../CONSISTENCY.md).

### Changing and rebuilding an app
A change to an app's requirements is built as a change to the app as it is, keeping its memory and its adapters' technology state. **Rebuilding** an app from nothing (on a new technology, or because the app was lost) is an [informed choice](#informed-choice), with a [declared conversion](#declared-conversion) of its data as one option. M5-02.R6, from [Change 0005](../changes/0005-feasibility-spike-decision.md).

### Declared conversion
A stated way of carrying an app's existing data into a rebuilt app. With one, the rebuilt app opens the data with nothing lost; without one, the rebuild is refused and an informer is raised. Feature M4-02 (M4-02.V3).

### Structural comparison
Comparing what people see in a new build (each screen's actions, labels, hints, headings, navigation and addresses) with the structure recorded at the last release, to find differences nobody asked for. M5-04.R2.

### Intended difference
A difference between the released app and a new build that the change asked for. It goes ahead.

### Consequential difference
A necessary knock-on effect of a change, with the reason given. It goes ahead.

### Incidental difference
A difference that is an artefact of how a build happened to be made. It is removed, or, if a role thinks it is a real improvement, raised as an informer.

## Quorfee's own backlog

These describe how Quorfee itself is planned. See [ISSUES.md](../ISSUES.md) and [backlog/README.md](../backlog/README.md).

### Feature
A planned outcome, with its own spec file in `backlog/features/` and a GitHub issue.

### Task
One piece of work towards a Feature, as a GitHub issue that is a sub-issue of it.

### Test (backlog)
A check that a Requirement in a Feature's spec is met. Owned by the Tester role by default, or by the role the spec names (for example M0-01.V1 is by the Business Analyst).

### Iteration (milestone)
A planned stage of Quorfee's development, held as the issue's milestone. Iterations are grouped into phases: Foundations, Set up a suite, Define an app, and Build and run.

### Definition of done
What every pull request must show before it merges: tests, doc updates, no secrets, no leaks between layers, and a note for the Security Officer where security is touched. M0-03 puts it into the pull request template.
