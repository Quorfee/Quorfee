# The role manifest contract (`role/1`)

- **Status:** Proposed, with the pull request that adds it. Changed only through a Change, like every contract.
- **Feature / Task:** M3-01 / M3-01.T1 (Quorfee/Quorfee#120)
- **Implements:** [M3-01.R1](../../backlog/features/M3-01.md#m3-01r1-the-default-roles-and-responsibilities-ship-as-data), [M3-01.R2](../../backlog/features/M3-01.md#m3-01r2-separation-of-duties-is-kept-unless-the-owner-records-an-informed-choice)
- **Drafted by:** an AI agent session, acting for the architect role (`guard-contracts`)
- **Format decided by:** [ADR 0005](../../decisions/0005-roles-and-responsibilities-format.md), on [ADR 0004](../../decisions/0004-document-formats.md)'s rules
- **Schema:** [`role.schema.json`](role.schema.json) (JSON Schema, draft 2020-12), for the front matter. **Worked examples:** [`examples/`](examples/)

A **role** is a set of responsibilities that one member of the team holds, human or AI, with the process skills it uses. A **role manifest** says which. Any role can be filled by a person or an AI, and the owner can add, split, merge or rename roles by editing manifests, with no change to the core or any workflow (M3-01.R1).

Quorfee's default roles are written by M3-01.T4, one manifest each, in Quorfee's `roles` area, and the bundle installs them. A suite's own roles are in its `roles` folder ([ADR 0009](../../decisions/0009-suite-and-app-repository-layouts.md)).

## The document

Markdown with a front matter block ([ADR 0004](../../decisions/0004-document-formats.md), decision 1), checked by [`role.schema.json`](role.schema.json). One file per role, named `<id>.md`.

| Field | What it holds |
|---|---|
| `format` | Always `role/1` for this version of the contract |
| `id` | The role's id: lower-case kebab case, at most 64 characters, naming the role as people would, such as `security-officer` ([ADR 0004](../../decisions/0004-document-formats.md), decision 4) |
| `name` | The role's name as people see it: one line, at most 200 characters |
| `group` | `managerial`, `supportive` or `operational`: a group of roles, not a technical layer ([MANAGERIAL.md](../../MANAGERIAL.md), [SUPPORTIVE.md](../../SUPPORTIVE.md), [OPERATIONAL.md](../../OPERATIONAL.md)) |
| `responsibilities` | The ids of the responsibilities the role holds, at least one, each from the catalogue ([responsibility contract](../responsibilities/README.md)) |
| `skills` | *Optional.* The ids of the process skills the role uses (M3-02). None if left out. Technology skills are never listed: they come from the adapters the profile pins, and load only in building steps (M3-02.R2) |
| `retired` | *Optional.* `true` when the role is retired ([Change 0007](../../changes/0007-retired-roles-and-responsibilities.md)). Left out, or `false`, means in use |

The body is for people, and for the AI roles that read it: what the role is for and how it works with the others. Nothing in it is read by a machine.

**The manifest never says who fills the role.** That is the profile's: it assigns each role id to people, job titles or an AI provider and model (M3-01.R3, [ADR 0007](../../decisions/0007-ai-provider-abstraction.md)). Every role may challenge and inform any other, so that needs no field.

### Rules the schema can't express

`quorfee check` enforces these (M3-01.T3), naming the file and what to do:

1. **The file is named after its id**: `<id>.md`.
2. **Ids are unique** among the roles a suite or app uses: Quorfee's defaults, the suite's own, and an app's additions. A suite's manifest with the same id as a default **replaces** the default for that suite, through a Change ([ADR 0009](../../decisions/0009-suite-and-app-repository-layouts.md)). An app never replaces one; it may only add roles of its own.
3. **An id never changes, and is never reused** for something else, even once retired. Renaming a role changes `name`. A retired role keeps its manifest, marked `retired: true`, so its id stays taken; it is out of use, and holds nothing for rules 5 and 6 ([Change 0007](../../changes/0007-retired-roles-and-responsibilities.md)). A suite retires a default role with a manifest of the same id in its own folder, marked retired (rule 2).
4. **Every responsibility is in the catalogue** the suite or app uses. A manifest naming an unknown responsibility is refused.
5. **A role never holds an incompatible pair** ([responsibility contract](../responsibilities/README.md), rule 6) unless the profile records an informed choice naming the pair, who decided and why (M3-01.R2).
6. **Every responsibility in the catalogue is held by at least one role.** Retiring, splitting or merging roles in a way that leaves one with no role is refused.
7. **The profile names only roles that exist.** A profile assigning a role id with no manifest is refused, or raised as an informer while the change that removed the role is still being decided.
8. **Every skill id names a process skill**, once the skill contract lands (M3-02). Until then only the shape of the id is checked.
9. **Role ids are never used in a gate, a workflow or a tool permission.** They name responsibilities (M3-03.V2).
10. **Unknown fields are ignored** by a reader, so a later minor version can add optional fields. A new major version changes `format`.

The front matter keeps to ADR 0004's safe subset of YAML. Lists can be written in either YAML form; the examples use the bracketed one.

### Reshaping roles

All through a Change, and none of them touches the core or a workflow:

- **Add** a role: add a manifest.
- **Rename** a role: change its `name`. The id stays.
- **Split** a role: add a manifest for each new role, sharing out the old role's responsibilities, and mark the old one `retired: true`.
- **Merge** roles: add one manifest holding the responsibilities of both, and mark the old ones `retired: true`. A merge that brings an incompatible pair together needs an informed choice (rule 5).
- **Move a responsibility**: edit both manifests in the same Change, so it is never left with no role (rule 6).

## Worked examples

Two roles, [`example-writer`](examples/example-writer.md) and [`example-reviewer`](examples/example-reviewer.md), hold the three responsibilities of the [responsibility contract](../responsibilities/README.md)'s examples between them. Drafting and reviewing are an incompatible pair, so they sit in different roles, and every example responsibility is held. They illustrate the format, and are not default roles. The writer's skill id, `example-writing`, is illustrative too.

## Decisions made beyond the requirements

Recorded so the next change reads them rather than re-deciding them ([CONSISTENCY.md](../../CONSISTENCY.md)):

1. **A role holds at least one responsibility.** A role with none can do nothing a gate or a tool permission asks for, so it is refused rather than allowed to exist unused.
2. **`skills` is optional**, and left out means none, so a role can be written before its skills exist (M3-02).
3. **The file is named after its id**, as for responsibilities.
4. **`retired` marks a retired role**, as for responsibilities, added by the owner's decision in [Change 0007](../../changes/0007-retired-roles-and-responsibilities.md). It is optional, so `role/1` stays and every manifest valid before is valid still.
5. **Strings are quoted in the examples**, and `format` and `group` are left unquoted: neither can be read as anything else.
