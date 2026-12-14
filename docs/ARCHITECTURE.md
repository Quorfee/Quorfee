# Quorfee architecture overview

One picture of how Quorfee fits together, so every later decision uses the same words. Terms are defined in the [glossary](GLOSSARY.md).

> Written for M0-01 (Task M0-01.T2). Owned by the Architect role (`guard-contracts`). This is an overview, not a decision: the repository layout, the dependency rule and the contract formats are settled by the decision records in [decisions/](../decisions/README.md), accepted by the owner on 14 December 2026. Where those differ, this document is updated to match them.

Quorfee is a framework, not an app ([ETHOS.md](../ETHOS.md)). Everything below is about keeping two lines visible and keeping each [layer](GLOSSARY.md#layer) in its own lane ([LAYERS.md](../LAYERS.md)):

- the **suite / app line**: what is set up once and changes slowly, against what changes every day;
- the **requirements / adapters line**: what users need, in their own words, against how one technology meets it.

## 1. The big picture

The two lines are drawn as two axes. Left to right: the ways in, Quorfee, then the **suite level** and the **app level**. Within each level, the **technology-free** side is on the left and the **technology** side on the right. No arrow runs from a technology side into a technology-free side.

```mermaid
flowchart LR
  subgraph WAYS["Ways in"]
    direction TB
    CHAT["Chat<br/>(AI chat tool, through an instruction pack)"]
    CLI["CLI<br/>quorfee"]
    BOT["Bot<br/>(chat tool server)"]
    WEB["Browser way in<br/>(non-developers)"]
  end

  subgraph QUORFEE["Quorfee"]
    direction TB
    CORE["Quorfee core<br/>role and workflow engine,<br/>checks, CLI"]
    TEAM["The team: roles<br/>human or AI<br/>Managerial · Supportive · Operational"]
    CORE <--> TEAM
  end

  subgraph SUITE["Suite level · slowly changing · suite repository"]
    direction TB
    subgraph SFREE["Technology-free"]
      PROFILE["Profile<br/>governance, who fills each role,<br/>who satisfies each gate"]
      RULES["Rules"]
      THEME["Theme"]
      LOG["Decision log"]
    end
    subgraph STECH["Technology"]
      ADAPTERS["Adapters, pinned with their<br/>runtime, libraries and build tools<br/>(the technology profile)"]
    end
  end

  subgraph APP["App level · fast changing · suite or app repository"]
    direction TB
    subgraph AFREE["Technology-free"]
      REQS["Requirements<br/>users' language, no technology"]
      MEMORY["App memory: decisions<br/>and screen structure"]
      TESTS["Tests"]
    end
    subgraph ATECH["Technology · the generated app, owned by the owner"]
      STATE["App memory: each adapter's<br/>technology state (schema,<br/>migrations, data format)"]
      CODE["Code, schema, migrations,<br/>UI, pipeline, test interface"]
      LIBS["Framework libraries<br/>pinned, shipped with the app"]
      FF["Form factors<br/>web · progressive web app ·<br/>desktop · mobile"]
    end
  end

  GUARD["Requirements owner<br/>(capture-requirements)<br/>and quorfee check"]

  WAYS --> CORE
  CORE -- reads --> SUITE
  TEAM -- "proposes a Change" --> SUITE
  TEAM -- "requirements Changes" --> GUARD
  GUARD -- "writes, in users' language" --> REQS
  TEAM -- "records decisions,<br/>through a gated Change" --> MEMORY
  TEAM -- "derives, through a gated Change<br/>(derive-tests)" --> TESTS
  TEAM -- "builds, through a gated Change" --> ATECH
  SFREE -. "inherited, one way, pinned" .-> AFREE
  STECH -. "pins inherited, one way" .-> ATECH
  REQS == "consumed by" ==> ADAPTERS
  ADAPTERS == "produce and keep" ==> STATE
  ADAPTERS == "produce" ==> CODE
  CODE --> LIBS
  CODE --> FF
  TESTS -- "drive the app through<br/>its test interface" --> CODE
```

How to read it:

- **Ways in.** Chat, the CLI, a bot and the browser way in all reach the same core. None of them is privileged, and none adds its own rules.
- **The core** runs the role and workflow engine and the checks. It reads the suite level to know who does what and which gates apply. It doesn't hold any app technology ([SELF_APPLIED.md](../SELF_APPLIED.md), E1 and E2).
- **The team** does the work, through the core. Every change it makes is a [Change](GLOSSARY.md#change) that passes the gate the profile sets. Changes to requirements go through the role that owns them, and `quorfee check` looks for technology in them. Tests are derived by the role that holds `derive-tests`, and building roles record their decisions in the app memory.
- **The two lines are separate.** The suite level has a technology side too (the pinned adapters), and the app level has one (the generated app and each adapter's [technology state](GLOSSARY.md#app-memory)). Inheritance keeps to its side: profile, rules and theme reach the app's technology-free side, and pins reach its technology side.
- **Generated apps** belong to the owner, and the framework libraries they use are pinned and shipped with them. An app never needs Quorfee or the suite to run or be maintained.

## 2. Technology flows one way

The arrows from requirements to generated code go one way only. There is no arrow back.

```mermaid
flowchart LR
  subgraph APPLEVEL["App level"]
    REQ["Requirement<br/>'Members can sign in<br/>with their existing account,<br/>OAuth 2.0 compliant'"]
  end

  subgraph SUITELEVEL["Suite level"]
    PROF["Profile selects<br/>the technology profile"]
    A1["Adapter for<br/>technology choice 1"]
    A2["Adapter for<br/>technology choice 2"]
    PROF --> A1
    PROF -. "swap: no requirement changes" .-> A2
  end

  GEN["Generated app"]
  INF["Informer<br/>'a choice is needed'"]
  OWNER["Whoever the profile names<br/>decides, and it is recorded"]

  REQ ==> A1
  REQ -.-> A2
  A1 ==> GEN
  A1 -- "limit hit" --> INF
  BA["Requirements owner<br/>(capture-requirements)"]

  INF --> OWNER
  OWNER -- "changes the need" --> BA
  BA -- "a Change to the requirement,<br/>in users' language" --> REQ
  OWNER -- "or changes the technology<br/>(a suite-level Change)" --> PROF
```

- A requirement states a goal. An adapter decides how one technology meets it. Swapping the adapter changes no requirement.
- Nothing in an adapter, the core or a generated app writes into a requirement. When an adapter hits a limit, it doesn't bend the requirement to fit: it raises an [informer](GLOSSARY.md#informer), and a person or role chooses. If the need changes, it changes through a Change written in the users' language, by the role that owns requirements (the Business Analyst, accepted by the Product Owner). The technology never reaches the requirement.
- The Business Analyst guards the requirements layer and challenges any technology that creeps in. `quorfee check` finds the leaks it can detect, and [swap tests](GLOSSARY.md#swap-test) prove the line holds.

### When someone changes the code by hand

Someone can also change a generated app's code directly, in the code-assisted way of working ([EXAMPLES.md](../EXAMPLES.md), Example 7; Feature M7-04). The change still reaches the requirements only in users' terms:

```mermaid
flowchart LR
  H["Someone edits the code<br/>in the app repository"]
  PR["Pull request,<br/>reviewed against the rules"]
  OFFER["The reviewer offers<br/>the split"]
  BA["Requirements owner<br/>(capture-requirements)"]
  TECH["Architect (recommend-adapters)<br/>or the building role"]
  REQ["Requirement<br/>(a Change, users' language)"]
  AD["Adapter (a suite-level Change)<br/>or the app's technology state"]

  H --> PR --> OFFER
  OFFER -- "what users can now do" --> BA --> REQ
  OFFER -- "how it is done" --> TECH --> AD
```

The reviewer offers the split (M7-04). The technology in the edit never goes into a requirement. What it changes for users becomes a requirement Change, through the requirements owner. How it does it becomes an adapter change, a suite-level Change through the architect, or stays in the app's technology state with the building role.

## 3. Repository areas and the dependency rule

Quorfee's own code is kept in separate areas, so no layer can lean on another except through a contract. The areas and the rule below are settled by [ADR 0008](../decisions/0008-quorfee-repository-layout.md), which wins if they ever disagree, and M0-03 enforces the rule in CI.

```mermaid
flowchart TB
  CONTRACTS["contracts/<br/>language-neutral schemas:<br/>requirements model, profile,<br/>role manifests, responsibilities,<br/>adapter interface, capabilities"]
  CORE["core/<br/>the engine, CLI and tool server<br/>(.NET, kept inside)"]
  ADAPTERS["adapters/<br/>any language, out of process"]
  ROLES["roles/<br/>role manifests"]
  SKILLS["skills/<br/>skill packs"]
  WORKFLOWS["workflows/<br/>workflow patterns"]
  TEMPLATES["templates/<br/>what the bundle installs"]
  SAMPLES["samples/<br/>golf society, business analysis,<br/>test profiles"]
  CONFORMANCE["conformance/<br/>black-box tests of the<br/>CLI and tool server"]

  CORE --> CONTRACTS
  ADAPTERS --> CONTRACTS
  ROLES --> CONTRACTS
  ROLES -- "skills by id" --> SKILLS
  SKILLS --> CONTRACTS
  WORKFLOWS -- "responsibilities by id" --> CONTRACTS
  TEMPLATES --> CONTRACTS
  SAMPLES --> CONTRACTS
  CONFORMANCE --> CONTRACTS
  CORE -. "tests read as test input" .-> SAMPLES
  ADAPTERS -. "tests read as test input" .-> SAMPLES
  CONFORMANCE -. "reads as test input" .-> SAMPLES
  CONFORMANCE -. "runs the built CLI as a black box" .-> CORE
```

A solid arrow means "may depend on". A dotted arrow means a test may read the other area as data, or run what it builds, without referencing its code or shipping anything from it. **Depends on** means names a path in, references, imports, includes or builds from. The rule:

| Area | May depend on | Must never depend on |
|---|---|---|
| `contracts/` | nothing | anything else |
| `core/` | `contracts/`; its tests may read `samples/` as test input | `adapters/`, `roles/`, `skills/`, `workflows/`, `templates/`; never ships anything from `samples/` |
| `adapters/` | `contracts/`; each adapter only on itself; its tests may read `samples/` as test input | `core/`, any other adapter, `roles/`, `skills/`, `workflows/`; never ships anything from `samples/` |
| `roles/` | `contracts/`, `skills/` (by id) | `core/`, `adapters/`, `samples/` |
| `skills/` | `contracts/` | `core/`, `adapters/`, `roles/`, `samples/` |
| `workflows/` | `contracts/`, responsibilities by id | `core/`, `adapters/`, role ids, `samples/` |
| `templates/` | `contracts/` | `core/`, `adapters/`, `samples/` |
| `samples/` | `contracts/`; the test profiles in `samples/profiles/` name adapter ids and their pinned versions, as data | any code in `core/` or `adapters/`. Nothing depends on `samples/` except as test input |
| `conformance/` | `contracts/`, `samples/` as test input, and the built CLI as a black box | `core/`'s source, `adapters/` |
| `scripts/`, `spikes/`, `docs/` (support areas) | anything, to read | nothing may depend on them |

- **The core binds to capabilities, never to an adapter.** It finds adapters through the [capabilities](GLOSSARY.md#capability) they declare, and talks to them through a language-neutral protocol, out of process. No adapter id appears in `core/`.
- **Gates bind to responsibilities, never to role names.** The core finds who may pass a gate through the [responsibility](GLOSSARY.md#responsibility) it needs, and the profile says who holds it. No role id appears in `core/` or `workflows/`.
- **No contract is a .NET type.** Anyone can write an adapter, a role or a skill in any language without knowing what the core is written in.
- **The bundle** (M1-01) is built from `contracts/`, `roles/`, `skills/`, `workflows/` and `templates/` only, never from `core/`, `adapters/`, `samples/` or `conformance/`.

A suite repository, and an app repository, have their own layouts, separate from this one ([ADR 0009](../decisions/0009-suite-and-app-repository-layouts.md), [SUITE_REPOSITORY.md](../SUITE_REPOSITORY.md)). Quorfee's own repository is both: its source follows this layout, and its governance files sit where ADR 0009 puts a suite's.

## 4. Roles, concerns and the Lifecycle

### Role groups

Role groups are groups of roles, not technical layers. Any role can be filled by a human or an AI, as the profile says.

```mermaid
flowchart LR
  subgraph MAN["Managerial · approve and direct"]
    PO["Product Owner"]
    PM["Project Manager"]
    ARC["Architect"]
    CC["Change Controller"]
  end
  subgraph SUP["Supportive · verify and sustain"]
    BA["Business Analyst"]
    SO["Security Officer"]
    PCO["Privacy and Compliance Officer"]
    TST["Tester"]
    ST["Support Technician"]
  end
  subgraph OPS["Operational · do the work"]
    UX["UX Designer"]
    DBD["Database Developer"]
    ORM["ORM Developer"]
    AD["Application Developer"]
    DBA["Database Administrator"]
    DA["Data Analyst"]
    RE["Release Engineer"]
  end
  OPS -- "produce work" --> SUP
  SUP -- "verify, challenge, inform" --> MAN
  MAN -- "approve, set direction" --> OPS
```

The grouping follows the default set in M3-01 and is confirmed there. Any role may challenge or inform any other, across groups. See [MANAGERIAL.md](../MANAGERIAL.md), [SUPPORTIVE.md](../SUPPORTIVE.md), [OPERATIONAL.md](../OPERATIONAL.md) and [AI_ROLE_BASED.md](../AI_ROLE_BASED.md).

### Concerns

Every app has the same five technical [concerns](GLOSSARY.md#concern). Each is stated as goals at app level, and each is met by adapters the profile selects. They are five of the seven Targets in [IDEAS.md](../IDEAS.md). The other two are [Form factor](GLOSSARY.md#form-factor), shown in section 1, and [Data Exploitation](GLOSSARY.md#data-exploitation), built later, which reads the data the concerns keep, under the same security (Feature M8-04).

```mermaid
flowchart LR
  UI["User Interface<br/>theme, consistent across<br/>form factors and releases"]
  WF["Workflow<br/>states, steps, approvals"]
  DM["Data Management<br/>model, CRUD, quality,<br/>migrations"]
  DS["Data Storage<br/>owner's choice of store"]
  SEC["Security<br/>authentication, authorisation,<br/>audit, vulnerabilities"]

  UI --> DM
  WF --> DM
  DM --> DS
  SEC -. "governs" .-> UI
  SEC -. "governs" .-> WF
  SEC -. "governs" .-> DM
  SEC -. "governs" .-> DS
```

Storage is driven by data management (ideally only by it) and governed by security ([DATA_STORAGE.md](../DATA_STORAGE.md)). See also [DATA_MANAGEMENT.md](../DATA_MANAGEMENT.md), [SECURITY_MANAGEMENT.md](../SECURITY_MANAGEMENT.md), [USER_INTERFACE.md](../USER_INTERFACE.md) and [WORKFLOW.md](../WORKFLOW.md).

### Lifecycle

Every app, and every profile, rule, process, role and skill, moves through the same stages. Each move passes a gate, bound to a responsibility, satisfied by whoever the profile names.

```mermaid
flowchart LR
  INC["Inception"] --> DEF["Definition"] --> BLD["Build"] --> VER["Verification"] --> REL["Release"] --> OPR["Operation"]
  OPR --> IMP["Improvement"]
  IMP -- "new Changes" --> DEF
  OPR --> UPG["Upgrade"]
  UPG --> OPR
  OPR --> RET["Retirement"]
```

Inception happens once per suite, and each app confirms it rather than repeating it. A major re-inception is a new suite, migrated from the original ([LIFECYCLE.md](../LIFECYCLE.md)). Definition to Release is where the app level does its work. See [LIFECYCLE.md](../LIFECYCLE.md) (draft).

## 5. Where this sits in the plan

The phases of Quorfee's own backlog follow the same line ([ISSUES.md](../ISSUES.md)): set up a suite (the suite level), define an app (requirements, with no code), then build and run (adapters produce generated apps).

## Changes decided by the owner

M0-01.R3 asked for anything inconsistent in the idea documents to be raised, not changed. The review raised six suggestions. The owner decided all six on 14 December 2026, and they are recorded and applied in [Change 0006](../changes/0006-role-groups-lifecycle-concerns.md):

1. Requirements capture moved from OPERATIONAL.md to SUPPORTIVE.md (the Business Analyst).
2. Security implementation is part of the Security Officer's role (SUPPORTIVE.md).
3. OPERATIONAL.md lists its roles beside their work, as a best guess until M3-01.
4. LIFECYCLE.md: Inception happens once per suite. A major re-inception is a new suite, migrated from the original.
5. Security approval or denial moved from MANAGERIAL.md to the Security Officer (SUPPORTIVE.md).
6. DATA_STORAGE.md and DATA_MANAGEMENT.md say "concern" instead of "layer".
