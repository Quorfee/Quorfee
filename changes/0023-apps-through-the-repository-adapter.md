# Change 0023: Apps made, checked and moved out through the repository adapter

- **Status:** Proposed. Approved and applied when the owner approves the pull request that adds it, the second one for M2-07.T4 (Quorfee/Quorfee#289).
- **Kind:** Two contracts changed, by optional additions: the command line contract (`cli/1`) and the tool server contract (`tool-server/1`). Three contracts gain recorded decisions, which change no field: the suite description (`suite/1`), the app description and inherited copy (`app/1`, `inherited/1`) and the repository capability (`repository/1`). Nothing already valid changes meaning. No Vision document changes. No Feature, Requirement, Test or Task is added, removed or reworded.
- **Requested by:** owner, 20 December 2026, asking for the next backlog item after the first pull request for M2-07.T4 merged; under the owner's rule that a contract change is always recorded as a Change ([Change 0015](0015-change-and-log-commands-in-the-cli-and-tool-server-contracts.md))
- **Drafted by:** an AI agent session, acting for the application developer role (`build-app`), working M2-07.T4
- **Gate:** owner (every contract is changed only through a Change, [contracts/README.md](../contracts/README.md) and each contract's status line)
- **Builds on:** [Change 0020](0020-repository-capability-and-inheritance-contracts.md), [Change 0021](0021-check-command-and-apps-in-status.md) and [Change 0022](0022-repository-adapters-beside-quorfee.md)

> This record's format is provisional, as Change 0018's is.

## What was raised

M2-07.R3 asks that an app can be made inside its suite or as a standalone app repository with a pinned copy, and moved out later with its history, and that inheritance is checked one way. Until now `quorfee init --app` and the tool server's `project.create` with `app` were refused as not available, an app inside a suite on an earlier suite version wasn't checked (core decision 47), a standalone app's suite version was never shown (decision 53), and the scan for secrets skipped every folder whose name starts with a dot (decision 52), all because the core couldn't reach a repository adapter. The first pull request for M2-07.T4 gave it one.

## What changes

1. **[The command line contract](../contracts/cli/README.md)** (`cli/1`, [schema](../contracts/cli/cli.schema.json)):
   - `init --app` makes an app inside the suite, or with `--suite <folder>` a standalone app repository holding the inherited copy, read from the suite's history at its version, and lists it in `suite.md`. Each is recorded through the suite's repository adapter.
   - A new command, `move-app --id <id> --to <folder>`, moves an app out of the suite with its history: the changes that touched its folder are built into its own repository through `export` and `import`, the inherited copy is pinned there, and the suite records the app removed and listed.
   - `check` reads an app on an earlier suite version against the suite's files as they were, and scans every folder but the adapter's own; `check` and `serve` take `--adapters`; `export` also exports a standalone app repository; `status` reads each standalone app's suite version through the adapter.
   - What `--json` writes gains an `app` object, from `init --app` and `move-app`, and `move-app` in `command`.
2. **[The tool server contract](../contracts/tool-server/README.md)** (`tool-server/1`): `project.create` provisions the suite through the free, local repository adapter beside quorfee, made by the caller; with `app: true` it makes an app inside the server's suite.
3. **Recorded decisions:** a suite's `location` and a stamp's `source` are folders on this machine, from the suite's or the app's folder, until repositories are shared across machines (M4-09) ([suite contract](../contracts/suite/README.md), decision 5; [app contract](../contracts/app/README.md), decision 10); a suite version's files are those of the change that first gave `suite.md` that version (app contract, decision 9); an app moved out keeps its changes as one line of history (app contract, decision 11); and the scan's dot-folder rule now applies only when no adapter can be asked ([repository capability](../contracts/capabilities/repository/README.md), decision 9).
4. **The reference repository adapter**: when files can't be moved because they were already written as recorded, or the owner edited one, only git's index follows the accepted state, so git shows only real differences ([its README](../adapters/repository/git/README.md), decision 3).

## Why this shape

- **One command makes an app either way**, since both make a new app the same way, and the layout is the same inside and standalone (ADR 0009).
- **Moving out is a command of its own**, since it changes two repositories and keeps what exists rather than making anything new.
- **Through `export` and `import`**, so any adapter that meets the contract can move an app, with who, when and why kept exactly, and nothing recorded is rewritten.
- **A location is a folder for now, said plainly**, rather than a format the core can't check: M4-09.T1, which shares repositories across machines, says what else it may be.
