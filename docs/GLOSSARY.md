# Quorfee glossary

One agreed definition for each term Quorfee uses. Where a term has its own document, the entry is a short summary and links to it, and that document wins if they ever disagree. The Vision documents ([ETHOS.md](../ETHOS.md) and those it lists) always win.

> Written for M0-01 (Feature issue M0-01, Task M0-01.T1). Owned by the Architect role (`guard-contracts`). Terms marked *provisional* depend on decisions not yet accepted: the decision records of M0-02 and the role catalogue of M3-01. When those land, they update this file through the usual pull request.

The [architecture overview](ARCHITECTURE.md) shows how these terms fit together.

## The terms that draw the line

Two lines run through Quorfee: the **suite / app** line, and the **requirements / adapters** line. These terms are what keep them visible.

### Suite level
The slowly changing part of Quorfee, set up once and changed only through a [Change](#change): the [profile](#profile), [rules](#rule), [roles](#role), governance, [theme](#theme) and the [adapters](#adapter) the owner chose. Kept in the [suite repository](#suite-repository). See [ETHOS.md](../ETHOS.md) and [LAYERS.md](../LAYERS.md).

### App level
The fast-changing part, where the value is: an [app](#app)'s [requirements](#requirement), its [app memory](#app-memory), tests and generated code. An app inherits the suite level and may add to it, but never quietly overrides it ([SUITE_REPOSITORY.md](../SUITE_REPOSITORY.md)).

### Requirement
A goal or need written in the users' own language. It may name open standards and compliance goals (for example OAuth 2.0, WCAG, GDPR). It never names a product, vendor, framework or implementation, and never mentions tables, column types or *how* something is done. Changing technology changes no requirement. See principle 5 in [ETHOS.md](../ETHOS.md). Quorfee's own requirements follow the same rule (see [Quorfee's own backlog](#quorfees-own-backlog)).

### Adapter
The piece that makes requirements work on one technology choice: a storage provider, data access, a UI framework, a host, an identity provider, a repository, an AI platform. It wraps existing technology rather than reinventing it, knows its own limits, and raises an [informer](#informer) when a need goes beyond them. Chosen at suite level and swappable without changing a requirement. An adapter meets one or more [capabilities](#capability). See [ADAPTERS.md](../ADAPTERS.md).

### Technology profile
The set of adapters a [profile](#profile) selects: in effect, the owner's technology choices for a suite. Swapping one adapter in it changes no requirement.

### Reference technology profile
One of the two technology profiles Quorfee uses to test itself: **A: .NET** and **B: TypeScript/React**. They prove adapters can be swapped. They are the owner's test choices, never defaults or recommendations ([SELF_APPLIED.md](../SELF_APPLIED.md), E3).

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
Whoever owns a suite or an app: an organisation, an individual or (later) a creative. The owner sets the terms for their apps, data and users, and decides through their profile who satisfies each gate. Quorfee's own owner owns Quorfee's own suite.

### Profile
The owner's suite-level answers, captured once by the [setup interview](#setup-interview) and change-controlled after that: who they are, their governance, who fills each role, who satisfies each gate, their technology profile, rules and theme. Kept in the suite repository. Feature M2-02.

### Rule
A suite-level constraint the owner's apps must keep, such as "requirements contain no technology". Rules are machine-checkable where possible (`quorfee check`) and change-controlled like everything else. Feature M2-04. See [ORGANISATIONS.md](../ORGANISATIONS.md).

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

### Challenge
A structured objection from one role to another actor, human or AI, who oversteps or acts riskily: "this shouldn't happen". It blocks the affected gate until the arbiter resolves it, and is recorded. Compare [informer](#informer): "a choice is needed". Feature M3-05.

### Exception (to the principles)
A part of Quorfee's own design that looks like a break from its principles but is legitimate because it sits in the layer whose job it is, is declared, and is contained. Listed in [SELF_APPLIED.md](../SELF_APPLIED.md). Anything that fails the test is a [leak](#leak).

### Vision
[ETHOS.md](../ETHOS.md) and the documents it lists. Settled; it changes only through an owner-approved [Change](#change).

### Idea document
Any other root document (for example [IDEAS.md](../IDEAS.md), [CONSISTENCY.md](../CONSISTENCY.md)). It expresses the owner's intent. Agents may propose changes to it but never edit it on their own. Some are still drafts pending owner approval, such as [LIFECYCLE.md](../LIFECYCLE.md) and [OPERATIONAL.md](../OPERATIONAL.md).

## Roles and actors

### Actor
Whoever does a piece of work: a human or an AI. Any role can be filled by either.

### Role
A distinct set of [responsibilities](#responsibility), with the skills to carry them out, defined as data (a role manifest). The owner decides who fills each role, human or AI, and can add, split, merge or rename roles. Roles can challenge and inform each other, but never do another role's job. The default roles are in [AI_ROLE_BASED.md](../AI_ROLE_BASED.md); Feature M3-01.

### Role group
One of three groups of roles: **Managerial** (approve and direct), **Supportive** (verify and sustain) and **Operational** (do the day-to-day work). They are groups of people and agents, not technical layers. See [MANAGERIAL.md](../MANAGERIAL.md), [SUPPORTIVE.md](../SUPPORTIVE.md), [OPERATIONAL.md](../OPERATIONAL.md).

### Responsibility
*Provisional until M3-01.* One thing a role is answerable for, with a stable id such as `build-app`, `verify-app` or `approve-security`. Gates and tool permissions bind to responsibilities, so roles can be reshaped without touching a workflow. The catalogue of responsibilities, with their [incompatible pairs](#separation-of-duties), will live in `contracts/responsibilities/`.

### Separation of duties
Some pairs of responsibilities are **incompatible**: one role or one actor must not hold both, for example building an app (`build-app`) and verifying it (`verify-app`). Holding an incompatible pair is rejected unless the owner records it as an informed choice. Feature M3-01.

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
*Provisional until M0-02.* The declared, versioned, change-controlled agreement where two layers meet: a plain, open, language-neutral format with a schema (never a type in the core's language). Examples: the requirements language, the profile, role manifests, the responsibility catalogue, the adapter interface and each capability. Contracts will live in `contracts/`.

### Capability
*Provisional until M0-02.* Something an app or suite needs from technology, stated without naming any: for example storage, hosting, identity, repository, or an AI provider. Each capability is a [contract](#contract) under `contracts/capabilities/`; an [adapter](#adapter) declares which capabilities it meets, and the core binds to capabilities, never to a particular adapter.

### Core (Quorfee core)
Quorfee's own engine: the CLI, checks, and the role and workflow engine. Written in .NET (an owner decision, [SELF_APPLIED.md](../SELF_APPLIED.md) E2), which must never leak out of it. Kept thin enough to be rewritten in weeks.

### Concern
One of the technical concerns of an app: **Data Storage**, **Data Management**, **Security**, **User Interface** and **Workflow**. Each is stated as goals at app level and met by adapters. See the Targets in [IDEAS.md](../IDEAS.md).

### Lifecycle
The stages every app (and every profile, rule, process, role and skill) moves through: Inception, Definition, Build, Verification, Release, Operation, Improvement, Upgrade, Retirement. Moving between stages passes a gate. See [LIFECYCLE.md](../LIFECYCLE.md) (draft).

## Repositories and starting points

### Repository
To Quorfee, anything that can keep full history with attribution, be shared with access the owner controls, hold a proposed change apart until it passes its gate, and be copied in full by its owner. It is a [capability](#capability), met by a repository adapter. See [SUITE_REPOSITORY.md](../SUITE_REPOSITORY.md).

### Suite
A set of apps sharing one owner, profile, rules, roles, adapters and theme, and optionally a [portal](#portal) and [master data](#master-data).

### Suite repository
The repository that holds a suite's suite level, and may also hold its apps. Quorfee's own repository is Quorfee's first suite.

### App repository
A repository for one app, holding its requirements, memory, issues, change records, tests and code, with a pinned copy of what it inherits from its suite.

### Inheritance
How an app takes the suite level: one way, from suite to app, as a pinned copy stamped with the suite version and an integrity check. An app may add to it but never quietly override it.

### Bundle (Quorfee bundle)
The installable package of Quorfee's skills, role definitions, workflows, schemas and templates. It holds no technology, adapter or profile answer. `quorfee init` installs it into a new suite repository. Feature M1-01.

### Starter
A ready-made suite repository, generated from each bundle release, equivalent to a fresh `quorfee init`. Never a second source. Feature M2-08.

### Pin
The exact version of an adapter, and of the libraries it brings, recorded in the suite. Apps inherit the pins, so they build and run without Quorfee or the suite. Feature M2-08.

### Setup interview
The conversation that captures an owner's profile, once, at suite level. Also called the profile interview. Feature M2-01.

## Apps and what they reach

### App
An application built with Quorfee, owned entirely by its owner, code and data included. A generated app never needs Quorfee to run or be maintained.

### Way in
How someone reaches Quorfee: **chat** (an AI chat tool), the **CLI** (`quorfee`), a **bot** (through the chat tool server) and the **browser** way in for non-developers. Features M1-02, M1-03, M1-04 and M5-07.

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

### Theme
A suite's look, from its branding, as design tokens every app follows on every form factor. Feature M2-05. See [USER_INTERFACE.md](../USER_INTERFACE.md).

## Consistency and memory

### App memory
The decisions made while building an app that the requirements don't cover (layout, wording, field order, defaults), written down in the app repository so the next build keeps them. Recorded in technology-free terms where users see them; technology choices stay with the adapter that made them. Kept apart from the [decision log](#decision-log). See [CONSISTENCY.md](../CONSISTENCY.md).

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
A check that a Requirement in a Feature's spec is met, owned by the Tester role.

### Iteration (milestone)
A planned stage of Quorfee's development, held as the issue's milestone. Iterations are grouped into phases: Foundations, Set up a suite, Define an app, and Build and run.

### Definition of done
What every pull request must show before it merges: tests, doc updates, no secrets, no leaks between layers, and a note for the Security Officer where security is touched. M0-03 puts it into the pull request template.
