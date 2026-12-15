# ADR 0005: The role manifest and responsibility catalogue formats

- **Status:** Accepted by the owner on 14 December 2026. The pull request that added it (Quorfee/Quorfee#215) was merged, and the owner confirmed acceptance.
- **Feature / Task:** M0-02 / M0-02.T3 (Quorfee/Quorfee#87)
- **Implements:** [M0-02.R1](../backlog/features/M0-02.md#m0-02r1-every-core-choice-is-an-owner-accepted-decision-with-options), [M0-02.R4](../backlog/features/M0-02.md#m0-02r4-the-layout-keeps-core-adapters-and-roles-apart) (the roles format)
- **Drafted by:** an AI agent session, acting for the architect role (`guard-contracts`)
- **Gate:** owner (needs owner approval: yes)
- **Layer:** Contracts, Roles
- **Related:** [ADR 0004](0004-document-formats.md) (formats and ids), [AI_ROLE_BASED.md](../AI_ROLE_BASED.md), [AI_SKILL_BASED.md](../AI_SKILL_BASED.md), [ISSUES.md](../ISSUES.md) (gates bind to responsibilities), [Change 0006](../changes/0006-role-groups-lifecycle-concerns.md)

> This record fixes the formats, so that M3-01 can write the default roles and responsibilities as data. The default catalogue itself, and which responsibilities are incompatible, are M3-01's. Change 0006's informer 1 (one security role implementing and reviewing) is settled there, not here; both of its options fit these formats.

## Context

- Roles carry skills and responsibilities, not lists of prohibitions. Any role can be filled by a human or an AI, and the owner can add, split, merge or rename roles (M3-01.R1).
- **Gates and tool permissions bind to responsibilities, never to role names** (M3-03.R2), so reshaping roles never touches a workflow.
- **Separation of duties:** some pairs of responsibilities are incompatible, for one role or one actor, unless the owner records an informed choice (M3-01.R2).
- The backlog already uses a working set of role and responsibility ids ([ISSUES.md](../ISSUES.md), "Fields").

## Options

| Option | For | Against |
|---|---|---|
| **A. One Markdown file per role and per responsibility, with front matter** *(recommended)* | Follows [ADR 0004](0004-document-formats.md). Each change touches one small file, which reviews well. The prose body is where an AI role reads what the role is for, and where a person reads it too. A suite or app adds a role by adding a file. | Many small files. Incompatible pairs span two files and need a cross-file check. |
| **B. One catalogue file for all responsibilities, and one for all roles** | Everything visible at once. Pairs declared in one place. | Every change edits the same big file. Suites and apps adding their own entries must merge into it. |
| **C. Roles and responsibilities written in code in the core** | Fast to check. | Ruled out: M3-01.R1 needs them to be data, changed without touching the core. |

## Recommendation: Option A

### Responsibility

One file per responsibility, in the catalogue folder (`contracts/responsibilities/` for Quorfee's defaults, [ADR 0008](0008-quorfee-repository-layout.md); a suite's own in its `responsibilities/` folder, [ADR 0009](0009-suite-and-app-repository-layouts.md)).

Illustrative only; the default catalogue and its pairs are M3-01's.

```markdown
---
format: responsibility/1
id: build-app
name: Build the app
incompatible-with: [verify-app, approve-security]
---

Turns accepted requirements into a working app on the adapters the profile has pinned,
and records the decisions the requirements don't cover in the app's memory.
```

- **`incompatible-with`** lists the responsibilities this one must not share a role or an actor with. A pair is listed **on both sides**; `quorfee check` refuses a pair listed on one side only, so nobody can loosen separation of duties by editing one file.
- Holding an incompatible pair is refused unless the profile records it as an informed choice, naming the pair, who decided and why (M3-01.R2).

### Role

One file per role, in `roles/`.

```markdown
---
format: role/1
id: business-analyst
name: Business Analyst
group: supportive
responsibilities: [capture-requirements, keep-requirements-technology-free]
skills: [requirements-elicitation, process-modelling]
---

Works with the people who will use an app to capture what they need, in their own words.
Keeps requirements free of technology, and challenges anything that creeps in.
```

- **`group`** is `managerial`, `supportive` or `operational`: a group of roles, not a technical layer.
- **`responsibilities`** lists ids from the catalogue only. A role with an unknown id, or with an incompatible pair and no recorded informed choice, is refused.
- **`skills`** lists skill ids, as M3-02 defines them. Technology skills are never listed on a role; they come from the adapters the profile pins, and load only in building steps (M3-02.R2).
- **The manifest never says who fills the role.** That is the profile's: each role id is assigned to people, job titles or an AI provider and model (M3-01.R3, [ADR 0007](0007-ai-provider-abstraction.md)).
- Every role may challenge and inform any other. That needs no field.

### Reshaping roles

- **Add** a role: add a file. **Rename:** change `name`; the id stays. **Split** or **merge:** add the new files and retire the old, through a Change.
- `quorfee check` refuses a change that leaves a responsibility held by no role, or a profile that assigns a role that no longer exists (M3-01.R2).
- No workflow changes in any of these, because gates name responsibilities.

> Amended by the owner on 15 December 2026 ([Change 0007](../changes/0007-retired-roles-and-responsibilities.md)). A retired role or responsibility keeps its file, marked `retired: true`, so its id stays taken. It is out of use: a retired role holds nothing, and a role in use may not hold a retired responsibility.

### Id rules

*Alternatives:* none worth an owner's choice: these follow from [ADR 0004](0004-document-formats.md) and keep the ids the backlog already uses.

As [ADR 0004](0004-document-formats.md), Decision 4, plus:

- **Responsibility ids name an action and what it acts on**: `approve-security`, `derive-tests`, `capture-requirements`. The verb comes first.
- **Role ids name the role** as people would: `security-officer`, `business-analyst`. They are never used in a gate, a workflow or a tool permission; a lint checks it (M3-03.V2).
- **The ids already used in the backlog keep their spelling**; M3-01 adopts them as the defaults.
- A suite or app adding its own ids must not reuse a default id for something else; `quorfee check` refuses a clash.

## Consequences

- **M3-01** writes the default catalogue and role manifests in these formats, and the checks for incompatible pairs, orphaned responsibilities and stale profile assignments.
- **M3-03** writes workflows whose gates name responsibility ids only.
- **M1-04** authorises tool calls by responsibility, through the caller's role.
- **M3-02** defines skill files, referenced here by id.
