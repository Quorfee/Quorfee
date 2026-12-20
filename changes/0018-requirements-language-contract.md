# Change 0018: The requirements language contract

- **Status:** Proposed. Approved and applied when the owner approves the pull request that adds it, the one for M4-01.T1 (Quorfee/Quorfee#139).
- **Kind:** One contract added: the requirements language and its model (`requirements/1`, language version 1.0). No existing contract changes. No Vision document changes. One Task is added: M4-01.T3 (Quorfee/Quorfee#273), for M4-01.R5, which had none. No Feature, Requirement or Test is added, removed or reworded.
- **Requested by:** owner, 19 December 2026, approving the start of M4-01.T1, under the owner's rule that a contract change is always recorded as a Change ([Change 0015](0015-change-and-log-commands-in-the-cli-and-tool-server-contracts.md))
- **Drafted by:** an AI agent session, acting for the business analyst role (`capture-requirements`), working M4-01.T1
- **Gate:** owner (every contract is changed only through a Change, [contracts/README.md](../contracts/README.md) and each contract's status line)
- **Builds on:** [ADR 0002](../decisions/0002-requirements-language.md) (the language's shape), [ADR 0004](../decisions/0004-document-formats.md) (document formats), [Change 0005](0005-feasibility-spike-decision.md) (the spike's recommendations for the language)

> This record's format is provisional. Quorfee's own records move to the `change/1` format of [contracts/change](../contracts/change/README.md) through a later Change, which this one doesn't attempt.

## What was raised

ADR 0002 decided how requirements are written (structured Markdown, read by the core into a language-neutral model) and which kinds of thing the language holds. It left the constructs, the exact syntax and the model's schema to M4-01, each construct justified by a sample requirement (M4-01.R2). Everything Iteration 4 defines an app with, and every adapter after it, reads this contract.

## What changes

1. **[The requirements language contract](../contracts/requirements/README.md)** (`requirements/1`, new, [schema](../contracts/requirements/requirements.schema.json)):
   - the seven constructs of ADR 0002 (person, thing, detail, relationship, rule, need, screen), each with an id;
   - eight written kinds of detail and a fixed set of rule sentences, each with the form it takes in the model;
   - the existing-data clause for a tightened rule (M4-01.R5), the granularity of "the same thing" for two people at once, and whether people can change each default (M4-01.R3);
   - how the Markdown is read, the model's fields, the rules a schema can't express, and what the language never holds;
   - a worked example outside both sample domains, [`examples/requirements.md`](../contracts/requirements/examples/requirements.md), and the model it reads into, [`examples/model.json`](../contracts/requirements/examples/model.json).
2. **[The trace to the sample domains](../samples/requirements-language-trace.md)** (new): the sample requirement behind each construct, which M4-07 includes when it writes the sample sets.
3. **M4-01.T3** (Quorfee/Quorfee#273, new Task): the core refuses a tightened rule with no existing-data clause, and raises an informer with the three options.

## Why this shape

- **The smallest language both sample domains need** (M4-01.R2). What no sample requirement needs yet (amounts of money, yes-or-no details, patterns, worked-out details, attachments) is left out, to be added as a minor version when a requirement needs it.
- **Fixed sentences for a detail's rules**, refused when unknown, so every rule has an id and nothing a machine should read hides in prose.
- **Explicit where the spike found drift**: one line or several, decimal places, defaults people can or can't change, what happens when a linked thing is removed, and the granularity of two people at once.
- **A strict model.** It is written only by the core, so a field outside the schema is refused, and nothing technical can be added to it outside a Change.
- **The trace with the samples, not the contract**, because the layout's dependency rule keeps sample-domain terms out of `contracts/`.

## After approval

- **20 December 2026, the owner's answers to the pull request's informers:** M4-01.T3 is folded into M4-01.T2 (Quorfee/Quorfee#140), which now implements M4-01.R5 as well as M4-01.R3; #273 is closed. The sample requirements the [trace](../samples/requirements-language-trace.md) adds are accepted as inputs to M4-07.
