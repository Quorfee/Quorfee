# Change 0020: The repository capability and the inheritance contracts

- **Status:** Proposed. Approved and applied when the owner approves the pull request that adds it, the one for M2-07.T1 (Quorfee/Quorfee#107).
- **Kind:** Three contracts added: the repository capability (`repository/1`, with its neutral history format `repository-history/1`), the app description (`app/1`) and the inherited copy's stamp (`inherited/1`). One contract changed, as a minor addition: the suite description (`suite/1`) gains an optional `apps` field. No Vision document changes. No decision record changes. No Feature, Requirement, Test or Task is added, removed or reworded.
- **Requested by:** owner, 20 December 2026, asking for the next backlog item once M2-06 closed, under the owner's rule that a contract change is always recorded as a Change ([Change 0015](0015-change-and-log-commands-in-the-cli-and-tool-server-contracts.md))
- **Drafted by:** an AI agent session, acting for the architect role (`guard-contracts`), working M2-07.T1
- **Gate:** owner (every contract is changed only through a Change, [contracts/README.md](../contracts/README.md) and each contract's status line)
- **Builds on:** [ADR 0010](../decisions/0010-repository-capability.md) (the repository capability), [ADR 0009](../decisions/0009-suite-and-app-repository-layouts.md) (layouts and inheritance), [ADR 0003](../decisions/0003-adapter-mechanism.md) (the adapter protocol), [ADR 0004](../decisions/0004-document-formats.md) (formats)

> This record's format is provisional, as Change 0018's is.

## What was raised

ADR 0010 decided that the repository is a capability met by adapters, with ten operations, declared limits and a neutral history format, and left the contract to M2-07. ADR 0009 decided the app layout, the pinned copy and its stamp, and left those contracts to M2-07 too. M2-07.T2 (the core), M2-07.T3 (the reference adapter) and M2-09 (purging revealed information) all build on them.

## What changes

1. **[The repository capability](../contracts/capabilities/repository/README.md)** (new, [schema](../contracts/capabilities/repository/repository.schema.json)):
   - what a repository adapter declares: the operations it offers, where it runs, and its limits (access granularity, whether history can be altered outside Quorfee, largest file, binary files, offline);
   - each of the ten operations' input and result, as they travel in the adapter protocol;
   - the rules a schema can't express, among them that nothing recorded is rewritten, and that adapters' ids never go into Quorfee's files;
   - informers instead of weakened gates, and hosting-service features kept as separate, optional capabilities;
   - room for optional operations in later minor versions, which M2-09 is expected to use for a gated purge.
2. **[The neutral history format](../contracts/capabilities/repository/README.md#the-neutral-history-format)** (new, [schema](../contracts/capabilities/repository/history.schema.json)): `history.json` with every change and proposal, and each file's content once, by its hash.
3. **[The app description and inherited copy](../contracts/app/README.md)** (new, [app schema](../contracts/app/app.schema.json), [stamp schema](../contracts/app/inherited.schema.json)): `app.md` with the app's id, name, owner, suite and suite version; the pinned copy and `inherited.json`, with every file's hash and one integrity hash; and the one-way rules of inheritance that `quorfee check` enforces.
4. **[The suite description](../contracts/suite/README.md)** (`suite/1`, changed): an optional `apps` list of the standalone app repositories that inherit from the suite, so a new suite version can be offered to each and `quorfee status` can show their versions.

## Why this shape

- **ADR 0010 and ADR 0009 as written.** The operations, limits, actors, history format, copy and stamp are theirs. This Change writes them down as schemas and fills in only what they left open, each choice recorded in the contract's own "Decisions made beyond the requirements".
- **Adapters' ids stay out of Quorfee's files.** A suite version is found by what `suite.md` says, through `history` and `read`. So a suite moves to another adapter, or has its history purged, without any file needing to change.
- **The purge waits for M2-09.** M2-09's spec asks the repository contract to leave room for a gated purge despite ADR 0010. This Change keeps ADR 0010's "never rewrites what is already recorded" and adds the room: optional operations declared by an adapter, and the existing `history-alterable` limit. The decision that supersedes ADR 0010 for adapters that offer a purge is M2-09.T1's.
- **The suite lists its standalone apps** because it can't otherwise offer them a new suite version (M2-07.R4). An optional field is a minor addition, as the suite contract planned for M2-07.

## After approval

M2-07.T2 builds the core's side (provisioning, inheritance, update offers and checks) and M2-07.T3 the reference repository adapter, each against these contracts.
