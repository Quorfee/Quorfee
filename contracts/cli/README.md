# The command line contract (`cli/1`)

- **Status:** Proposed, with the pull request that adds it. Changed only through a Change, like every contract.
- **Feature / Task:** M1-02 / M1-02.T1 (Quorfee/Quorfee#98)
- **Implements:** [M1-02.R1](../../backlog/features/M1-02.md#m1-02r1-a-project-can-be-initialised-inspected-and-upgraded-from-the-command-line-on-every-major-desktop-os), [M1-02.R2](../../backlog/features/M1-02.md#m1-02r2-every-command-can-be-automated)
- **Drafted by:** an AI agent session, acting for the application developer role (`build-app`)
- **Schema:** [`cli.schema.json`](cli.schema.json) (JSON Schema, draft 2020-12), for what `--json` writes. **Worked example:** [`examples/status.json`](examples/status.json)

`quorfee` is Quorfee's command line tool. This document is its contract: the commands, their flags, what they do, the exit codes and the machine-readable output. It is the only thing a user or a script relies on ([ADR 0001](../../decisions/0001-core-and-cli-language.md), rule 4), and Quorfee's conformance tests drive the tool through it alone, so another implementation can be proved by passing them (rule 5).

## Commands

```text
quorfee [--json] [--non-interactive] <command> [flags]
quorfee --help
quorfee --version
```

| Command | What it does |
|---|---|
| `init` | Makes a folder a suite repository: installs the bundle under `.quorfee/`, writes `suite.md`, makes the suite's empty folders, and starts the profile interview |
| `status` | Says what is in a suite repository: the suite, the installed bundle and whether it is valid, whether a roll back is possible, and whether the profile is set up |
| `upgrade` | Moves the installed bundle to a newer release, or rolls back the last upgrade, or repairs a damaged installation |
| `chat` | The chat way in. Not available in this version: it comes with the tool server (M1-04) |

### Flags every command takes

| Flag | Meaning |
|---|---|
| `--help`, `-h` | Writes the help, listing every command and every flag, and does nothing else. Exit 0 |
| `--version` | Writes `quorfee <version>` and does nothing else. Exit 0 |
| `--json` | Writes one JSON object to standard output, as [`cli.schema.json`](cli.schema.json) describes, instead of text for people |
| `--non-interactive` | Never asks a question. Anything that would be asked takes its default, or the command is refused if there is none. A command also never asks when its standard input isn't a terminal |
| `--repository <folder>` | The repository to work on. Default: the current folder |

A flag's value can follow it as the next word, or after `=`, as in `--name=Example`. A flag the command doesn't take, a missing value or a second command is a usage error (exit 2).

### `init`

| Flag | Meaning |
|---|---|
| `--name <text>` | The suite's name. Default: the folder's name. Asked for when the command may ask |
| `--id <id>` | The suite's id. Default: made from the name: lower case, with each run of other characters turned into one hyphen |
| `--bundle <folder>` | The bundle release to install. Default: the `bundle` folder beside the `quorfee` executable, where Quorfee's packages put the release they ship |
| `--app` | Makes an app repository from an existing suite. Not available in this version: it comes with suite-to-app inheritance (M2-07), and is refused with exit 4 |

`init` works in the folder it is given, which may be empty, may not exist yet, or may already hold the owner's files. Until the repository capability lands (M2-07), it doesn't provision a repository through an adapter: the folder is the repository. It never overwrites a file that is already there.

It refuses, writing nothing, when the folder already has a bundle installed or a `suite.md`, when the bundle release is invalid ([bundle contract](../bundle/README.md)), or when the name or id isn't allowed ([suite contract](../suite/README.md)).

Otherwise it:

1. installs the bundle under `.quorfee/`, as the bundle contract's **Install** says;
2. writes `suite.md` ([suite contract](../suite/README.md)) at version `0.1.0`;
3. makes the suite's folders that aren't there yet: `rules`, `roles`, `responsibilities`, `skills`, `workflows`, `theme`, `changes`, `decisions` and `apps` ([ADR 0009](../../decisions/0009-suite-and-app-repository-layouts.md));
4. starts the profile interview. Until the interview lands (M2-01), this writes a placeholder `profile.md` that says the profile isn't set up yet, unless a `profile.md` is already there.

### `status`

Reads the repository and changes nothing. It reports the suite from `suite.md`, the installed bundle with its version and integrity hash, whether the installation is valid, whether a roll back is possible, and whether the profile is set up.

The outcome is `done` (exit 0) when there is a readable `suite.md` and a valid installation, and `problems` (exit 1) otherwise, with each problem listed.

### `upgrade`

| Flag | Meaning |
|---|---|
| `--bundle <folder>` | The newer release. Default: the `bundle` folder beside the executable, as for `init` |
| `--roll-back` | Restores the installation from before the last upgrade, instead of upgrading |
| `--reinstall` | Replaces a damaged installation with a fresh copy of the same release, instead of upgrading |

`--roll-back` and `--reinstall` can't be given together, and `--roll-back` takes no `--bundle`. Each step has the results the bundle contract's **Install, upgrade and roll back** section gives: the same release again is `unchanged`; an earlier version, another bundle, or a damaged installation is refused; a step that fails part-way leaves the installation as it was.

An upgrade is meant to go through the suite's gate as a Change ([SUITE_REPOSITORY.md](../../SUITE_REPOSITORY.md)). Until the workflow and gate engine lands (M3-03), `upgrade` applies the release directly and says so in its notices.

### `chat`

Not available in this version. It says so, and that it comes with the tool server (M1-04). Exit 4.

## Output

- **Text, by default**, for people: what happened, then each problem and notice, in plain words. Its wording may change in any version; scripts use `--json`.
- **With `--json`**, exactly one JSON object on standard output, ending with a line break, as [`cli.schema.json`](cli.schema.json) describes. A field this version doesn't know may appear in a later minor version, and a reader ignores it.
- **Help and version** are always text.
- **Nothing in the output names the language the tool is written in.** No stack trace, no runtime's terms. An unexpected failure is reported in Quorfee's terms, with the detail in a log file whose path the output gives.

## Exit codes

| Code | Outcome | Meaning |
|---|---|---|
| 0 | `done`, `unchanged` | The command did what was asked, or there was nothing to change |
| 1 | `refused`, `problems` | Refused before anything was written, or `status` found problems. Nothing was changed |
| 2 | `usage` | The command line isn't usable: an unknown command or flag, a missing value, flags that can't go together. Nothing was changed |
| 3 | `failed` | The command failed part-way and put things back as they were |
| 4 | `not-available` | The command or flag isn't available in this version |
| 5 | `error` | An unexpected failure. The output says where the log is |

## Decisions made beyond the requirements

Recorded so the next change reads them rather than re-deciding them ([CONSISTENCY.md](../../CONSISTENCY.md)):

1. **The bundle comes from beside the executable, unless `--bundle` names one** (the owner's choice, 15 December 2026). The core can't build a bundle: building reads Quorfee's roles, skills and workflows areas, which it must never depend on ([ADR 0008](../../decisions/0008-quorfee-repository-layout.md)). Quorfee's packages (M1-02.T2) ship a release in a `bundle` folder beside the binary, so `quorfee init` needs no flags.
2. **`init --app` and the upgrade gate are named now and deferred** (the owner's choice, 15 December 2026), so the parts of M1-02.R1 that wait on M2-07 and M3-03 stay visible.
3. **`upgrade` also rolls back and repairs.** The bundle contract defines all three steps, and `status` tells the owner to reinstall a damaged installation, so the tool offers a way to do it.
4. **`--non-interactive` is taken by every command**, so a script can always pass it, even to a command that asks nothing today.
5. **Exit code 4 for what this version doesn't have yet**, so a script can tell "not yet" from "refused".
6. **Field names in the JSON are camel case** (`canRollBack`), where a name needs more than one word.
