# The app memory contract (`memory/1`)

- **Status:** Proposed, with the pull request that adds it. Changed only through a Change, like every contract.
- **Feature / Task:** M2-06 / M2-06.T1 (Quorfee/Quorfee#105)
- **Implements:** [M2-06.R3](../../backlog/features/M2-06.md#m2-06r3-each-app-has-a-memory-of-build-decisions-kept-apart-from-governance-decisions)
- **Drafted by:** an AI agent session, acting for the architect role (`guard-contracts`)
- **Format decided by:** [ADR 0004](../../decisions/0004-document-formats.md) (Markdown with front matter), placed by [ADR 0009](../../decisions/0009-suite-and-app-repository-layouts.md)
- **Schema:** [`memory.schema.json`](memory.schema.json) (JSON Schema, draft 2020-12), for the front matter of a technology-free decision. **Worked examples:** [`examples/`](examples/)

An app's **memory** keeps the decisions made while building it that nothing else settles, so the next build makes the same ones and the app stays consistent ([CONSISTENCY.md](../../CONSISTENCY.md)). It is plain text in the app's own repository, and has two parts (M2-06.R3):

| Part | Where | What it holds | Format |
|---|---|---|---|
| **Decisions** | `memory/decisions/` | Technology-free build decisions, in the users' terms: what people see and do, never how it is built | This contract, `memory/1` |
| **Technology state** | `memory/technology/<publisher>/<name>/` | What one adapter needs to keep between builds, such as names it gave things | The adapter's own, set by its adapter contract ([ADR 0003](../../decisions/0003-adapter-mechanism.md)); never read by the core |

The structure of each screen (actions, labels, hints, headings, navigation, addresses) is recorded in `memory/decisions/` too, at release ([Change 0005](../../changes/0005-feasibility-spike-decision.md), M5-04.R2). Its format is M5-04's and adds to this contract; it isn't written here.

**The memory is not the decision log.** Governance and architecture decisions, and every Change, are in the suite's or app's decision log ([decision contract](../decision/README.md)). A build decision is not a Change: a role records it as it works, and it needs no gate. When the owner asks for something different, that is a Change to the app, and the memory decision it alters names that Change.

## The document

Markdown with a front matter block, checked by [`memory.schema.json`](memory.schema.json). One file per decision, named `<id>.md`.

| Field | What it holds |
|---|---|
| `format` | Always `memory/1` for this version of the contract |
| `id` | The decision's id: lower-case kebab case, at most 64 characters ([ADR 0004](../../decisions/0004-document-formats.md), decision 4) |
| `title` | The decision, in one line of the users' own language |
| `status` | `current`, or `superseded` once a later decision replaces it |
| `about` | What in the app it is about, in the requirements' own ids or words: a thing, a screen, a detail or an action. At least one |
| `decided-by`, `decided-on` | The role that decided while building, or the person who confirmed it, and the date |
| `change` | *Optional.* The id of the app's Change that made or altered it |
| `superseded-by` | The id of the decision that replaced it. Required when `superseded`, refused otherwise |

The body says why, in plain words. Nothing in it is read by a machine.

### Rules the schema can't express

M2-06.T2 checks rules 1 to 4; the architect inspects 5 to 7 (M2-06.V3):

1. **The file is named after its id**: `<id>.md`. An id never changes and is never reused.
2. **`superseded-by` names a decision that exists.**
3. **`about` uses the requirements' ids or words** where they have one, so a reader can find what a decision is about.
4. **`change` names a Change in the app's own `changes/`.**
5. **Technology-free.** No framework, language, library, file or service name; those belong in the adapter's part.
6. **No two current decisions contradict each other.** One replaces the other, marked `superseded`.
7. **Never a second copy.** Nothing already said by the requirements, the theme or an adapter is repeated. If the requirements later settle something, the memory decision is superseded and not kept beside them.
8. **Unknown fields are ignored** by a reader, so a later minor version can add optional fields. A new major version changes `format`.

## Worked examples

[`order-list-newest-first`](examples/order-list-newest-first.md) is a decision a role made while building. [`order-total-before-delivery`](examples/order-total-before-delivery.md) was replaced by [`order-total-with-delivery`](examples/order-total-with-delivery.md) when the owner asked for something else through a Change. The app and its people are illustrative.

## Decisions made beyond the requirements

Recorded so the next change reads them rather than re-deciding them ([CONSISTENCY.md](../../CONSISTENCY.md)):

1. **Kebab ids, not numbers.** Memory decisions are about parts of the app, not a sequence of events, so they are named after what they settle.
2. **A build decision has no gate.** Roles record their own decisions as they work ([CONSISTENCY.md](../../CONSISTENCY.md)); review happens in the build's own workflow. Only the owner's requests go through a Change.
3. **A superseded decision is kept**, marked, so the history stays readable and its id stays taken.
4. **This contract doesn't describe the technology part.** Each adapter's own contract does, so no technology detail reaches the contracts layer ([LAYERS.md](../../LAYERS.md)).
5. **Screen structure is left to M5-04**, which records it at release.
