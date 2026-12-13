# Change 0003: Phased delivery: set up a suite, define an app, then build

- **Status:** Approved by the owner on 13 December 2026, with both informers decided as recommended. Edits applied.
- **Kind:** Suite-level change to Quorfee's own suite (backlog only). No Vision document or idea document changes.
- **Requested by:** owner, in conversation, 13 December 2026
- **Drafted by:** an AI agent session, acting for the project-manager role (planning) and the architect role (dependencies)
- **Gate:** owner (Quorfee's own profile: backlog changes need owner approval)
- **Builds on:** [Change 0001](0001-suite-repository.md) (the suite repository) and [Change 0002](0002-starting-points.md) (starting points)

> This record's format is provisional. The Change format is settled by M2-06. Until then, this file holds the change record. The owner approved the change on 13 December 2026, choosing the recommended option of each informer, and the edits in sections 1 to 12 have been applied to `ISSUES.md` exactly as written below.

## What

Reorganise the backlog so Quorfee is built in the order its users will work, which is also the order of the Vision's "everyday path" ([ETHOS.md](../ETHOS.md), steps 3 to 5):

1. **Three phases after Foundations.**
   - **Set up a suite** (Iterations 1 to 3): the repository, profile, rules, roles, skills, gates and pinned adapters.
   - **Define an app** (a new Iteration 4): technology-free requirements, accepted through their gate, in an app repository with no code.
   - **Build and run** (Iterations 5 to 11): adapters, building, deployment and everything after.
2. **The repository comes first.** `quorfee init` provisions the suite repository before the profile exists, using the owner's stated preference or the free, local adapter. The profile and change log are then written into it. M2-07 no longer waits for M2-02.
3. **Every change is gated in the repository from Iteration 3.** A new Feature, M3-10, holds every change apart as a proposal until its gate passes, using the repository capability alone. A hosting service's review features, such as pull requests, are an optional review adapter.
4. **A readiness check between phases.** A new Feature, M4-08, lets `quorfee status` say when a suite is set up and when an app is ready to build, and what is missing. Building starts from a ready app, or from an unready one only as an informed choice, and then only as a prototype.
5. **Quorfee is laid out as its own first suite from Iteration 0** (M0-03), so the suite repository layout is used for real before `init` reproduces it.
6. **Definition no longer waits on build work.**
   - M4-01 (requirements language) no longer depends on the licence decision (M0-04). See Informer 1.
   - M4-01's check that two adapters consume the same definitions moves to M4-03, where the adapters are built.
   - "Skip straight to a prototype" moves from M5-01 (drafting) to M5-02 (building).

**IDs don't change.** A Feature keeps the ID it was first planned with. Its milestone says where it is now. So M5-01 sits in Iteration 4, and M4-02 sits in Iteration 5.

Phases order the work. They never freeze it. A suite keeps changing through Changes after apps are defined, and a later phase can raise a Change to an earlier phase's output.

## Why

- The owner asked whether the repository-centred approach changes how Quorfee should be developed, and whether the backlog reflects "configure the repository, then define the app, then build it".
- The backlog follows that order for suite setup but not afterwards:
  - Defining an app isn't a stage of its own. M4-01 and M4-07 sit with the adapters in Iteration 4. M5-01 sits with building in Iteration 5.
  - Gating changes in the repository arrives only with M7-01 and M7-04 in Iteration 7. M2-07 requires proposals to be held apart until gated, but nothing builds the gating, and no task builds a review adapter.
  - M2-07 depends on the profile (M2-02) and the change log (M2-06), although both live inside the suite repository.
  - Nothing says when a suite is set up or when an app is ready to build.
  - M4-01 waits on the licence decision (M0-04), although the licence affects runtime code inside apps, not how requirements are written.
- Requirements are technology-free, so defining an app needs no adapters. The Layered principle makes this a clean boundary, and it lets people get value from Quorfee (accepted, technology-free requirements) before building works.

## Vision check

| Principle or rule | How the change meets it |
|---|---|
| Minimalistic | Gating uses the repository capability alone. A hosting service's review features are an optional adapter, never assumed. |
| Adaptive | Phases order work without freezing it. Readiness is re-checked when a later Change arrives. Building an unready app is available as an informed choice. |
| Open | Nothing new to buy. The default repository and gating work locally. |
| Governed | Every change is gated in the repository from Iteration 3, not Iteration 7. What "set up" and "ready" mean is data in the owner's workflow pattern, and individuals get a lighter default. |
| Goal focused | Defining an app becomes a stage that produces goals in users' language, with no technology. The new requirements state goals. Implementation stays in Tasks. |
| Role based | Readiness is a gate held by whoever the profile names. Roles still configure the suite through Changes. |
| Layered | The phase boundary between defining and building follows the boundary between the requirements layer and the adapters. Two adapters consuming the same definitions is verified where the adapters are built. |
| Quorfee applied to itself | Quorfee's own repository is laid out as its own first suite, as "Quorfee applied to itself" asks. The reference review adapter names a hosting service, covered by exception E4. **No new exception is needed.** |

Conclusion: no conflict with the Vision. The new order follows the Vision's everyday path.

## Proposed edits

All edits are to `ISSUES.md`.

### 1. "Issue structure": milestones and phases

Add this section after "### Hierarchy and links" and before "### Custom issue fields":

```markdown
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
```

### 2. Milestones: renumber and regroup

Change the `- **Milestone:**` field of each Feature as follows. Features not listed keep their milestone.

| Features | New milestone |
|---|---|
| M4-01, M4-07, M4-08 (new), M5-01 | `Iteration 4 – Define an app` |
| M4-02, M4-03, M4-04, M4-05, M4-06 | `Iteration 5 – Technology-neutral core and adapters` |
| M5-02 to M5-11 | `Iteration 6 – First end-to-end vertical slice` |
| M6-01 to M6-06 | `Iteration 7 – Any platform` |
| M7-01 to M7-05 | `Iteration 8 – Governance and change` |
| M8-01 to M8-04 | `Iteration 9 – Suites, native and marketplace` |
| M9-01 to M9-09 | `Iteration 10 – Run, support and improve` |
| M10-01 to M10-03 | `Iteration 11 – Harden and open up` |

Move the Feature sections so the file follows milestone order:
- the Iteration 4 block becomes M4-01, M4-07, M4-08, M5-01;
- the Iteration 5 block becomes M4-02, M4-03, M4-04, M4-05, M4-06;
- the Iteration 6 block becomes M5-02 to M5-11.

Each iteration block stays separated by `---` as now. No Feature's text changes in the move, apart from the edits below.

### 3. M0-03 (repository scaffolding): Quorfee as its own first suite

Add a new Requirement after M0-03.R3:

```markdown
### M0-03.R4: Quorfee's own repository is laid out as its own first suite
- **Type:** Requirement
- **Kind:** Constraint
- **Principle:** Governed
- **Source:** ETHOS.md (Quorfee applied to itself), SUITE_REPOSITORY.md

**Acceptance criteria**
- [ ] Quorfee's own governance files (its Vision, ideas, backlog, change records and decision log) sit where the suite repository layout (M0-02.R5) puts them, beside the monorepo layout (M0-02.R4).
- [ ] Once `quorfee check` can validate a suite repository (M2-07), it passes on Quorfee's own repository, and CI runs it.
```

In M0-03.T1, change "**Implements:** M0-03.R1" to "**Implements:** M0-03.R1, M0-03.R4", and replace its description with:

```markdown
Add the empty layout confirmed by M0-02, with Quorfee's own governance files laid out as a suite repository, and a CI script that checks paths and references against the dependency table.
```

Add a new Test after M0-03.V2:

```markdown
### M0-03.V3: Quorfee's own repository follows the suite layout
- **Type:** Test
- **Verifies:** M0-03.R4
- **Test level:** Inspection

Every governance file in Quorfee's own repository sits where the suite repository layout ADR puts it, and nothing in the monorepo layout is moved to make room. Once M2-07 lands, this becomes a CI run of `quorfee check` on the repository.
```

### 4. M0-04 (licence decision): gates the build phase, not app definition

Replace "**This decision gates Iteration 4** (M4-01, M4-04, M4-06)." with:

```markdown
**This decision gates Iteration 5** (M4-04, M4-06), the start of building. Defining apps (Iteration 4) does not wait for it, because the licence affects runtime code inside generated apps, not how requirements are written.
```

In M0-04.R3, change "before Iteration 4 starts" to "before Iteration 5 starts".

In M0-04.V1, change "Record the owner's acceptance or change before Iteration 4." to "Record the owner's acceptance or change before Iteration 5."

### 5. M2-07 and M2-02: the repository comes first

In M2-07, change "**Depends on:** M1-02, M2-02, M2-06" to "**Depends on:** M1-02, M2-06".

In M2-02, change "**Depends on:** M2-01, M2-06" to "**Depends on:** M2-01, M2-06, M2-07".

In M2-07.R2, add this criterion after the second one:

```markdown
- [ ] The suite repository is provisioned before the profile is written, using the owner's stated preference or, with none, the free, local adapter. Choosing another repository adapter in the interview later is a suite-level Change that moves the whole history.
```

In M2-07.R4, add this criterion at the end:

```markdown
- [ ] Until M3-10 lands, the app's gate is the owner's approval, recorded in the app's Change record.
```

### 6. New Feature M3-10: changes are proposed, gated and applied in the repository

Add after M3-09, before the `---` that ends Iteration 3:

```markdown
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
```

### 7. M4-01 (requirements language): defined without waiting for build work

Change "**Depends on:** M0-02, M0-04" to "**Depends on:** M0-02".

Replace M4-01.R3, keeping its ID, with:

```markdown
### M4-01.R3: One set of definitions is written to drive every adapter, with rules defined once
- **Type:** Requirement
- **Kind:** Functional
- **Principle:** Layered
- **Source:** ADAPTERS.md, DATA_MANAGEMENT.md

**Acceptance criteria**
- [ ] Definitions say what must be true, never how it is done, so any adapter can consume them unchanged. Two adapters consuming them is verified in M4-03.
- [ ] Each validation rule is defined once, in the definitions, never per screen, interface or adapter.
```

Replace M4-01.V3, keeping its ID, with:

```markdown
### M4-01.V3: Rules are defined once, and definitions say what, not how
- **Type:** Test
- **Verifies:** M4-01.R3
- **Test level:** Contract
- **Sample domains:** Both

Every validation rule in both sample sets appears once in the definitions. The core rejects a requirements file that repeats a rule per interface, or says how a rule is enforced.
```

### 8. M4-03 (adapter interface): two adapters consume the same definitions

In M4-03.R1, add this criterion after the first one:

```markdown
- [ ] Both reference adapters consume the same requirement definitions without change, and each validation rule is enforced by both on every interface (moved here from M4-01.R3).
```

In M4-03.V1, add this sentence at the end of its description:

```markdown
Both profiles consume the same unchanged definitions, and a validation rule rejects bad input through every interface on both.
```

### 9. New Feature M4-08: ready to build

Add after M4-07, in the Iteration 4 block:

```markdown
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
```

### 10. M5-01 and M5-02: prototypes belong to building

In M5-01.R1, replace "- [ ] The user can review the requirements, or skip straight to a prototype." with:

```markdown
- [ ] The user can review the requirements before they are accepted.
```

In M5-02, change "**Depends on:** M5-01, M4-01, M4-06, M4-07, M2-08" to "**Depends on:** M5-01, M4-01, M4-06, M4-07, M2-08, M4-08".

Add a new Requirement after M5-02.R4:

```markdown
### M5-02.R5: Building starts from a ready app, or from a prototype by informed choice
- **Type:** Requirement
- **Kind:** Functional
- **Principle:** Adaptive
- **Source:** INFORMED_CHOICE.md, LIFECYCLE.md

**Acceptance criteria**
- [ ] Plan-and-build starts for an app that is ready to build (M4-08).
- [ ] For an app that isn't ready, whoever the profile names can choose to build a prototype anyway, as an informed choice. What is missing is listed, the choice is recorded, and the result is marked as a prototype until the app is ready.
- [ ] The user can skip reviewing requirements and go straight to a prototype this way.
```

In M5-02.T1, change "**Implements:** M5-02.R1, M5-02.R2, M5-02.R3, M5-02.R4" to "**Implements:** M5-02.R1, M5-02.R2, M5-02.R3, M5-02.R4, M5-02.R5".

Add a new Test after M5-02.V4:

```markdown
### M5-02.V5: An unready app builds only as a recorded prototype
- **Type:** Test
- **Verifies:** M5-02.R5
- **Test level:** Integration
- **Sample domains:** Both

For each sample domain, ask to build an app that isn't ready: the build doesn't start, and what is missing is listed. Choose a prototype: the choice is recorded as an informed choice, and the result is marked as a prototype. Once the app is ready, a build is no longer marked as a prototype.
```

### 11. M7-01 and M7-04: build on M3-10

In M7-01, change "**Depends on:** M2-06, M3-03, M4-04" to "**Depends on:** M2-06, M3-03, M3-10, M4-04", and replace its description with:

```markdown
Extend the M2-06 Change entity to apps, on the proposal and gate mechanism of M3-10: link it to issues, requirements, PRs, releases and approvals.
```

In M7-04, change "**Depends on:** M7-01, M2-04" to "**Depends on:** M7-01, M2-04, M3-10".

### 12. Conventions for agents

No change. The existing rules ("do not start a Feature, or any of its Tasks, while anything in its 'Depends on' is open", and "IDs are never reused") already cover how the reordered backlog is worked.

## Not changed, but worth noting

- **M2-03** (document ingestion) stays in Iteration 2. It extracts rules during setup, and M5-01 uses it to draft requirements from documents in Iteration 4.
- **M0-05** (feasibility spike) still builds one set of requirements on two stacks in Iteration 0. That is a risk spike, not app building. It is what keeps "define first, build later" from hiding a requirements language that adapters can't use.
- **M7-01.R1** still separates app-level and suite-level change gates (`approve-app-change`, `approve-suite-change`). Until it lands, M3-10 uses whichever gate the workflow pattern names.
- **Iteration names** for Iterations 0 to 3 are unchanged.

## Informer 1: the licence decision and defining apps

**Limit hit:** M0-04 says the licence decision "gates Iteration 4", including M4-01, the requirements language. In the new order, that would hold back the whole "Define an app" phase until the licence is settled. The licence affects runtime code inside generated apps (M0-04's option (b)), not how requirements are written.

**Options:**

1. **Keep the gate on M4-01.** *Consequences:* the define phase can't start until M0-04 is accepted. Nothing else changes.
2. **Gate the build phase instead.** M0-04 gates Iteration 5 (M4-04, M4-06), and M4-01 depends only on M0-02. *Consequences:* apps can be defined before the licence is settled. The requirements language contract is still published under whatever licence the framework gets. Relicensing stays simple while all contributions come from the owner, and M0-04 must still be settled before the repository goes public.

**Recommendation:** option 2. Sections 4 and 7 are written for it.

**If the owner chooses option 1:** keep M0-04 in M4-01's "Depends on" (section 7). Section 4 then reads "**This decision gates Iterations 4 and 5** (M4-01, M4-04, M4-06).", and both "before Iteration 5" edits read "before Iteration 4".

**Decided by:** owner, 13 December 2026: option 2. The licence decision gates the build phase (Iteration 5). Defining apps does not wait for it, and it must still be settled before the repository goes public.

## Informer 2: renumbering iterations, or folding them together

**Limit hit:** adding a "Define an app" iteration means either renumbering the iterations after it, or folding two existing iterations into one.

**Options:**

1. **Renumber.** Iterations 4 to 10 become 5 to 11, with "Define an app" as Iteration 4. *Consequences:* every iteration stays a sensible size. Most Feature IDs from M4-02 onwards no longer match their iteration number. The "Milestones and phases" section explains this.
2. **Fold.** "Define an app" becomes Iteration 4, and the remaining Iteration 4 work (M4-02 to M4-06) joins Iteration 5. *Consequences:* only M4-02 to M4-06 and M5-01 mismatch their iteration number. Iteration 5 grows from 10 Features to 15.

**Recommendation:** option 1. Sections 1 and 2 are written for it.

**If the owner chooses option 2:** in section 2, M4-02 to M4-06 and M5-02 to M5-11 all take `Iteration 5 – Technology-neutral core, adapters and first end-to-end slice`, and M6 to M10 keep their milestones. In section 1, the build phase lists Iterations 5 to 10. Section 4 is unchanged.

**Decided by:** owner, 13 December 2026: option 1. Iterations 4 to 10 became 5 to 11, with "Define an app" as Iteration 4.

## Approval

- [x] Owner approves the backlog edits in sections 1 to 12 (13 December 2026). Applied.
- [x] Informer 1, the licence decision and defining apps: option 2, as recommended.
- [x] Informer 2, renumbering iterations: option 1, as recommended.
