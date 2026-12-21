# ADR 0013: Purging information revealed by accident from recorded history

- **Status:** Proposed. Accepted when the owner approves the pull request that adds it, for M2-09.T1 (Quorfee/Quorfee#283), through [Change 0027](../changes/0027-purge-in-the-repository-change-and-decision-log-contracts.md).
- **Feature / Task:** M2-09 / M2-09.T1 (Quorfee/Quorfee#283)
- **Implements:** [M2-09.R1](../backlog/features/M2-09.md#m2-09r1-revealed-information-can-be-purged-from-everything-the-suite-holds-history-included) (the last criterion: purging is a repository operation adapters declare, and ADR 0010 is changed only by a decision that supersedes it), [M2-09.R2](../backlog/features/M2-09.md#m2-09r2-a-purge-is-gated-and-recorded-without-repeating-what-it-removed)
- **Drafted by:** an AI agent session, acting for the architect role (`guard-contracts`)
- **Gate:** owner (needs owner approval: yes)
- **Layer:** Contracts (the repository capability, the Change record and the decision log), Adapters (how each technology rewrites its history)
- **Supersedes, in part:** [ADR 0010](0010-repository-capability.md): the `record` operation's "Never rewrites what is already recorded", for adapters that offer `purge`. The rest of ADR 0010 stands.
- **Related:** [SECURITY_MANAGEMENT.md](../SECURITY_MANAGEMENT.md), [SUITE_REPOSITORY.md](../SUITE_REPOSITORY.md), [INFORMERS.md](../INFORMERS.md), [ADR 0009](0009-suite-and-app-repository-layouts.md) (layouts and inheritance)

## Context

ADR 0010 decided that a repository "never rewrites what is already recorded". That is right for every ordinary change: history is how a suite shows who changed what and why.

It is wrong for one kind of change. When a credential, someone's personal details or confidential business news is written into a suite by accident, leaving it in history leaves it readable by anyone who can read the repository, for ever (M2-09). The owner raised it on 20 December 2026 with planned job cuts written as an idea on a backlog. Purging is the strongest kind of removal: unlike deactivating or archiving, it leaves nothing to read.

Three things already recorded stood in the way:

1. ADR 0010, and rule 1 of the repository capability, forbid rewriting history.
2. The decision log's rule 6 allows no step after a Change or decision reaches a final status, so a Change that has been approved could never be purged.
3. The log keeps, for ever, each record's path, whose file name carries the record's title, and the SHA-256 of each record at each step. A record that held the text is only a guess away from it: anyone who has the purged record can try each guess in its place and compare the hash. M2-09.R2 asks that nothing the log keeps for ever carries information that might later need purging, and that no record holds anything from which the text could be rebuilt, such as a hash of it.

## Options

| Option | For | Against |
|---|---|---|
| **A. An optional `purge` operation that adapters declare, a purge step in the decision log, and a log that keeps nothing a purge would need to change** *(recommended)* | Each technology rewrites history its own way, so the core still names none. An adapter that can't rewrite history simply doesn't declare it, and the core raises an informer. The log still verifies after a purge, so tampering is still shown. | A new major version of the log entry, because a field goes. Each record gains a random value that changes at every step. |
| **B. Never rewrite history; replace the text in the current files only** | Nothing in ADR 0010 changes. | The text stays readable in history for ever, which is what M2-09 exists to stop. |
| **C. Let the core rewrite history itself** | One way of doing it for every technology. | The core would have to know each version control system, against principles 1 and 7, and ADR 0010's capability. |
| **D. Encrypt every governed file, and purge by destroying a key** | Removing a key is quick. | Builds key management into every suite, puts a cost and a single point of failure where there was none, and doesn't reach text already shared. Out of proportion for an accident. |

## Decision: Option A

### 1. `purge` is an optional repository operation

The repository capability gains an optional operation, `purge`, in a minor version of `repository/1` (room ADR 0010 and the contract already left). An adapter that offers it lists it under `operations`. Given texts, it removes every one of them from everything the repository keeps: every file's content at every point, every path, and the reasons, as `why`, of every change and proposal, putting a fixed placeholder in their place. It is called only once the purge's Change has passed its gate, like `accept`.

Rule 1 of the capability, "nothing recorded is rewritten", stays for every other operation, and for every adapter that doesn't offer `purge`. ADR 0010's `record` row is read with this exception.

An adapter that can't rewrite its history doesn't list `purge`, and that is its declaration that it can't. The core then purges the current files through an ordinary `record`, and raises an informer that names the history as unreached, with the options. It never reports success (M2-09.R3).

### 2. A purge is a Change, and the log records it as its own step

A purge is proposed and approved as a Change like any other, with two fields saying what kind of information it was, in the requester's own words, and never the text. Since the core never keeps the text, approving a purge can't apply it: once approved, it is applied by whoever has the text, in a step of its own, as a suite update is taken once approved. Its gate is the responsibility the profile names for it. Until M3-10 lands, it is the owner's approval, recorded in the Change record (M2-09.R2).

The log gains an event, `purged`, which says a record was purged and names the Change that approved it. It can follow any event, a final one included, and changes no status. So a Change approved last year can be purged today, and the log verifies afterwards.

### 3. The log keeps nothing a purge would need to change

A new major version of the log entry, `decision-log/2`, drops `path`. A record is found by its kind and id, in the `changes/` or `decisions/` folder beside the log, so a file whose name revealed something can be renamed without any log line changing.

Each Change and decision record gains a `salt`: a random value, new at every step. The log's hash of a record is then a hash over the salt as well, so it can't be used to test a guess at something purged later. A purge removes the salt of every earlier version of a record it rewrites, along with the text, so the hashes of those versions can never be tested again. The log itself is never rewritten.

A log begun in `decision-log/1` keeps its lines, since rewriting them would break the log's first rule, and carries on in `decision-log/2`. A purge whose text is in the log, such as in an old line's path, is refused with an informer instead.

### 4. What a purge can't reach is told

The adapter reports each place it couldn't reach. The core adds the places no adapter can: copies already cloned, forked, exported or downloaded; a hosting service's caches; an AI provider's conversation history; and the people who have already read it. Where the information is a credential, it says the credential must be replaced. A purge that left a copy is never reported as a success (M2-09.R3).

Hosting capabilities (issue tracking, review, discussion) aren't written yet. Each, when written, offers a purge of its text and that text's edit history, or declares that it can't, and the core raises the same informer (M2-09.R1).

## Consequences

- **M2-09.T1** writes the contracts: the `purge` operation in [the repository capability](../contracts/capabilities/repository/README.md), the `purge` block and `salt` in [the Change record](../contracts/change/README.md), `salt` in the decision record, and `decision-log/2` with the `purged` event in [the decision log](../contracts/decision/README.md), with [Change 0027](../changes/0027-purge-in-the-repository-change-and-decision-log-contracts.md).
- **M2-09.T2** builds the core: the gated purge across the suite repository, inherited app copies and app memory, writing `decision-log/2` and salts, and the informers.
- **M2-09.T3** meets `purge` in the reference repository adapter. The test-only adapter keeps not offering it, which is how M2-09.V3 is tested.
- **ADR 0010** is read with this exception, noted where it says "never rewrites".
