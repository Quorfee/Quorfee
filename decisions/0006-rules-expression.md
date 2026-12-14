# ADR 0006: How rules are expressed and checked

- **Status:** Accepted by the owner on 14 December 2026. The pull request that added it (Quorfee/Quorfee#215) was merged, and the owner confirmed acceptance.
- **Feature / Task:** M0-02 / M0-02.T3 (Quorfee/Quorfee#87)
- **Implements:** [M0-02.R1](../backlog/features/M0-02.md#m0-02r1-every-core-choice-is-an-owner-accepted-decision-with-options)
- **Drafted by:** an AI agent session, acting for the architect role (`guard-contracts`)
- **Gate:** owner (needs owner approval: yes)
- **Layer:** Contracts
- **Related:** [ADR 0003](0003-adapter-mechanism.md) (the protocol a checker uses), [ADR 0004](0004-document-formats.md) (formats), [ORGANISATIONS.md](../ORGANISATIONS.md), [HI_PROCESS_BASED.md](../HI_PROCESS_BASED.md)

> "Rules" here means the owner's governance rules at suite or app level (M2-04): branding, the sign-in method, where data may be kept, which technology may be used, which gates a change must pass. They are not the rules inside requirements ("no two actors have the same name"), which are part of the requirements language ([ADR 0002](0002-requirements-language.md)).

## Context

- M2-04: confirmed rules can be checked, with readable violations; rule kinds cover branding, the sign-in method, data location, allowed frameworks and process gates; a breach can be recorded and approved, never hidden.
- M2-03: rules are often ingested from the owner's documents, so many start as plain sentences.
- Rules must be readable by the owner, and checkable without the core's language ([LAYERS.md](../LAYERS.md)). Quorfee wraps rather than reinvents ([ETHOS.md](../ETHOS.md), principle 1).

## Options

| Option | For | Against |
|---|---|---|
| **A. A rule document: a plain-words statement, plus an optional check from a small set of declared check kinds, with out-of-process checkers for anything else** *(recommended)* | The statement is always there for people. Common checks (a value from an allowed list, a term that must not appear, a gate that must be passed, a location) need no programming. Anything beyond them is a checker program in any language, through the same protocol as adapters. Rules that can't be checked by a machine still count: a named responsibility confirms them at a gate. | The set of check kinds must be kept small and grown with care. A checker program is code someone has to write and trust. |
| **B. An existing policy language** (for example Rego, Cedar or the Common Expression Language) | Expressive, tested, with tools. | Every owner who wants a checkable rule must learn a programming-like language. Ties every suite's rules to one engine. Most of the rules M2-04 names are simple comparisons that don't need one. |
| **C. Rules as plain sentences, checked by an AI role** | Nothing to learn; ingestion is trivial. | Not repeatable: the same change could pass once and fail the next time. A gate can't rest on it alone. |
| **D. Scripts in a fixed language** | Anything is possible. | Ties rules to one language; hard for owners to read; security risk without the adapter mechanism's limits. |

## Recommendation: Option A

### A rule

```markdown
---
format: rule/1
id: data-stays-in-uk
statement: The owner's live data is kept only in the United Kingdom.
applies-to: [suite, apps]
check:
  kind: allowed-values
  fact: storage.location
  values: [uk]
breach-approved-by: approve-suite-change
---

Our customers' contracts require their data to stay in the UK. Source: data-handling policy, section 3.
```

- **`statement`** is required, in plain words. It is what a violation message quotes.
- **`check`** is optional. Without it, the rule is confirmed by whoever holds the responsibility the workflow names at the relevant gate, and that confirmation is recorded.
- **`breach-approved-by`** names the responsibility that may approve a breach. A breach is recorded with who approved it and why, and is never hidden (M2-04.R3).

### Check kinds

A check compares **facts** with what the rule allows. Facts are named values the core and adapters publish about a suite, an app or a change, with a schema (for example `storage.location`, `identity.standard`, `adapters.in-use`, `change.approvals`, `requirements.terms`). The first kinds, enough for M2-04's list:

| Kind | Checks | Example |
|---|---|---|
| `allowed-values` | A fact is one of a list | Storage location is `uk` |
| `forbidden-values` | A fact is none of a list | No adapter from a list the owner bans |
| `required` | A fact is present and not empty | Every app has a privacy statement |
| `forbidden-terms` | None of a list of terms appears in a set of files | Technology terms in requirements (M2-04.R2, with the owner's list of allowed open standards) |
| `gate-passed` | A change has the approval of a responsibility | Changes to sign-in pass `approve-security` |
| `matches` | A fact matches a pattern | Brand colours come from the theme |
| `checker` | An out-of-process checker program decides | Anything the kinds above can't express |

- Each kind has a schema under `contracts/rule/`. Adding a kind is a contract change, through a Change.
- **A checker** is a program, in any language, run through the adapter protocol ([ADR 0003](0003-adapter-mechanism.md)) for a capability named `rule-checker` with one operation, `check`, defined under `contracts/rule/`, receiving the facts and returning pass, or a violation in plain words. It runs with the same limits as an adapter program, and is pinned the same way.
- **An existing policy engine (Option B) can be used as a checker.** An owner who already has policies in such a language keeps them: a checker adapter wraps the engine. Quorfee doesn't make anyone learn it.

### Violations

A violation names the rule's id, quotes its statement, names the file or change and the fact that failed, and, where it can, says what would satisfy it. It is written for the owner, not for a developer.

## Consequences

- **M2-04** builds the check kinds, the facts the core publishes, breach recording and the built-in technology-terms rule.
- **M2-03** ingests rules as statements first; the check is added when someone confirms it.
- **Adapters** publish the facts about their technology (for example where their storage is), declared in their manifest.
- **M3-03** gates can require that every applicable rule passes, or has an approved breach.
