# Change 0021: The check command, and apps in the status command

- **Status:** Proposed. Approved and applied when the owner approves the pull request that adds it, the one for M2-07.T2 (Quorfee/Quorfee#108).
- **Kind:** One contract changed: the command line contract (`cli/1`) gains a `check` command, and an optional `apps` list in what `status` writes. Nothing in it changes meaning. No Vision document changes. No Feature, Requirement or Test is added, removed or reworded. One Task is added: M2-07.T4 (Quorfee/Quorfee#289), split out of M2-07.T2.
- **Requested by:** owner, 20 December 2026, asking for the next backlog item, then choosing "Build minimal versions inside M2-07" when told the core had neither a way to run adapters (M4-03) nor `quorfee check` (M2-04); under the owner's rule that a contract change is always recorded as a Change ([Change 0015](0015-change-and-log-commands-in-the-cli-and-tool-server-contracts.md))
- **Drafted by:** an AI agent session, acting for the application developer role (`build-app`), working M2-07.T2
- **Gate:** owner (every contract is changed only through a Change, [contracts/README.md](../contracts/README.md) and each contract's status line)
- **Builds on:** [Change 0020](0020-repository-capability-and-inheritance-contracts.md) (the app description, and the suite's list of standalone apps)

> This record's format is provisional, as Change 0018's is.

## What was raised

M2-07.R3 and R5 say an app that overrides what it inherits, and a repository holding a secret or live data, fail `quorfee check`. M2-04 writes `quorfee check`, but it waits on M2-02, which waits on M2-07. M2-07.R4 asks that `quorfee status` show the suite version each app is on, and `status` said nothing about apps. The repository adapter is reached only once the core can run adapters, which M4-03 plans for Iteration 4.

The options put to the owner were (a) minimal versions inside M2-07, (b) splitting and waiting for M4-03, holding up M2-02, M2-04 and M2-09, or (c) one large pull request. The owner chose (a).

## What changes

1. **[The command line contract](../contracts/cli/README.md)** (`cli/1`, [schema](../contracts/cli/cli.schema.json)): a new `check` command checks a suite or standalone app repository, every app against what it inherits and every file for secrets and live data, and changes nothing; M2-04 adds the suite's own rules to it. `status` lists the suite's apps, sorted by id: each app inside the suite with the suite version its `app.md` gives, and each standalone app repository `suite.md` lists, with its location. A standalone app's version is read through the suite's repository adapter, so until the core reaches one it is `null`, with a notice. An `app.md` that can't be read is a problem.
2. **The core** does both (M2-07.T2).
3. **M2-07.T4** (Quorfee/Quorfee#289, new Task): a minimal runner for repository adapters, following ADR 0003, with provisioning, export, reading earlier suite versions, `init --app` and update offers through it. M4-03 generalises the runner later.

## Why this shape

- **`check` now, extended later.** M2-04 adds the suite's own rules to the same command, so nobody learns a second one.
- **An optional field**, absent when the suite has no apps, so every existing reader of `status` reads it as before.
- **`null`, said plainly, rather than a guess.** A standalone app's version lives in its own repository, which only the repository adapter reaches. What `status` can't see, it says it can't see.
