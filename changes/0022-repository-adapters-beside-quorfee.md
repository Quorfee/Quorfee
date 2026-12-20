# Change 0022: Repository adapters beside quorfee, provisioning and export

- **Status:** Proposed. Approved and applied when the owner approves the pull request that adds it, the first one for M2-07.T4 (Quorfee/Quorfee#289).
- **Kind:** Three contracts changed, each by optional additions only: the repository capability (`repository/1`) declaration gains `own-folders` and an interim `package`; the profile (`profile/1`) allows a profile that holds only its adapter bindings, before the setup interview; the command line contract (`cli/1`) gains an `export` command, three `init` flags, an `--adapters` flag and a `repository` object in what `init` and `status` write. Nothing already valid changes meaning. No Vision document changes. No Feature, Requirement, Test or Task is added, removed or reworded.
- **Requested by:** owner, 20 December 2026, choosing "Ship them beside quorfee" when asked how quorfee finds repository adapters before the adapter manifest (M4-03); under the owner's rule that a contract change is always recorded as a Change ([Change 0015](0015-change-and-log-commands-in-the-cli-and-tool-server-contracts.md))
- **Drafted by:** an AI agent session, acting for the application developer role (`build-app`), working M2-07.T4
- **Gate:** owner (every contract is changed only through a Change, [contracts/README.md](../contracts/README.md) and each contract's status line)
- **Builds on:** [Change 0020](0020-repository-capability-and-inheritance-contracts.md) (the repository capability) and [Change 0021](0021-check-command-and-apps-in-status.md) (M2-07.T4 split out of T2)

> This record's format is provisional, as Change 0018's is.

## What was raised

M2-07.R1 asks that `quorfee init` make the suite repository through the repository adapter, and M2-07.R2 that it propose a free, local adapter. The core had no way to find an adapter: the adapter manifest and how adapters are installed come with M4-03 (Iteration 4), and the setup interview's owner choice of 18 December 2026 (Quorfee/Quorfee#272) said there is no stopgap list of adapters.

The options put to the owner were (1) ship repository adapters beside quorfee, each declaring enough to be found and started, (2) name the adapter's folder on every command, or (3) wait for M4-03. The owner chose (1).

## What changes

1. **[The repository capability](../contracts/capabilities/repository/README.md)** (`repository/1`, [schema](../contracts/capabilities/repository/repository.schema.json)): a declaration may name `own-folders`, the folders at the repository's root where the technology keeps its store, which are never recorded or checked as the suite's files; and an interim `package` (`id`, `name`, `free`, `run`) that says how to find and start the adapter until the adapter manifest replaces it. Overrides the "no stopgap list" choice for this one capability only.
2. **[The profile](../contracts/profile/README.md)** (`profile/1`, [schema](../contracts/profile/profile.schema.json)): rule 5, a profile may hold only `format` and `adapters` before the setup interview has run, so `init` can record which adapter keeps the suite's history; the interview keeps those bindings when it writes the rest. A profile with `interview` must also have `owner-type`, as before.
3. **[The command line contract](../contracts/cli/README.md)** (`cli/1`, [schema](../contracts/cli/cli.schema.json)):
   - `init` takes `--repository-adapter`, `--adapters` and `--by`. It finds the installed repository adapters, proposes the one free local adapter (or uses the one named), binds it in the profile, and records every file it wrote as the suite's first change, by `--by` (default: the account's name). If recording fails, it undoes everything it made. With no adapter installed it still makes the suite, and says its history isn't kept.
   - `export --to <empty folder>` writes the suite's history in the neutral format (`repository-history/1`) through the bound adapter.
   - `status` takes `--adapters`; `init` and `status` write a `repository` object (the bound adapter's id, name, and whether it is installed).
4. **The core and Quorfee's packages** (M2-07.T4): the core runs adapters as ADR 0003 says, one process per operation; the packages ship the reference repository adapter in an `adapters` folder beside `quorfee`.

## Why this shape

- **Beside quorfee, as the bundle is.** One download works, with nothing more to install than Git and Python, and nothing to type on every command.
- **`package` is interim and small.** It holds only what quorfee needs to find and start an adapter; M4-03's manifest replaces it, so nothing else should come to rely on it.
- **The adapter names its own folders**, so the core never names a version control system, yet never records the store as part of the suite.
- **A bindings-only profile** rather than a second file: the binding lives where the interview will keep it, and the interview's questions are unchanged.
- **`init` without an adapter still works**, and says so plainly, so the owner can try Quorfee before setting anything else up.
