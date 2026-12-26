# The interview flow contract (`interview/1`)

- **Status:** Proposed, with the pull request that adds it. Changed only through a Change, like every contract.
- **Feature / Task:** M2-01 / M2-01.T1 (Quorfee/Quorfee#103); `advise-one` added by M2-01.T2 (Quorfee/Quorfee#104), through [Change 0017](../../changes/0017-setup-interview-profile-and-interview-command.md); decision 11 by M2-01.T4 (Quorfee/Quorfee#305), through [Change 0029](../../changes/0029-interview-recorded-through-the-repository-adapter.md)
- **Implements:** [M2-01.R1](../../backlog/features/M2-01.md#m2-01r1-the-interview-is-defined-as-data-and-adapts-to-earlier-answers), [M2-01.R2](../../backlog/features/M2-01.md#m2-01r2-individuals-are-not-asked-corporate-only-questions)
- **Drafted by:** an AI agent session, acting for the architect role (`guard-contracts`)
- **Format decided by:** [ADR 0004](../../decisions/0004-document-formats.md) (JSON, for a file only machines read; see decision 1 below)
- **Schema:** [`interview.schema.json`](interview.schema.json) (JSON Schema, draft 2020-12). **Default flow:** [`setup.json`](setup.json). **Worked example:** [`examples/short.json`](examples/short.json)

The **setup interview** captures an owner's suite-level choices once: who they are, where their apps are kept, which platforms they reach, where and how the data is kept, how apps are secured, the framework, the look and feel, and how the project and its changes are managed. This contract says how an interview is written down: as data, never code, checked by a schema (M2-01.R1). The interview engine (M2-01.T2) reads a flow and asks its questions; it holds none of them itself.

## The document

A JSON file ([ADR 0004](../../decisions/0004-document-formats.md), decision 2), checked by [`interview.schema.json`](interview.schema.json).

| Field | What it holds |
|---|---|
| `format` | Always `interview/1` for this version of the contract |
| `id` | The flow's id. Quorfee's setup interview is `setup` |
| `name` | The flow's name, as people see it |
| `owner-type` | The id of the question whose answer is the owner type |
| `questions` | The questions, in the order they are asked |

### A question

| Field | What it holds |
|---|---|
| `id` | The question's id, unique in the flow. The answer is recorded under it |
| `ask` | The question, as it is put to the owner, in plain words |
| `answer` | The kind of answer, and where its options come from (below) |
| `for` | *Optional.* The owner types it is for. Left out, it is for every owner type |
| `when` | *Optional.* A condition on earlier answers. Left out, it is always asked |
| `default` | *Optional.* What happens when the owner skips it. Left out, it can't be skipped |

### Kinds of answer

| `kind` | The owner gives | Options come from |
|---|---|---|
| `choice` | One option, or several when `multiple` is `true` | The `options` listed in the question, each with an `id` and a `label`. A multiple choice may carry `advise-one` (below) |
| `text` | Their own words | Nowhere: there are no options |
| `adapter` | One adapter for the question's `capability`, such as `repository` | The adapters that are **installed** and meet the capability. With `compatible-with`, only those that work with the answers to the earlier questions it names |
| `workflow` | One workflow pattern for the question's `purpose`, such as `change-method` | The workflow patterns that are installed and serve that purpose |

A flow never lists a technology as an option. Technology is offered only through `adapter` questions, from what is installed, so a flow never needs to change when an adapter is added or swapped (M2-01.R3, [ADAPTERS.md](../../ADAPTERS.md)).

### Advice on choosing several

A multiple choice may carry `advise-one`, for options that each multiply the work, such as platforms (M2-01.R4):

| Field | What it holds |
|---|---|
| `adds` | What each option beyond the first adds, completing "Each one beyond the first adds …" |
| `suggest` | A point at which to propose a planned option, offered as an example, such as "after the first release" |
| `short-for` | *Optional.* The owner types who get the advice as one short confirmation |

When the owner chooses more than one option, the interview says what each one beyond the first adds and recommends starting with one. It never picks one for them, and whatever they choose stands. It then asks which to start with, or all of them. Each option not started with is recorded as **planned**, and the interview asks when to propose it, giving `suggest` as an example without choosing it; skipping leaves the point to ask later. An owner type in `short-for` answers only the one question, which to start with or all of them, and the point for each planned option is left to ask later.

### Defaults

| `default` | When the owner skips the question |
|---|---|
| `{"option": "<id>"}` | A single choice records that option |
| `{"options": ["<id>", …]}` | A multiple choice records those options |
| `{"propose": {"traits": [...]}}` | The one installed adapter or workflow pattern with every trait listed is offered, for the owner to confirm. For example `free` (nothing to buy or subscribe to) and `runs-locally` (runs on the owner's own machine) |
| `{"ask-later": true}` | Nothing is recorded now. The question is asked again when its answer is first needed |

An `adapter` or `workflow` question never defaults to a named adapter or pattern, so no technology is a default (M2-01.R3). The schema refuses one that tries.

### Conditions

A `when` condition is an object with one of these:

| Condition | Holds when |
|---|---|
| `{"answered": "<question>"}` | That question was answered: not skipped to ask later, and not passed over |
| `{"chose": {"question": "<question>", "option": "<option>"}}` | That choice's answer is, or includes, the option |
| `{"chose-at-least": {"question": "<question>", "count": n}}` | That multiple choice has at least `n` options chosen |
| `{"all": [...]}`, `{"any": [...]}`, `{"not": {...}}` | Every one, at least one, or not the one condition holds |

### How a flow is run

1. **In order.** The questions are taken in the order they are listed.
2. **The owner type is asked first.** Its answer decides, through `for`, which questions are for this owner.
3. **A question is asked** when it is for the owner's type and its `when` holds. Otherwise it is **passed over**: it isn't mentioned, nothing is recorded for it, and its default isn't applied. An individual owner is never asked a question that is `for` organisations alone (M2-01.R2).
4. **A skipped question** takes its default. One without a default can't be skipped.
5. **Answers are recorded** under their question's id. An `adapter` answer becomes the profile's binding for its capability: it is recorded as an adapter in the profile, and never written into any app's requirements (M2-01.R3). Where each answer goes in the profile is the [profile contract](../profile/README.md)'s.
6. **Advice** is given as above, after a multiple choice with `advise-one` has more than one option chosen.
7. **Never quietly.** If an `adapter` or `workflow` question has no installed option, or a `propose` default matches none or more than one, the owner is told, with the options and their consequences ([INFORMERS.md](../../INFORMERS.md)). Nothing is chosen for them and nothing is skipped in silence.

### Rules the schema can't express

`quorfee check` and the interview engine (M2-01.T2) enforce these, naming the question and what to do:

1. **Ids are unique**: question ids in the flow, and option ids in each choice.
2. **The owner-type question** named by `owner-type` is the first question, a single choice, with no `for`, no `when` and no `default`. Its options are the owner types.
3. **`for` names owner types**: option ids of the owner-type question.
4. **Only earlier questions are named.** A condition, and `compatible-with`, name only questions listed before this one. `chose` names an option of a choice question. `chose-at-least` names a multiple choice, with a count no larger than its options. `compatible-with` names `adapter` or `choice` questions.
5. **A choice's default names its own options**: `option` for a single choice and `options` for a multiple one.
6. **`advise-one` is on a multiple choice only**, and its `short-for` names owner types.
7. **No technology is named** in a flow: not in a question, an option, a capability's id or a purpose ([ETHOS.md](../../ETHOS.md), principle 5).
8. **Unknown fields are ignored** by a reader, so a later minor version can add optional fields, **except in a condition or a default**, where a form the reader doesn't know is refused with an informer: guessing there would change who is asked what. A new major version changes `format`.

## The default flow

[`setup.json`](setup.json) is Quorfee's setup interview, the flow `quorfee init` runs (M2-01.T2). The bundle installs it with this contract. It follows the order of [EXAMPLES.md](../../EXAMPLES.md), Example 1, with four questions for organisations alone added where they fit:

| Question | Asked of | Answer | If skipped |
|---|---|---|---|
| `owner-type` | Everyone | Organisation or individual | Can't be skipped |
| `app-repository` | Everyone | Adapter: `repository` | Propose the free one that runs locally |
| `form-factors` | Everyone | Web, desktop and mobile: any of them, with advice to start with one (short for individuals) | Ask later |
| `data-location` | Everyone | Adapter: `hosting` | Propose the free one that runs locally |
| `data-format` | Everyone | Adapter: `storage`, working with the data's location | Propose the free one that runs locally |
| `directory` | Organisations | Adapter: `directory` | Ask later |
| `authentication` | Everyone | Adapter: `identity`, working with the directory | Propose the free one that runs locally |
| `framework` | Everyone | Adapter: `framework`, reaching the form factors chosen | Propose the free one |
| `brand` | Organisations | Their own words | Ask later |
| `look-and-feel` | Everyone | Their own words | Ask later |
| `operating-rules` | Organisations | Their own words | Ask later |
| `process-modelling` | Organisations | Adapter: `process-modelling` | Ask later |
| `project-method` | Everyone | Workflow pattern: `project-method` | Ask later |
| `change-method` | Everyone | Workflow pattern: `change-method` | Ask later |

The four for organisations alone come from [ORGANISATIONS.md](../../ORGANISATIONS.md): directory-based security, corporate branding and operating rules, captured before first use. Modelling how the organisation works is the corporate flow [INDIVIDUALS.md](../../INDIVIDUALS.md) says individuals must never be locked into. An individual answers the ten questions Example 1 asks, and no other, besides the one confirmation that choosing several platforms brings.

## Worked example

[`examples/short.json`](examples/short.json) is a short flow that uses every default and every kind of condition but `any`: a question asked only when several options were chosen, one for organisations alone that depends on two earlier answers, and a workflow question that proposes by trait. It illustrates the format, and is not part of the setup interview.

## Decisions made beyond the requirements

Recorded so the next change reads them rather than re-deciding them ([CONSISTENCY.md](../../CONSISTENCY.md)):

1. **JSON, not Markdown with front matter.** A flow is read by the interview engine, which puts its questions to people; nobody edits it as a document, and a flow of nested questions and conditions doesn't fit front matter well. So it is a file only machines read ([ADR 0004](../../decisions/0004-document-formats.md), decision 2). ADR 0004 doesn't list the kind either way, so it was raised for the owner, who chose JSON on 18 December 2026 (Quorfee/Quorfee#265).
2. **Capability ids are a working set.** `repository`, `hosting`, `storage`, `directory`, `identity`, `framework` and `process-modelling` are the ids the default flow uses until the adapter manifest (M4-03) and each capability's contract settle them, in the same way role ids were a working set until M3-01. A renamed capability is a change to this flow, never to a requirement.
3. **The two traits a proposal uses, `free` and `runs-locally`,** are the ones M1-02 and M2-07 ask for: with no preference, propose a free option that runs on the owner's own machine. The adapter manifest (M4-03) declares which traits an adapter has.
4. **Workflow patterns are offered by purpose.** The project and change methods are chosen from the workflow patterns installed, by `purpose` (`project-method`, `change-method`), so no method is named in the flow. The workflow contract (M3-03) declares each pattern's purpose.
5. **Two owner types: organisation and individual.** Example 1 also offers "creative", which belongs to the games stream the owner deferred on 13 December 2026 ([ISSUES.md](../../ISSUES.md), "Deferred: games stream"). It comes back through a Change to this flow when that stream starts.
6. **The flow doesn't say where an answer goes in the profile.** Answers are keyed by question id, and adapter answers by capability, so the profile's contract (M2-02) can shape the profile without changing the flow.
7. **No defaults for the platforms, the look and feel, or the methods.** Each is the owner's own choice, so skipping one leaves it to ask later rather than choosing for them. In particular the interview never picks a platform for the owner (M2-01.R4).
8. **The default flow lives beside its contract**, as the default catalogue of responsibilities does, so the bundle installs it at `.quorfee/contracts/interview/setup.json` with no new bundle folder.
9. **The advice to start with one is data**, `advise-one`, not code that knows which question is about platforms, so the engine holds no question of its own (M2-01.R1). For an individual, the one short confirmation is the question of which to start with; when to propose the others is left to ask later, so nothing is chosen for them and nothing else is asked (M2-01.R2, R4). The owner confirmed this reading on 18 December 2026 (Quorfee/Quorfee#272).
10. **Technology questions wait for installed adapters.** Until the adapter manifest (M4-03) and the workflow patterns (M3-03) land, nothing can be installed, so the interview leaves `adapter` and `workflow` questions to ask later and says why, with no stopgap list of adapters (the owner's choice, 18 December 2026, Quorfee/Quorfee#272). Answering the interview from inside an AI tool waits for `profile.set` (M2-02); until then the person runs `quorfee interview` in their own terminal (also the owner's choice that day). `profile.set` came with M2-02.T2: an AI tool asks the flow's questions in its chat and gives the whole profile, which the core checks and writes as the interview would ([tool-server contract](../tool-server/README.md)). Repository adapters became installable with M2-07, so decision 11 offers those that are installed; the rest still wait.
11. **Who offers installed adapters to the interview, and when** (M2-01.T4, answering the M2-01 verification's open question; [results on #16](https://github.com/Quorfee/Quorfee/issues/16#issuecomment-7917250214)). A question for a capability the profile already binds isn't asked: the binding stands (the [profile contract](../profile/README.md)'s rule 5), the owner is told, and later questions that must be compatible with it are filtered by it. The repository adapters installed beside `quorfee` (M2-07) are wired in now, for the `repository` capability, with the traits `free` and `runs-locally` from their declarations. Since `init` binds the adapter it provisions with, they are offered only in a suite made as a plain folder, and choosing one there provisions the suite repository through it, as `init` would have (M2-07.R2), rather than binding an adapter that holds no history. Every other capability's installed adapters are offered by the adapter manifest's capability resolution, **M4-03.T2** (Quorfee/Quorfee#152), which replaces the repository-only catalogue; the installed workflow patterns by **M3-03.T2** (Quorfee/Quorfee#127). Both are acceptance criteria in their Features' specs ([M4-03.R1](../../backlog/features/M4-03.md#m4-03r1-switching-adapters-is-one-profile-change-with-no-requirement-changes), [M3-03.R1](../../backlog/features/M3-03.md#m3-03r1-workflow-patterns-are-data-selectable-by-profile)). Until then their questions are left to ask later, with a notice, as decision 10 says.
