# The responsibility contract (`responsibility/1`)

- **Status:** Proposed, with the pull request that adds it. Changed only through a Change, like every contract.
- **Feature / Task:** M3-01 / M3-01.T1 (Quorfee/Quorfee#120)
- **Implements:** [M3-01.R1](../../backlog/features/M3-01.md#m3-01r1-the-default-roles-and-responsibilities-ship-as-data), [M3-01.R2](../../backlog/features/M3-01.md#m3-01r2-separation-of-duties-is-kept-unless-the-owner-records-an-informed-choice)
- **Drafted by:** an AI agent session, acting for the architect role (`guard-contracts`)
- **Format decided by:** [ADR 0005](../../decisions/0005-roles-and-responsibilities-format.md), on [ADR 0004](../../decisions/0004-document-formats.md)'s rules
- **Schema:** [`responsibility.schema.json`](responsibility.schema.json) (JSON Schema, draft 2020-12), for the front matter. **Worked examples:** [`examples/`](examples/)

A **responsibility** is one thing a role is answerable for, such as approving security or deriving tests. Gates, workflows and tool permissions name responsibilities, never roles, so roles can be added, split, merged or renamed without touching any of them (M3-03.R2). The **catalogue** is every responsibility there is, with the pairs that must be kept apart (separation of duties).

This folder holds the contract. Quorfee's default catalogue is written here too, one file per responsibility, by M3-01.T2. A suite's own responsibilities are in its `responsibilities` folder ([ADR 0009](../../decisions/0009-suite-and-app-repository-layouts.md)).

## The document

Markdown with a front matter block ([ADR 0004](../../decisions/0004-document-formats.md), decision 1), checked by [`responsibility.schema.json`](responsibility.schema.json). One file per responsibility, named `<id>.md`.

| Field | What it holds |
|---|---|
| `format` | Always `responsibility/1` for this version of the contract |
| `id` | The responsibility's id: lower-case kebab case, at most 64 characters, an action and then what it acts on, such as `approve-security` ([ADR 0004](../../decisions/0004-document-formats.md), decision 4) |
| `name` | The responsibility's name as people see it: one line, at most 200 characters |
| `incompatible-with` | *Optional.* The ids of the responsibilities this one must not share a role or an actor with. None if left out |
| `retired` | *Optional.* `true` when the responsibility is retired ([Change 0007](../../changes/0007-retired-roles-and-responsibilities.md)). Left out, or `false`, means in use |

The body is for people, and for the AI roles that read it: what holding the responsibility means. Nothing in it is read by a machine.

### Rules the schema can't express

`quorfee check` enforces these (M3-01.T3), naming the file and what to do:

1. **The file is named after its id**: `<id>.md`.
2. **Ids are unique** in the catalogue a suite or app uses: Quorfee's defaults, the suite's own, and an app's additions. A suite's file with the same id as a default **replaces** the default for that suite, through a Change ([ADR 0009](../../decisions/0009-suite-and-app-repository-layouts.md)). An app never replaces one; it may only add ids of its own.
3. **An id never changes, and is never reused** for something else, even once retired. Renaming changes `name`. A retired responsibility keeps its file, marked `retired: true`, so its id stays taken ([Change 0007](../../changes/0007-retired-roles-and-responsibilities.md)). It is out of use: no role in use may hold it, and rule 7 doesn't ask for one to. A suite retires a default with a file of the same id in its own folder, marked retired (rule 2).
4. **Every id in `incompatible-with` is in the catalogue**, and none is the responsibility's own id.
5. **A pair is listed on both sides.** If `build-app` lists `verify-app`, `verify-app` lists `build-app`. A pair listed on one side only is refused, so nobody can loosen separation of duties by editing one file.
6. **An incompatible pair is never held by one role, or by one actor**, unless the profile records an informed choice that names the pair, who decided and why (M3-01.R2, [INFORMED_CHOICE.md](../../INFORMED_CHOICE.md)). An actor is a person or an AI assignment that fills roles in the profile. The informed choice is written in the profile (M2-02).
7. **Every responsibility is held by at least one role** in the suite. A change that leaves one with no role is refused (M3-01.R2).
8. **Unknown fields are ignored** by a reader, so a later minor version can add optional fields. A new major version changes `format`.

The front matter keeps to ADR 0004's safe subset of YAML. Lists can be written in either YAML form; the examples use the bracketed one.

## The default catalogue

Quorfee's default responsibilities are the files beside this README, one per responsibility (M3-01.T2). They are every responsibility id the backlog uses, and no more: 36 of them. Each says, in its body, what holding it means. The bundle installs them, and a suite can replace any of them, or add its own, through a Change.

**The incompatible pairs.** Each is kept apart for a role and for an actor, unless the profile records an informed choice:

| Kept apart | From | Why |
|---|---|---|
| Building: `build-app`, `build-database`, `build-data-access`, `build-reports` | Testing: `derive-tests`, `verify-app`, `compare-with-release` | Whoever builds something doesn't also test it ([ISSUES.md](../../ISSUES.md), "Separation of duties") |
| Building, the same four | Security review and approval: `review-security`, `approve-security` | Building roles implement security under the Security Officer's direction, and the Security Officer reviews and approves it (the owner's choice for [Change 0006](../../changes/0006-role-groups-lifecycle-concerns.md)'s first informer, option (a), 15 December 2026) |
| `accept-app` | `build-app`, `build-database`, `build-data-access` | Whoever builds an app doesn't also accept it (M5-10) |
| `deploy-app` | `approve-release` | Whoever deploys a release doesn't also approve it (M5-06) |

## Worked examples

Three responsibilities, of which two must be kept apart: [`draft-example-document`](examples/draft-example-document.md) and [`review-example-document`](examples/review-example-document.md) list each other, and [`publish-example-document`](examples/publish-example-document.md) has no pair. The [role contract](../role/README.md)'s examples hold them. They illustrate the format, and are not part of the default catalogue.

## Decisions made beyond the requirements

Recorded so the next change reads them rather than re-deciding them ([CONSISTENCY.md](../../CONSISTENCY.md)):

1. **The schema sits with the catalogue**, in `responsibilities`, because M3-01.R1 and [ADR 0008](../../decisions/0008-quorfee-repository-layout.md) put the catalogue here and name no separate folder for its contract. The worked examples are in `examples/`, so they can't be mistaken for catalogue entries.
2. **The file is named after its id**, so a suite's replacement of a default, and a clash between ids, can be seen from the file names alone.
3. **`incompatible-with` is optional**, and left out means none, since most responsibilities have no pair.
4. **One kind of incompatibility**: for a role and for an actor alike, as ADR 0005 says. Keeping a pair apart only between actors, not roles, is one of the choices left open by [Change 0006](../../changes/0006-role-groups-lifecycle-concerns.md)'s first informer, which the default catalogue settles (M3-01.T2). It needs no new field if it is recorded as an informed choice.
5. **`retired` marks a retired responsibility**, added by the owner's decision in [Change 0007](../../changes/0007-retired-roles-and-responsibilities.md). Retiring one is a Change. The field is optional, so `responsibility/1` stays and every document valid before is valid still.
6. **Strings are quoted in the examples**, so an id such as `no` can't be read as something else ([ADR 0004](../../decisions/0004-document-formats.md), decision 1). `format` is left unquoted, as ADR 0004's examples write it.
7. **"Building" means the four `build-` responsibilities.** `design-user-experience` is design, reviewed by the security review where it touches security, and has no pair. Nor have the managerial approvals other than those above: the backlog names no other pair, and a suite can add one through a Change.
8. **`build-reports` is kept apart from testing and from security, like the other building responsibilities, but not from `accept-app`**, because M5-10 names only the three it lists.
9. **`author-change` has no pair.** Approving one's own Change is refused for that Change, not for whoever holds both responsibilities: almost every role authors Changes, and some also approve them. M7-01.R3 checks it per Change, and allows it only as a logged informed choice.
10. **No responsibility for implementing security.** Under the owner's choice, security is implemented as part of building (`build-app`'s description says so), as `review-security` directs.
11. **The pairs in each file are sorted**, so a review sees what changed.
