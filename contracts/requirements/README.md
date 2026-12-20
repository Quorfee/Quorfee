# The requirements language contract (`requirements/1`)

- **Status:** Proposed, with the pull request that adds it, through [Change 0018](../../changes/0018-requirements-language-contract.md); language 1.1 through [Change 0019](../../changes/0019-staged-removal-of-a-choice.md). Changed only through a Change, like every contract.
- **Feature / Task:** M4-01 / M4-01.T1 (Quorfee/Quorfee#139); language 1.1, M4-01.T4 (Quorfee/Quorfee#277)
- **Implements:** [M4-01.R1](../../backlog/features/M4-01.md#m4-01r1-the-requirements-language-has-no-technology-concepts), [M4-01.R2](../../backlog/features/M4-01.md#m4-01r2-the-language-is-as-small-as-the-sample-domains-need), [M4-01.R4](../../backlog/features/M4-01.md#m4-01r4-the-language-can-express-both-sample-domains-without-domain-specific-constructs). It also gives M4-01.R3 and M4-01.R5 their place in the language; the core's checks for both are M4-01.T2 (Quorfee/Quorfee#140).
- **Drafted by:** an AI agent session, acting for the business analyst role (`capture-requirements`)
- **Shape decided by:** [ADR 0002](../../decisions/0002-requirements-language.md) (structured Markdown, read into a language-neutral model), with [ADR 0004](../../decisions/0004-document-formats.md) (Markdown with front matter for what people write, JSON with a JSON Schema for what machines read)
- **Schema:** [`requirements.schema.json`](requirements.schema.json) (JSON Schema, draft 2020-12), for the model. **Worked example:** [`examples/requirements.md`](examples/requirements.md), and the model it reads into, [`examples/model.json`](examples/model.json)

An app's **requirements** say what the app must do and what must be true, in its users' own words. They never say how, and they never name a technology ([ETHOS.md](../../ETHOS.md), principle 5). People and AI roles write them as Markdown documents in the app's `requirements/` folder ([ADR 0009](../../decisions/0009-suite-and-app-repository-layouts.md)). The core reads them into the **requirements model**, a JSON document checked by [`requirements.schema.json`](requirements.schema.json). Adapters, checks and tests use only the model, so a change to how requirements are written never reaches an adapter.

This document is the contract for both forms: what a requirements document holds, how it is written, and what it reads into. The worked example is a small made-up app, a neighbourhood tool library, chosen because it is neither sample domain: the sample domains stay out of contracts ([ISSUES.md](../../ISSUES.md), "Examples illustrate, never specify").

## What the language holds

Seven constructs, the ones [ADR 0002](../../decisions/0002-requirements-language.md) fixed. Every one of them has an id, so decisions, tests and changes can point at it ([Change 0005](../../changes/0005-feasibility-spike-decision.md)).

| Construct | Says | Id |
|---|---|---|
| **Person** | A kind of person who uses the app, and what they may do | `PERSON-<words>` |
| **Thing** | Something the app keeps, what people can do to one, and whether its changes are kept | `THING-<words>` |
| **Detail** | One piece of a thing, with its kind and its rules | `<thing words>.<words>`, such as `tool.name` |
| **Relationship** | How things are linked, and how many on each side: a detail whose kind is a link | as a detail |
| **Rule** | Something that must always be true. A detail's own rules are written with the detail; anything else is a rule of its own | a detail's rule: `<detail id>/<rule name>`, such as `tool.name/at-most-characters`; a rule of its own: `RULE-<words>` |
| **Need** | A goal that isn't about one feature: two people at once, keeping everything through an upgrade, accessibility, privacy, open standards and compliance | `NEED-<words>` |
| **Screen** | What people see and can do in one place, never how it looks | `SCREEN-<words>` |

`<words>` is lower-case words joined by single hyphens, starting with a letter, at most 60 characters. Ids are unique across an app's requirements. An id never changes and is never reused: renaming what people see changes the name, not the id ([ADR 0004](../../decisions/0004-document-formats.md), decision 4).

### Kinds of detail

Named as people name them, never as a technology does.

| Written | In the model | Notes |
|---|---|---|
| `Text` | `text` | Says whether it is one line or several, unless the app gives it |
| `Whole number` | `whole-number` | |
| `Number` | `number` | A number that can have decimal places. Says how many |
| `Date` | `date` | |
| `Date and time` | `date-and-time` | |
| `One of: A, B, C` | `one-of`, with `options` | The choices, in the order people see them. At least two, and none contains a comma |
| `Link to <Thing>` | `link`, with `to` and `many: false` | Links to one of that thing. `<Thing>` is the thing's name, as in its heading |
| `Links to <Thing>` | `link`, with `to` and `many: true` | Links to any number of that thing |

### A detail's rules

Written in the detail's Rules cell, one sentence each, in any order, except where a sentence says what it follows. A sentence the language doesn't know is refused: a rule it can't say is written as a rule of its own, with its own id.

| Written | In the model (`rule`) | For | Says |
|---|---|---|---|
| `Required.` or `Optional.` | `required` (Optional adds no rule) | every kind, unless the app gives it | Whether it must always have a value. Every detail says exactly one of `Required.`, `Optional.` or one of the `Given by the app` sentences |
| `One line.` or `Can run over several lines.` | `lines`, with `lines: one` or `several` | text | Whether a text can have line breaks. Every text says one, unless the app gives it |
| `At most N characters.` | `at-most-characters`, with `characters` | text | The longest it can be |
| `Between A and B.` | `between`, with `from` and `to` | whole number, number | The smallest and largest values, both included |
| `Up to N decimal places.` (or `place`) | `decimal-places`, with `places` | number | How many decimal places it keeps. Every number says it |
| `No two the same.` or `No two the same, ignoring upper and lower case.` | `no-two-the-same`, with `ignoring-case` | text, whole number, number, date, link | No two of the thing have the same value for it |
| `Starts as V.` then `People can choose otherwise.` or `People can't choose otherwise.` | `starts-as`, with `value` and `people-can-choose` | text, whole number, number, one-of | The value a new one starts with, and whether the person adding it can choose another ([M4-01.R3](../../backlog/features/M4-01.md#m4-01r3-one-set-of-definitions-is-written-to-drive-every-adapter-with-rules-defined-once)). A one-of starts as one of its options |
| `Given by the app: who added it.` | `given-by-app`, with `gives: who-added-it` | text | The app fills it in with the person who added the thing, and nobody types or changes it |
| `Given by the app: when it was added.` | `given-by-app`, with `gives: when-it-was-added` | date, date and time | The app fills it in with when the thing was added |
| `Given by the app, as RULE-x says.` | `given-by-app`, with `gives: as-rule-says` and `see` | text, whole number, date | The app fills it in as that rule says, such as a reference counting up from 1 |
| `A linked <Thing> can't be removed.` | `when-linked-removed`, with `then: refuse` | link | A linked thing can't be removed while this links to it. The person is told what links to it |
| `Removing a linked <Thing> removes the link.` | `when-linked-removed`, with `then: unlink` | link that is optional, or links to many | Removing the linked thing removes only the link |
| `Removing a linked <Thing> removes this too.` | `when-linked-removed`, with `then: remove-this` | link | Removing the linked thing removes this thing too |
| `Existing data it refuses is kept as it is.` | `existing-data`, with `then: keep`, on the rule before it | the rule just before it | See [When a rule is tightened](#when-a-rule-is-tightened) |
| `Existing data it refuses is kept, and must be fixed when it is next changed.` | `existing-data`, with `then: fix-at-next-change` | the rule just before it | |
| `Existing data it refuses is fixed during the upgrade: how.` | `existing-data`, with `then: fix-on-upgrade` and `how` | the rule just before it | `how` says, in the users' words, what the fix is |
| Any of the three `Existing data it refuses …` sentences, as the **first** sentence of the cell | `existing-data` on the detail itself | the detail's kind | What happens to data already kept when the detail's kind changes (1.1). See [When a rule is tightened](#when-a-rule-is-tightened) |
| `C is no longer offered, and ones that have it keep it.` | `removed-choice`, with `choice: C` and `stage: deactivated` | one-of | A choice it used to offer, removed in the first of three stages (1.1). See [Removing a choice](#removing-a-choice) |
| `C is archived, and ones that have it must be changed soon.` | `removed-choice`, with `stage: archived` | one-of | The second stage |
| `C is deleted: during the upgrade, how.` | `removed-choice`, with `stage: deleted` and `how` | one-of | The third stage. `how` says, in the users' words, what the upgrade does to the ones that have it |

A link to a thing that people can remove says what happens when the linked thing is removed. A required link to one thing can't just lose its link.

### When a rule is tightened

A rule that now refuses data the app may already keep says what happens to that data, in users' terms ([M4-01.R5](../../backlog/features/M4-01.md#m4-01r5-a-changed-rule-says-what-happens-to-data-it-now-refuses)): keep it as it is; keep it, but require a fix when it is next changed; or fix it during the upgrade, saying how. The sentence follows the rule it is about, in a Rules cell or at the end of a rule of its own. The model carries it as `existing-data` on that rule, and adapters carry it into their migrations ([ADR 0003](../../decisions/0003-adapter-mechanism.md), `apply`; M4-02).

A tightened rule is found by comparing the requirements before and after a change. Making a text one line where it could run over several, making a detail required, lowering a limit, narrowing a range, keeping fewer decimal places, removing an option or adding no-two-the-same are tightenings the core finds by itself. A rule of its own is a statement, so whoever changes it says whether it now refuses what was allowed, and if it does, adds the clause. The clause stays with the rule until the rule is next changed, when it is replaced or removed.

**A change to a detail's kind** (1.1), such as a link to many becoming a link to one, or a text becoming a date, may refuse data too, but a kind isn't a rule. So its clause is the first sentence of the detail's Rules cell, before any rule, and the model carries it as `existing-data` on the detail. A whole number becoming a number refuses nothing, so it needs none.

### Removing a choice

Removing a choice from a one-of (1.1) never just drops it, because things already kept may hold it. The Rules cell says, for each choice removed, how far its removal has gone, in three stages. Each is recorded in the model as a `removed-choice` rule, with the choice and the stage:

1. **Deactivated:** `C is no longer offered, and ones that have it keep it.` Nobody can choose it, for a new one or a change. The ones that have it keep it, and nothing breaks. Offering the choice again, by putting it back in the kind, reverses it.
2. **Archived:** `C is archived, and ones that have it must be changed soon.` Still nothing is destroyed. The ones that have it are shown as holding an out-of-date choice, which needs resolving soon.
3. **Deleted:** `C is deleted: during the upgrade, how.` The tidy-up. The upgrade changes every one that has it, as `how` says, and records each change it makes: which one, and its value before and after, whether or not the thing keeps a change history.

The stages go forward, one change at a time or straight to a later stage. A removed choice's sentence stays until it is deleted, and can then be taken out in a later change; before that, the choice is either still removed or offered again. Once deleted, a choice can't go back to an earlier stage, since the data has been changed. A choice offered again has no `removed-choice` rule.

## Writing it: the requirements document

A Markdown document with a front matter block ([ADR 0004](../../decisions/0004-document-formats.md)). The worked example, [`examples/requirements.md`](examples/requirements.md), shows every part.

```markdown
---
format: requirements/1
---
# Tool library

Neighbours lend each other tools.

### THING-tool: Tool

Something the library lends.

- **Can be:** added, changed, removed
- **Change history:** kept

| Id | Detail | Kind | Rules |
|---|---|---|---|
| tool.name | Name | Text | Required. One line. At most 60 characters. No two the same, ignoring upper and lower case. |

- **RULE-tool-reference:** A tool's reference is "T-" followed by a number, counting up from 1.
- **NEED-two-at-once** (two people at once): Two volunteers can work at the same time. The same thing is a whole Tool.
```

### Reading the Markdown

The core is the only reader ([ADR 0002](../../decisions/0002-requirements-language.md)). It reads these parts, and nothing else. Everything else is for people, including headings without an id, which may group the constructs however the writer likes.

1. **Front matter:** `format: requirements/1`. Its major version is the language's major version. Unknown fields are ignored, so a later minor version can add some.
2. **The app:** the first `#` heading is the app's name. The paragraphs after it, up to the next heading, are its description.
3. **A construct heading:** `### <ID>: <Name>`, where the id starts `THING-`, `PERSON-` or `SCREEN-`. The paragraphs after it are its description. Its part ends at the next heading of any level.
4. **Under a thing:**
   - `- **Can be:** ` followed by any of `added`, `changed`, `removed`, separated by commas, or `only added by the app`. Without the line, people can add, change and remove one.
   - `- **Change history:** kept` when the app keeps every change to one: who changed which detail, when, and its value before and after. Without the line, it isn't kept.
   - One details table, headed exactly `| Id | Detail | Kind | Rules |`, with one row per detail. A thing has at least one detail.
5. **Under a person:** each bullet is one thing that kind of person may do (`can`).
6. **Under a screen:** each bullet, nested ones included, is one thing it shows or lets people do (`statements`). A screen has at least one.
7. **A rule of its own:** a bullet `- **RULE-<words>:** <statement>`, anywhere. Written under a thing, the model records that thing as its `on`.
8. **A need:** a bullet `- **NEED-<words>:** <statement>`, anywhere. A need about two people changing things at the same time is written `- **NEED-<words>** (two people at once): <statement>`, and says, for each thing it covers, `The same thing is a whole <Thing>.` or `The same thing is one detail of a <Thing>.` ([M4-01.R3](../../backlog/features/M4-01.md#m4-01r3-one-set-of-definitions-is-written-to-drive-every-adapter-with-rules-defined-once)).
9. **Several documents:** an app's requirements may be split across several documents in its `requirements/` folder. They read into one model, so ids are unique across all of them, and one document holds the app heading.

Statements are kept whole in the model, in the writer's words, including any sentence the reader also records as structure.

## Reading it: the requirements model

A JSON document ([ADR 0004](../../decisions/0004-document-formats.md), decision 2), checked by [`requirements.schema.json`](requirements.schema.json). The worked example is [`examples/model.json`](examples/model.json).

| Field | What it holds |
|---|---|
| `language` | The full language version, major and minor, such as `1.1` |
| `app` | `name`, and *optionally* `description` |
| `people` | *Optional.* Each person's `id`, `name`, *optional* `description` and `can` |
| `things` | Each thing's `id`, `name`, *optional* `description`, `can-be` (any of `added`, `changed`, `removed`), `history` (true or false) and `details` |
| `details` (of a thing) | Each detail's `id`, `name`, `kind`, for a one-of its `options`, for a link its `to` and `many`, *optionally* `existing-data` about a change to its kind (1.1), and its `rules` |
| `rules` (of a detail) | Each rule's `id`, `rule` and the values that rule takes, as in [A detail's rules](#a-details-rules), and *optionally* `existing-data` |
| `rules` | *Optional.* Each rule of its own: `id`, `statement`, *optional* `on` (a thing's id) and *optional* `existing-data` |
| `needs` | *Optional.* Each need's `id`, `kind` (`general` or `two-people-at-once`), `statement`, and for two people at once its `same-thing`: each thing it covers, and whether the same thing `is` a `whole` one or `one-detail` |
| `screens` | *Optional.* Each screen's `id`, `name`, *optional* `description` and `statements` |

The model has no field a technology could use: no stored form, no type of a technology, no key, no index, no address and no mechanism. A field the schema doesn't name is refused, so nothing can be added to it outside a Change.

### Rules the schema can't express

1. **Ids are unique** across the model, and a detail's id starts with its thing's id without `THING-`, then a full stop.
2. **Two things never have the same name**, so a link's `<Thing>` names exactly one.
3. **A detail has each rule at most once**, except `removed-choice`, which it has once for each choice removed, and only the rules its kind allows, as in [A detail's rules](#a-details-rules). A text says `lines`, and a number says `decimal-places`, unless the app gives it. Only a text is compared `ignoring-case`.
4. **A detail the app gives** has no `required` and no `starts-as` rule. `who-added-it` is a text; `when-it-was-added` is a date, or a date and time; `as-rule-says` is a text, a whole number or a date, and its `see` names a rule of its own.
5. **A one-of starts as one of its options.** A removed choice isn't one of its options, and its id is the detail's id, a slash, `removed-choice-` and the choice in lower-case words joined by hyphens (1.1).
6. **A link** links to a thing in the model. A link to a thing that people can remove has a `when-linked-removed` rule. A required link to one thing doesn't `unlink`.
7. **`on` and `same-thing`** name things in the model.
8. **Each rule is defined once** ([M4-01.R3](../../backlog/features/M4-01.md#m4-01r3-one-set-of-definitions-is-written-to-drive-every-adapter-with-rules-defined-once)): a detail's rule is written with the detail, never repeated on a screen, a person or another rule, and nothing says how a rule is enforced. The core's check for this is M4-01.T2.

## What the language never holds

The language has no word for, and the check refuses: tables, columns, column or data types, keys, indexes, object-relational mappings, queries, stored files, endpoints, frameworks, products, vendors, hosts or providers, or how something is done, such as synchronously, in threads, in queues or from a cache ([ADR 0002](../../decisions/0002-requirements-language.md), section 3). This is held three ways: the model's schema has no construct for any of them; `quorfee check` looks for technology terms in requirements documents (M2-04); and the Business Analyst (`keep-requirements-technology-free`) challenges any that creep in.

A goal **may name an open standard or a compliance goal**, such as "Signing in is OAuth 2.0 compliant" or "Every screen meets WCAG 2.2 level AA", as a need's statement. It never names the product that meets it. Which standards count as open standards is the owner's list (M2-04.R2).

## Why each construct is here (M4-01.R2)

Each construct is in the language because a sample requirement needs it, and none is about one domain. The sample requirement behind each is listed in the trace kept with the sample domains (M4-07), so that no sample-domain term enters this contract. In general terms:

| Construct | Needed for |
|---|---|
| Person, and what they may do | A sample with permissions that differ by kind of person, and one where everyone may do everything but gives their name |
| Thing, with `can-be` | Every sample keeps things. Some things are never removed, and some are only added (a discussion's comments, written once) |
| `history` | Every item in one sample keeps a record of the changes made to it ([M4-01.R4](../../backlog/features/M4-01.md#m4-01r4-the-language-can-express-both-sample-domains-without-domain-specific-constructs)) |
| Text, `lines` | Names and titles on one line; statements and free-text discussion over several (M4-01.R4) |
| Whole number, `between` | A whole number limited to a range, such as from 1 to 117 |
| Number, `decimal-places` | A value kept to one decimal place |
| Date, date and time | A day something happens on; when a comment or a change was made |
| One-of, `starts-as` with `people-can-choose` | A priority that starts at a default people can change, next to a status that starts fixed ([Change 0005](../../changes/0005-feasibility-spike-decision.md)) |
| Link, and links to many | One thing belonging to another, and many-to-many relationships (M4-01.R4) |
| `when-linked-removed` | A linked thing that can't be removed while in use; removing one thing removing only its links; removing one thing removing what belongs to it |
| `required`, `at-most-characters`, `no-two-the-same` with `ignoring-case` | Required names, length limits, and names no two of which are the same, ignoring upper and lower case |
| `given-by-app` | A reference the app gives, counting up from 1; the author and time of a comment or a change |
| Rule of its own, with `on` | Rules across things or over time, such as something that can't be removed while anything belongs to it, or what one save writes to the history |
| `existing-data` | A length limit lowered, and a range added, over data already kept ([M4-01.R5](../../backlog/features/M4-01.md#m4-01r5-a-changed-rule-says-what-happens-to-data-it-now-refuses)); on a detail, a link to many becoming a link to one (1.1) |
| `removed-choice`, with its three stages | A choice a one-of no longer offers, over things already kept that hold it (1.1) |
| Need, and two people at once with `same-thing` | Two people at once, with the granularity named; keeping everything through a restart and an upgrade; sign-in and accessibility goals |
| Screen | Lists and screens described by what they show and allow |

**Left out, because no sample requirement needs it yet** (M4-01.R2): amounts of money, yes-or-no details (a one-of with two options says it), a shortest length, a lowest or highest number on its own, patterns a text must match, details worked out from others, pictures and attachments, and times without a date. Each is a minor version when a requirement needs it. **Workflow inside an app** (states, steps and approvals) is added by M4-05; until then a status is a one-of, and its steps are rules of their own. **Checkable permissions** are added by M4-04; until then a person's `can` is in their own words.

## Versions

- The language's version is the model's `language`, major and minor. Its major version is the `format: requirements/<major>` of the documents and the `requirements/<major>` of this contract's schema ([ADR 0002](../../decisions/0002-requirements-language.md), section 4).
- Adding an optional construct, kind or rule is a minor version, made through a Change. Anything that would change what an existing requirement means is a major version, made through a Change, with a way to read older requirements into the new model.
- Adapters declare which language versions they consume ([ADR 0003](../../decisions/0003-adapter-mechanism.md)), and the core refuses a combination that isn't declared.

## Decisions made beyond the requirements

Recorded so the next change reads them rather than re-deciding them ([CONSISTENCY.md](../../CONSISTENCY.md)):

1. **A relationship is a detail whose kind is a link**, with `many` for a link to any number, rather than a construct of its own. It then has an id, rules (required, no two the same, what happens on removal) and a place in the change history like any other detail. "At most one on the other side" is `no-two-the-same` on the link; anything else about the other side is a rule of its own.
2. **A detail's rules are fixed sentences**, and a sentence the language doesn't know is refused rather than kept as prose. Anything else is a rule of its own, with its own id, so every rule has an id (M4-01.R3) and a rule never hides in a cell.
3. **A detail's rule ids are made from the detail's id and the rule's name** (`tool.name/at-most-characters`), so writers don't invent them, and they stay the same when the sentences move about.
4. **Every text says one line or several, and every number says its decimal places.** Both were decided differently by each generation in the feasibility spike when left unsaid ([Change 0005](../../changes/0005-feasibility-spike-decision.md)), and making them explicit means removing one is a change of rule, which can carry an existing-data clause.
5. **What happens when a linked thing is removed is said on every link** to a thing people can remove, for the same reason.
6. **`Can be` defaults to added, changed and removed, and history to not kept**, so the common case needs no line, and the exceptions are explicit.
7. **Statements are kept whole** in the model, even where part of one is also read as structure (an existing-data clause, a same-thing sentence), so nothing the writer said is lost.
8. **Field names are lower-case words joined by hyphens**, as in the other documents' contracts (`interview/1`, `profile/1`). ADR 0002's sample model was illustrative.
9. **A field the schema doesn't name is refused** in the model, unlike documents people write, where unknown fields are ignored. The model is written only by the core, and a field outside the schema is how technology would get in.
10. **The worked example is a made-up app outside both sample domains**, and the trace from each construct to its sample requirement is kept with the sample domains, because a sample-domain term may not appear in `contracts/` (the layout's dependency rule, [ADR 0008](../../decisions/0008-quorfee-repository-layout.md)).
11. **The front matter holds only `format`.** The app's name is its first heading, which people read anyway.
12. **Removing a choice has three stages, decided by the owner** (20 December 2026, [Change 0019](../../changes/0019-staged-removal-of-a-choice.md)): deactivated, a quick fix that breaks nothing and can be reversed; archived, still destroying nothing but clearly out of date; and deleted, the tidy-up, with every change recorded. The stages are a rule of the detail, so each has an id and moves forward through Changes like any other rule.
13. **A kind's existing-data clause opens the Rules cell**, since every other existing-data sentence follows the rule it is about, and the kind comes before every rule. It is the same three sentences as a rule's, so nothing new is learnt.
