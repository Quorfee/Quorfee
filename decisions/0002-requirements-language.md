# ADR 0002: The technology-free requirements and model language

- **Status:** Accepted by the owner on 14 December 2026. The pull request that added it (Quorfee/Quorfee#215) was merged, and the owner confirmed acceptance.
- **Feature / Task:** M0-02 / M0-02.T2 (Quorfee/Quorfee#86)
- **Implements:** [M0-02.R1](../backlog/features/M0-02.md#m0-02r1-every-core-choice-is-an-owner-accepted-decision-with-options), [M0-02.R2](../backlog/features/M0-02.md#m0-02r2-a-requirement-can-be-written-with-no-technology-and-consumed-by-two-different-adapters), [M0-02.R3](../backlog/features/M0-02.md#m0-02r3-quorfees-implementation-language-stays-inside-its-core)
- **Drafted by:** an AI agent session, acting for the architect role (`guard-contracts`)
- **Gate:** owner (needs owner approval: yes)
- **Layer:** Contracts
- **Inputs:** the feasibility spike ([REPORT.md](../spikes/feasibility/REPORT.md) sections 3, 4 and 10), [Change 0005](../changes/0005-feasibility-spike-decision.md), [Change 0001](../changes/0001-suite-repository.md)
- **Related:** [ADR 0001](0001-core-and-cli-language.md) (core language), [ADR 0003](0003-adapter-mechanism.md) (adapter mechanism)

> This record decides the *shape* of the language: how requirements are written, what they become for machines, and what the language may and may not contain. The constructs themselves are designed and justified one by one in M4-01, against the two sample domains (M4-07). The general format rules for Quorfee's documents are in [ADR 0004](0004-document-formats.md); this record adds the requirements' own body structure.

## Context

- Requirements are app level: goals and needs in the users' own language, with no products, vendors, frameworks, tables or column types, and no *how* ([LAYERS.md](../LAYERS.md), [ETHOS.md](../ETHOS.md) principle 5). They may name open standards and compliance goals.
- They are read and written by people, mostly business analysts and product owners, and by AI roles. They are consumed by machines: the core checks them, and adapters build from them.
- The spike wrote its requirements in plain structured Markdown: a table of details per thing, rules with ids, screens described by what they show and allow, and needs that aren't about one feature. It drove two very different stacks to the same passing tests, and no technology leaked into it (report section 4). Its recommendations (section 10) are: keep that shape; add ids to details; say what happens to existing data when a rule changes; say whether each default can be overridden; name the granularity of "the same thing" for two people at once.
- [Change 0001](../changes/0001-suite-repository.md): documents people read and write are Markdown with a declared structure and a schema for the parts a machine checks.

## Options

| Option | For | Against |
|---|---|---|
| **A. Structured Markdown, read into a language-neutral model** *(recommended)* | The shape the spike proved. Anyone can read and write it, with any editor, and it reviews well as a change. The structured parts (headings, detail tables, field lines, ids) are read by the core into a **requirements model** with a published schema, which is what checks and adapters use. Prose stays prose where it is clearer. | Needs a reader in the core and clear rules for which parts are structured. Writers can break the structure; the check must say exactly where and how to fix it. |
| **B. YAML or JSON files with a schema** | Trivial for machines to read and validate. | Hard for non-technical people to write and review. Reads like configuration, which invites technical thinking into requirements. Long statements and discussion fit badly. |
| **C. An existing specification language** (for example behaviour-driven scenarios, or a modelling notation) | Familiar to some teams, with existing tools. | Each covers only part of what is needed (scenarios, or data, or process). Several would have to be combined, and some carry technical concepts (types, keys, classes) that the requirements must not have. Their tools would be a dependency of every app's requirements. |
| **D. Free prose, interpreted by AI at build time** | Nothing to learn. | Nothing to check: no ids, no rule defined once, no way to tell what changed. The spike showed that unstated details are decided differently on every build (report sections 3 and 5). |

## Recommendation: Option A

### 1. Two forms of the same requirements

- **Requirements files** are the source, written by people: Markdown in the app's `requirements/` folder ([ADR 0009](0009-suite-and-app-repository-layouts.md)).
- The **requirements model** is what the core reads them into: a language-neutral document with a published schema under `contracts/` (JSON, with a JSON Schema: [ADR 0004](0004-document-formats.md)). Adapters, checks and tests use the model, never the Markdown. So a change to how requirements are written never reaches an adapter, and an adapter never needs a Markdown reader.
- The core is the only reader. If the model and the files ever disagree, the files win, and the model is read again.

### 2. What the language holds

The constructs are M4-01's to design, each one justified by a sample requirement (M4-01.R2). This record fixes the kinds of thing the language holds, all from the spike:

| Construct | Says | Example, in users' words |
|---|---|---|
| **Thing** | Something the app keeps, with its details | "A Member", "an Actor" |
| **Detail** | One piece of a thing, with its kind in users' terms and its rules | "Name: required, at most 80 characters" |
| **Relationship** | How things are linked, and how many on each side | "A process involves one or more actors; an actor can be involved in any number" |
| **Rule** | Something that must always be true, across things or over time | "An actor can't be removed while any process involves it" |
| **Screen** | What people see and can do in one place, never how it looks | "Shows every requirement with its reference and title; the person can search" |
| **Need** | A goal that isn't about one feature: performance, availability, accessibility, privacy, open standards and compliance | "Two people can work at once", "WCAG 2.2 AA", "Sign-in is OAuth 2.0 compliant" |
| **People** | Who uses the app and what each may do | "A committee member can approve a handicap change" |

And these rules apply to every construct, from Change 0005:

- **Every thing, detail, rule, screen and need has an id**, so decisions, tests and changes can point at it (M4-01.R3).
- **Every rule is defined once**, on the thing or detail it constrains, never per screen or per interface (M4-01.R3).
- **Every default says whether people can change it** (M4-01.R3).
- **A need for two people at once says what "the same thing" is**: a whole thing, or one detail of it (M4-01.R3).
- **A tightened rule says what happens to existing data it now refuses**: keep it as it is, keep it but require a fix at its next change, or fix it during the upgrade. Without that, the check refuses it and raises an informer (M4-01.R5).

Workflow inside an app (states, steps and approvals, M4-05) is added the same way when its Feature is designed.

### 3. What the language never holds

The language has no word for, and the check refuses: tables, columns, column or data types, keys, indexes, ORMs, queries, files, endpoints, frameworks, products, vendors, hosts or providers, or *how* something is done (sync or async, threads, queues, caching). Kinds of detail are named as users name them (text, whole number, amount of money, date, date and time, yes or no, one of a list, a link to another thing), never as a technology names them.

This is enforced three ways: the model's schema has no construct for them; `quorfee check` looks for technology terms in requirements files (M2-04, M4-01.V1); and the Business Analyst (`keep-requirements-technology-free`) challenges any that creep in.

### 4. Versioning

- The language has its own version, separate from Quorfee's release version. Every requirements file says which version it is written in, in its `format: requirements/<major>` field ([ADR 0004](0004-document-formats.md)): the format's major version *is* the language's major version. The model carries the full version (for example `"language": "1.0"`).
- Adding an optional construct is a minor version. Anything that would change what an existing requirement means is a major version, made through a Change, with a way to read older requirements into the new model.
- Adapters declare which versions they can consume ([ADR 0003](0003-adapter-mechanism.md)).

## Sample requirement with no technology terms (M0-02.R2)

From the business analysis sample domain, in the spike's shape with the ids Change 0005 asks for. The exact syntax is M4-01's; this shows the shape.

```markdown
### THING-actor: Actor

Someone or something that takes part in a business process, for example "Customer" or "Finance team".

| Id | Detail | Kind | Rules |
|---|---|---|---|
| actor.name | Name | Text | Required. At most 80 characters. No two actors have the same name, ignoring upper and lower case. |
| actor.description | Description | Text | Optional. At most 1000 characters. |

- **RULE-actor-in-use:** An actor can't be removed while any process involves it. The person is told which processes involve it.
- **NEED-same-thing:** Two people can change actors at the same time. "The same thing" is a whole actor. The second save never quietly overwrites the first.
```

The same requirement in the model, as the core would hand it to an adapter (illustrative; the schema is M4-01's):

```json
{
  "language": "1.0",
  "things": [{
    "id": "THING-actor",
    "name": "Actor",
    "details": [
      { "id": "actor.name", "name": "Name", "kind": "text", "required": true,
        "rules": [ { "atMostCharacters": 80 }, { "noTwoTheSame": { "ignoringCase": true } } ] },
      { "id": "actor.description", "name": "Description", "kind": "text", "required": false,
        "rules": [ { "atMostCharacters": 1000 } ] }
    ]
  }],
  "rules": [{ "id": "RULE-actor-in-use",
              "statement": "An actor can't be removed while any process involves it. The person is told which processes involve it." }],
  "needs": [{ "id": "NEED-same-thing", "kind": "simultaneous-change", "sameThing": "whole", "appliesTo": ["THING-actor"] }]
}
```

Neither form names a product, a storage technology, a type system or a mechanism. [ADR 0003](0003-adapter-mechanism.md) shows two different adapters consuming this same model.

## Consequences

- **M4-01** designs the constructs, the Markdown syntax and the model's schema, within this record. Its tests (M4-01.V1 to V4) check them against both sample domains.
- **M2-04** adds the technology-term check and the structural checks (ids, rules defined once, defaults, the existing-data clause).
- **M5-01** drafts requirements in this form, from chat, documents or examples.
- **Adapters** consume only the model ([ADR 0003](0003-adapter-mechanism.md)). Changing how requirements are written never changes an adapter.
- **The core holds the only reader**, which keeps it in the core's layer. The reader's output is the published model, so a rewritten core proves itself by producing the same model from the same files (ADR 0001, rule 5).
