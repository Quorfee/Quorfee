# Change 0027: Purging in the repository capability, Change record and decision log contracts

- **Status:** Proposed. Approved and applied when the owner approves the pull request that adds it, for M2-09.T1 (Quorfee/Quorfee#283).
- **Kind:** Three contracts changed by optional additions: the repository capability (`repository/1`) gains the optional `purge` operation; the Change record (`change/1`) gains `purge`, `purge-described` and `salt`; the decision record (`decision/1`) gains `salt`. One contract gains a new major version: the decision log entry, `decision-log/2`, without `path` and with a `purged` event. One decision record added, [ADR 0013](../decisions/0013-purging-recorded-history.md), which supersedes [ADR 0010](../decisions/0010-repository-capability.md) in part, and a note on ADR 0010 that says so. The glossary gains "Purge". No Vision document changes. No Feature, Requirement, Test or Task is added, removed or reworded.
- **Requested by:** owner, 21 December 2026, asking for M2-09 to start once M2-07 closed; under the owner's rule that a contract change is always recorded as a Change ([Change 0015](0015-change-and-log-commands-in-the-cli-and-tool-server-contracts.md))
- **Drafted by:** an AI agent session, acting for the architect role (`guard-contracts`), working M2-09.T1
- **Gate:** owner (every contract is changed only through a Change, [contracts/README.md](../contracts/README.md) and each contract's status line; a decision record needs the owner's approval)
- **Builds on:** [Change 0020](0020-repository-capability-and-inheritance-contracts.md), which left room in the repository capability for M2-09's purge; [M2-09](../backlog/features/M2-09.md)

> This record's format is provisional, as Change 0018's is.

## What was raised

M2-09 asks that information revealed by accident can be purged from everything a suite holds, history included, through a gated Change recorded without repeating what it removed. Three things already recorded stood in the way: ADR 0010's "never rewrites what is already recorded"; the decision log's rule that nothing follows a final status; and a log that keeps, for ever, each record's path (whose file name carries its title) and a hash of each version, against which a guess at what was purged could be tested.

## What changes

1. **[ADR 0013](../decisions/0013-purging-recorded-history.md)** (new): an adapter that can rewrite its history offers an optional `purge` operation; ADR 0010's "never rewrites" stands for everything else. A purge is a Change, logged as a step of its own, and the log keeps nothing a purge would need to change.
2. **[The repository capability](../contracts/capabilities/repository/README.md#purging-optional)** (`repository/1`, [schema](../contracts/capabilities/repository/repository.schema.json)): the optional `purge` operation, its input (the texts, and the Change that approved it) and result (counts of what held a text, and the places it couldn't reach), and its rules: a fixed placeholder, exact matching, texts written nowhere, everything else kept, and an adapter that can't rewrite history simply not offering it. Hosting capabilities, when written, offer a purge or declare they can't.
3. **[The Change record](../contracts/change/README.md#a-purge)** (`change/1`, [schema](../contracts/change/change.schema.json)): `purge` (the kind: `credential`, `personal`, `confidential` or `other`) and `purge-described` (in the requester's words) mark a purge, and rules say it holds none of what it purges, who approves it until M3-10, what `affects` names, how it is applied once approved (in a step of its own, since the core never keeps the text), how inherited copies are reached and what is told. `salt`, a random value new at every step.
4. **[The decision record and log](../contracts/decision/README.md)** (`decision/1`, [schema](../contracts/decision/decision.schema.json)): `salt`. A new log entry format, `decision-log/2` ([schema](../contracts/decision/v2/decision-log.schema.json)): no `path`, a record found by its kind and id; a `purged` event that can follow any status and names the purge's Change. A log begun in `decision-log/1` keeps its lines and carries on in `decision-log/2`. A worked [purge example](../contracts/decision/examples/purge/).
5. **Contract tests**: [`test_change_contracts.py`](../scripts/contracts/test_change_contracts.py) and [`test_repository_contract.py`](../scripts/contracts/test_repository_contract.py) check the new schemas, the purge example and its log, and the purge call.

## Why this shape

- **The adapter rewrites history, not the core**, so the core still names no version control system (ADR 0010, principles 1 and 7), and an adapter that can't is still usable, with an informer, rather than refused.
- **A purge is an ordinary Change with two extra fields**, so the commands, the log and the checks already there carry it.
- **`decision-log/2` and `salt`** are what M2-09.R2's "nothing the log keeps for ever carries information that might later need purging" takes: a path can carry a title, and a plain hash of a record that held a sentence lets anyone with the purged record test guesses at it.
- **The core keeps writing `decision-log/1` until M2-09.T2**, since it builds the schemas in; the new major version's schema waits in `contracts/decision/v2/`, out of the bundle's formats, so nothing the core does today changes with this Change.

## After approval

M2-09.T2 builds the core's side (proposing and applying a purge, `decision-log/2`, salts, inherited copies and app memory, informers) and M2-09.T3 meets `purge` in the reference repository adapter.
