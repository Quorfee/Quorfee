# The command line contract (`cli/1`)

- **Status:** Proposed, with the pull request that adds it. Changed only through a Change, like every contract.
- **Feature / Task:** M1-02 / M1-02.T1 (Quorfee/Quorfee#98); `serve` and `token` added by M1-04 / M1-04.T1 (Quorfee/Quorfee#101); `change` and `log` added by M2-06 / M2-06.T2 (Quorfee/Quorfee#106), through [Change 0015](../../changes/0015-change-and-log-commands-in-the-cli-and-tool-server-contracts.md); `decision` added by M2-06.T3 (Quorfee/Quorfee#269), through [Change 0016](../../changes/0016-decision-command-in-the-cli-contract.md); the setup interview in `init`, and `interview`, added by M2-01 / M2-01.T2 (Quorfee/Quorfee#104), through [Change 0017](../../changes/0017-setup-interview-profile-and-interview-command.md); `check` added by M2-07.T2 through [Change 0021](../../changes/0021-check-command-and-apps-in-status.md); provisioning, `export`, `init --app` and `move-app` added by M2-07.T4 (Quorfee/Quorfee#289), through [Change 0022](../../changes/0022-repository-adapters-beside-quorfee.md) and [Change 0023](../../changes/0023-apps-through-the-repository-adapter.md); `update` and what an update changes in `status` added by M2-07.T4, through [Change 0024](../../changes/0024-suite-updates-offered-to-apps.md); `change` and `decision` steps recorded through the repository adapter by M2-07.T5 (Quorfee/Quorfee#299), through [Change 0025](../../changes/0025-change-and-decision-steps-recorded-through-the-adapter.md); `move-suite`, informers from `check` and records about people found as live data added by M2-07.T6 (Quorfee/Quorfee#302), through [Change 0026](../../changes/0026-move-suite-and-informers-from-check.md); `interview` recording the profile through the repository adapter, with `--adapters` and `--by`, added by M2-01.T4 (Quorfee/Quorfee#305), through [Change 0029](../../changes/0029-interview-recorded-through-the-repository-adapter.md); `purge`, and `purged` steps in `log`, added by M2-09.T2 (Quorfee/Quorfee#284), through [Change 0028](../../changes/0028-purge-command-in-the-cli.md); the interview writing `profile/2`, `check` checking the profile, and `change` and `decision` checking who holds the gate, by M2-02.T2 (Quorfee/Quorfee#111), through [Change 0031](../../changes/0031-profile-2-in-the-core-and-gate-holders-checked.md); `profile`, and apps marked for regeneration by `update`, by M2-02.T2, through [Change 0032](../../changes/0032-profile-changes-through-a-change.md)
- **Implements:** [M2-06.R1](../../backlog/features/M2-06.md#m2-06r1-every-change-to-a-profile-or-rule-is-recorded) and [M2-06.R2](../../backlog/features/M2-06.md#m2-06r2-the-decision-log-is-tamper-evident) (`change`, `log`), [M2-06.R4](../../backlog/features/M2-06.md#m2-06r4-every-governance-decision-is-recorded-in-the-decision-log) (`decision`), [M1-02.R1](../../backlog/features/M1-02.md#m1-02r1-a-project-can-be-initialised-inspected-and-upgraded-from-the-command-line-on-every-major-desktop-os), [M1-02.R2](../../backlog/features/M1-02.md#m1-02r2-every-command-can-be-automated)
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
| `init` | Makes a folder a suite repository: installs the bundle under `.quorfee/`, writes `suite.md`, makes the suite's empty folders, starts the profile interview, and records it all through the suite's repository adapter. With `--app`, makes an app instead: inside the suite, or a standalone app repository |
| `interview` | Runs the setup interview in a suite repository whose profile isn't set up yet, writes `profile.md` from the answers, and records it through the suite's repository adapter. Needs a terminal |
| `status` | Says what is in a suite repository: the suite, the installed bundle and whether it is valid, whether a roll back is possible, whether the profile is set up, and the suite version each of its apps is on |
| `export` | Exports the whole suite or app repository, history included, through its repository adapter, in the neutral history format |
| `check` | Checks a suite or app repository: every app against what it inherits, and no secret or live data in it. Changes nothing |
| `move-app` | Moves an app out of the suite into a repository of its own, with its history, through the suite's repository adapter |
| `move-suite` | Moves the suite's whole history to another repository adapter, as a suite-level Change: proposes it, then applies it once approved |
| `purge` | Purges information revealed by accident from the suite, its apps and their history, as a suite-level Change: proposes it, then applies it once approved, and reports every copy it couldn't reach |
| `profile` | Changes the suite's profile, once it is set up, as a Change through the gate the profile names: proposes a new profile, or the profile moved to the latest version, then applies it once approved, marking the apps for regeneration when the adapters change |
| `update` | Offers the suite's version to each app on an earlier one, as a Change through the app's own gate, or, in an app, takes the version a Change it approved offers |
| `upgrade` | Moves the installed bundle to a newer release, or rolls back the last upgrade, or repairs a damaged installation |
| `change` | Proposes a Change to the repository's governed files, or approves, rejects or withdraws one. Each step writes the Change record and adds its entry to the decision log ([change contract](../change/README.md), [decision contract](../decision/README.md)) |
| `decision` | Proposes a governance or architecture decision, or accepts or rejects one. Accepting one that supersedes others makes them `superseded` in the same step. Each step writes the decision records and adds their entries to the decision log ([decision contract](../decision/README.md)) |
| `log` | Lists the decision log's entries, and verifies that the log and its records haven't been tampered with. Changes nothing |
| `serve` | Runs the tool server for chat clients, bots and scripts ([tool server contract](../tool-server/README.md)) |
| `token` | Makes, lists and withdraws the caller tokens the tool server checks |
| `chat` | A chat in the terminal. Not available in this version: chat clients reach Quorfee through `serve` |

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
| `--repository-adapter <id>` | The repository adapter to provision the suite repository with, by its id, such as `quorfee/git`: the owner's stated preference. Default: the one installed adapter that is free and runs on the owner's own machine |
| `--adapters <folder>` | Where the installed adapters are. Default: the `adapters` folder beside the executable, where Quorfee's packages put the adapters they ship |
| `--by <text>` | Who makes the suite, as the profile will name them, recorded as the first change's author. Default: the name of the account running quorfee |
| `--app` | Makes an app instead of a suite (below). `--name`, `--id` and `--by` are then the app's, and `--name` is needed |
| `--suite <folder>` | With `--app` only: the suite a standalone app repository, made at `--repository`, inherits from |

`init` works in the folder it is given, which may be empty, may not exist yet, or may already hold the owner's files. It never overwrites a file that is already there.

It refuses, writing nothing, when the folder already has a bundle installed or a `suite.md`, when the repository adapter asked for isn't installed or can't be used, when more than one installed adapter is free and runs locally and none is named, when the bundle release is invalid ([bundle contract](../bundle/README.md)), or when the name or id isn't allowed ([suite contract](../suite/README.md)).

Otherwise it:

1. installs the bundle under `.quorfee/`, as the bundle contract's **Install** says;
2. writes `suite.md` ([suite contract](../suite/README.md)) at version `0.1.0`;
3. makes the suite's folders that aren't there yet: `rules`, `roles`, `responsibilities`, `skills`, `workflows`, `theme`, `changes`, `decisions` and `apps` ([ADR 0009](../../decisions/0009-suite-and-app-repository-layouts.md));
4. records the repository adapter it provisions with in `profile.md`, as the profile's binding for the `repository` capability ([profile contract](../profile/README.md), rule 5);
5. starts the profile interview. When the command may ask, it runs the setup interview, as `interview` does. Otherwise, with `--non-interactive` or when standard input isn't a terminal, it writes a placeholder `profile.md` that says the profile isn't set up yet, unless a `profile.md` is already there, and `interview` runs the interview later;
6. records every file in the folder, except the adapter's own folders, as the repository's first change, through the adapter's `record` ([repository capability](../capabilities/repository/README.md)).

#### `init --app`

Makes an app ([app contract](../app/README.md)), on the suite's current version, owned by `--by` (M2-07.R3):

- **Inside the suite**, without `--suite`: `--repository` is the suite. It writes `apps/<id>/app.md` and makes the app's folders ([ADR 0009](../../decisions/0009-suite-and-app-repository-layouts.md), the app layout), and records the app through the suite's repository adapter. With no adapter, the app is made and a notice says its history isn't kept.
- **Standalone**, with `--suite <folder>`: `--repository` is the new app repository, a new or empty folder outside the suite's. It needs the suite's repository adapter installed. It writes `app.md`, the app's folders and the inherited copy, `.quorfee/inherited/`, read from the suite's history at the suite's version, with its stamp, whose `source` is the suite's folder from the app's; records them all as the app repository's first change, through the same adapter; then lists the app in the suite's `suite.md`, with its folder from the suite's as its `location`, and records that in the suite.

It refuses, writing nothing, when there is no suite, when the app's id is already one of the suite's apps, when the name or id isn't allowed, when the profile binds a repository adapter that isn't installed, and, for a standalone app, when the suite binds none, when its version isn't in its recorded history yet, or when the folder isn't new or empty or is inside the suite's. If a record fails, what was made is removed again and `suite.md` put back.

The repository adapter is the one `--repository-adapter` names or, with none, the one installed adapter that is free and runs on the owner's own machine (M2-07.R2). The others installed are listed in a notice, as informed choices. If no adapter is installed, the folder is made a suite repository with no adapter, as before, and a notice says its history isn't kept until one is. If a step fails part-way, everything this command made is removed again.

### `interview`

| Flag | Meaning |
|---|---|
| `--adapters <folder>` | Where the installed adapters are, as for `init` |
| `--by <text>` | Who answers: the profile's `owner`, and the change's author. Default: the name of the account running quorfee |

It runs the setup interview ([interview contract](../interview/README.md)) from the installed bundle's flow, `.quorfee/contracts/interview/setup.json`, putting each question on standard error and reading the answers from standard input. A choice is answered by its number, or several numbers separated by commas; an empty line skips a question that can be skipped, and says beforehand what skipping does. Then it writes `profile.md` ([profile contract](../profile/README.md)) from the answers, as `profile/2`, with whoever answers (`--by`) as its `owner`, replacing only the placeholder (decision 35).

It refuses, writing nothing, when the folder isn't a valid suite repository, when the profile is already set up (changing it is a Change), when there is a `profile.md` that isn't the placeholder, and when it may not ask: with `--non-interactive`, or when standard input isn't a terminal. If the input ends before the last question, it saves nothing, and the outcome is `unchanged`.

When the profile binds a repository adapter, as it does once `init` has provisioned the suite through one, the interview doesn't ask where the apps are kept: the binding stands, and a notice says so, and that choosing another adapter is a Change that moves the whole history (`move-suite`). Once `profile.md` is written, it is recorded through that adapter as one change by `--by`, as `init` records the suite. It refuses, asking nothing, when the bound adapter isn't installed here, since the profile's history couldn't be kept (decision 26). If the adapter can't record the profile, `profile.md` is put back as it was, and the outcome is `failed` (exit 3).

The repository adapters installed (decision 16) are what the interview offers for where the apps are kept, which matters only in a suite made as a plain folder. Choosing one there provisions the suite repository through it, as `init` would have: its binding goes in the profile, and every file but the adapter's own is recorded as the first change. Until the adapter manifest's capability resolution (M4-03.T2) and the workflow patterns (M3-03.T2) land, nothing else can be installed to choose from, so the interview leaves those questions to ask later and says so in its notices ([interview contract](../interview/README.md), decision 11). A notice says that none is installed, or, when some are installed but none works with an earlier answer, that none works with the earlier answers.

### `status`

Reads the repository and changes nothing. It reports the suite from `suite.md`, the installed bundle with its version and integrity hash, whether the installation is valid, whether a roll back is possible, whether the profile is set up, and the repository adapter the profile binds, with whether it is installed here.

It also lists the suite's apps (M2-07.R4): each app inside the suite, under `apps/`, with the suite version its `app.md` says it is on, and each standalone app repository `suite.md` lists under `apps`. A standalone app's suite version is read from its `app.md` as recorded in its own repository, through the suite's repository adapter, at its `location`. When no adapter is installed, or the app can't be read there, it is shown as not known here (`null`), with a notice saying why. An `app.md` that can't be read is a problem.

For each app on an earlier suite version, it also says, in plain words, what taking the suite's version would change (`update`): which rules, roles, responsibilities, skills, workflows and theme files it would add, change or remove, and whether the profile, the pins or the installed bundle would change. It is read from the suite's recorded history through the suite's repository adapter, and left out when that can't be read here.

The outcome is `done` (exit 0) when there is a readable `suite.md` and a valid installation, and `problems` (exit 1) otherwise, with each problem listed.

### `export`

| Flag | Meaning |
|---|---|
| `--to <folder>` | The folder to export into: empty, or not there yet. Needed |
| `--adapters <folder>` | Where the installed adapters are, as for `init` |

Exports the whole suite repository, history included, through the repository adapter its profile binds, or the whole app repository, through the adapter the app binds, which is the suite's, from its inherited copy, in the neutral history format, `repository-history/1` ([repository capability](../capabilities/repository/README.md)) (M2-07.R2). Changes nothing in the repository. The outcome is `done` (exit 0), with a notice of how many changes and proposals were exported; `refused` (exit 1) when the profile binds no repository adapter, the adapter isn't installed, or the adapter refuses, as it does when the folder isn't empty; and `failed` (exit 3) when the adapter fails part-way.

### `check`

Reads the repository and changes nothing (M2-07.R3, M2-07.R5). In a suite repository, it checks `suite.md` and every app under `apps/` against the suite's files; in a standalone app repository (an `app.md` and no `suite.md`), the app against its inherited copy, with nothing needing the suite to be reachable ([app contract](../app/README.md)). An app inside the suite on an earlier suite version is checked against the suite's files as they were at that version, read from the repository's history through the suite's repository adapter; a version the suite never had is a problem. In both, it looks for secrets and the owner's live data in every file but those in the repository adapter's own folders, which the adapter names. With no adapter installed to ask, folders whose names start with a dot, other than `.quorfee`, aren't scanned, and a notice lists them. Each problem names the file; a secret's is never repeated. Live data is a file of a kind that holds data exported from a store, such as a table, spreadsheet, database file or backup, or a JSON or JSON Lines file holding five or more records about people: objects with a field such as an email address, phone number or date of birth. Inside a `tests` folder, either is allowed.

In a suite repository, it also checks `profile.md` against the [profile contract](../profile/README.md) (M2-02.R1): its front matter against the schema of its `format`, its `owner-type` against the installed owner-type catalogue, and each gate and AI role it names against the suite's responsibility and role catalogues, with rules 1, 2, 5 and 8. Each finding is a `profile-not-valid` problem, in plain words. The placeholder `init` writes isn't checked. A profile that is set up but still `profile/1` passes, with a notice that moving it to `profile/2` records who owns the suite, which every gate needs.

Where an app contradicts what it inherits (an app file with an inherited id, a binding the app inherits changed in the app, or an inherited copy that doesn't match its stamp), `check` also raises an informer ([INFORMERS.md](../../INFORMERS.md)), as well as the problem that fails the check: what limit was hit, the options with the consequences of each, and the one recommended (`informers` in `--json`; in text, after the problems).

| Flag | Meaning |
|---|---|
| `--adapters <folder>` | Where the installed adapters are, as for `init`. `status` takes it too |

It also reports each purge whose Change is approved but not yet applied (`purge-not-applied`), since what it purges is still there to read until `purge --apply` runs.

The outcome is `done` (exit 0) when it finds nothing, and `problems` (exit 1) otherwise. The checks a suite's own rules ask for are added by M2-04.

### `move-app`

| Flag | Meaning |
|---|---|
| `--id <id>` | The app inside the suite to move out. Needed |
| `--to <folder>` | The new or empty folder for the app's own repository, outside the suite's. Needed |
| `--adapters <folder>` | Where the installed adapters are, as for `init` |
| `--by <text>` | Who moves it. Default: the name of the account running quorfee |

Moves an app out of the suite into a standalone app repository, with its history (M2-07.R3), through the suite's repository adapter:

1. exports the suite's history, and builds the app's repository at `--to` from the changes that touched `apps/<id>/`, with the app's folder as its root, through the adapter's `import`: who made each change, when and why are kept;
2. writes the inherited copy, at the app's suite version, with its stamp, and records it there;
3. removes `apps/<id>/` from the suite and lists the app in `suite.md`, recording both in one change.

The app's recorded history stays in the suite's history too: nothing recorded is rewritten. It refuses, changing nothing, when there is no such app, when its files aren't as last recorded, when the suite binds no repository adapter or it isn't installed, or when `--to` isn't new or empty or is inside the suite's folder. If a step fails, the new repository is removed and the suite put back as it was (exit 3).

### `move-suite`

Exactly one of:

| Flag | Meaning |
|---|---|
| `--propose` | Proposes moving the suite to another repository adapter. Needs `--repository-adapter` |
| `--apply <id>` | Moves the suite as the approved Change `<id>` says. Needs `--to` |

With them:

| Flag | Meaning |
|---|---|
| `--repository-adapter <id>` | With `--propose`: the installed repository adapter to move to |
| `--to <folder>` | With `--apply`: the new or empty folder, outside the suite's, for the moved repository |
| `--adapters <folder>` | Where the installed adapters are, as for `init` |
| `--by <text>` | Who takes the step. Default: the name of the account running quorfee |

Choosing another repository adapter later is a suite-level Change that moves the whole history (M2-07.R2). `--propose` proposes, in the suite, a Change titled `Move the suite to the repository adapter <id>`, through the gate `approve-suite-change`, affecting `profile.md`, and records it through the bound adapter. It refuses when the suite binds no adapter or it isn't installed, when the chosen one isn't installed, or when it is the one bound already. Whoever holds `approve-suite-change` decides it with `quorfee change`. `--apply` then exports the whole history through the bound adapter, imports it with the chosen one at `--to`, and records the profile's `repository` binding changed to it there, which is the only file that differs. The repository it leaves is kept as it was, still kept through the old adapter: nothing recorded is rewritten, and the owner removes it once they no longer need it. A notice names each standalone app that still finds the suite at the old folder. `--apply` refuses, changing nothing, when the Change isn't such a move (`not-a-move`), isn't approved (`not-approved`), when the suite's files aren't as last recorded (`suite-not-recorded`), and when `--to` isn't new or empty or is inside the suite's folder. If a step fails, the new folder is removed again (exit 3). With `--json`, `--apply` writes the new folder as `location`.

### `purge`

Exactly one of:

| Flag | Meaning |
|---|---|
| `--propose` | Proposes purging the text given on standard input. Needs `--kind` and `--described` |
| `--apply <id>` | Applies the purge the approved Change `<id>` says, to the text given on standard input again |

With them:

| Flag | Meaning |
|---|---|
| `--kind <kind>` | With `--propose`: `credential`, `personal`, `confidential` or `other` |
| `--described "<words>"` | With `--propose`: what it is, in a few plain words of the requester's own, never the text |
| `--why "<text>"` | With `--propose`: why it must go. Default: a fixed sentence that names nothing |
| `--adapters <folder>` | Where the installed adapters are, as for `init` |
| `--by <text>` | Who takes the step. Default: the name of the account running quorfee |

The text to purge is read from standard input, never from a flag, so it stays out of the shell's history and the machine's list of processes, and quorfee never writes it anywhere, keeps it, or repeats it in its output (M2-09.R1, M2-09.R2, [ADR 0013](../../decisions/0013-purging-recorded-history.md)). Its words are matched in order with any run of white space between them, so a sentence wrapped across lines is found, and each form it was written in is purged.

`--propose` is taken in the suite repository. It looks for the text in every file of the suite, the apps inside it and each standalone app `suite.md` lists, now and, through each repository adapter, at every earlier point. It then proposes a Change titled `Purge information revealed by accident`, through the gate `approve-suite-change`, with the [change contract](../change/README.md)'s `purge` and `purge-described`, affecting each place it found the text, named as it will be after the purge, and records it through the bound adapter. With `--json`, the places are `places`, a standalone app named by its folder. It refuses, writing nothing, when nothing is given (`purge-not-valid`), when the kind isn't one of the four (`purge-not-valid`), when `--described`, `--why` or a place would hold the text or any run of three of its words (`purge-record-holds-it`), when the text is nowhere (`purge-not-found`), when it is in a decision log, which is never rewritten (`purge-in-log`), and for the reasons `change --propose` refuses.

Whoever holds `approve-suite-change` decides it with `quorfee change`, which never writes a purge's places as they are: approving a purge records nothing but its record and the log. `--apply` then, given the text again:

1. replaces it with `[purged]` in every file that holds it, and `purged` in a path, in the suite and the apps inside it;
2. adds a `purged` step to the decision log for every Change or decision record that held it, now or in an earlier version, and one for the purge's own Change, which marks it applied, all at the same time ([decision contract](../decision/README.md), rule 10), and records the files, the records and the log as one change through the adapter;
3. asks the adapter to purge its history, if it offers `purge` ([repository capability](../capabilities/repository/README.md)), passing each form the text was found in and what quorfee derived from the versions that held it, such as their salts;
4. purges each standalone app the same way in its own repository, as a Change approved there under `approve-app-change`, which names the suite's purge. That approval is the suite's gate holder's, so whether they also hold `approve-app-change` isn't checked (decision 34).

It refuses, changing nothing, when the Change isn't a purge (`not-a-purge`), isn't approved (`not-approved`), or was applied already (`already-applied`), when the text is in a decision log (`purge-in-log`), and for the reasons `change --approve` refuses. If the suite's step can't be recorded, its files are put back (exit 3).

A purge always leaves something out of reach, so `--apply` is never reported as a plain success: its outcome is `done` with an informer for each place left (`informers`), with the options for each. They name the history, when an adapter doesn't offer `purge`; what the adapter says it couldn't reach; a standalone app that couldn't be purged; copies already taken, such as clones, forks, downloads and exports; an AI provider's conversation history; the people who have read it; and, for a `credential`, that it must be replaced, since purging it doesn't make it safe again (M2-09.R3).

### `profile`

Exactly one of:

| Flag | Meaning |
|---|---|
| `--propose` | Proposes changing the profile, as a Change. Needs exactly one of `--file` and `--migrate` |
| `--apply <id>` | Writes the profile the approved Change `<id>` proposes |

With `--propose` only:

| Flag | Meaning |
|---|---|
| `--file <profile.md>` | The whole new profile, front matter and body, in the latest version (`profile/2`) |
| `--migrate` | Moves the profile to the latest version, by the installed migrations ([profile contract](../profile/README.md), rule 10) |
| `--owner <name>` | With `--migrate`: who owns the suite, when the migration asks for it, as moving `profile/1` to `profile/2` does |
| `--why <text>` | Why the profile changes, in one line. Default: that the owner chose to change it |

With either: `--adapters` and `--by`, as for `init`.

Once the profile is set up, it changes only through a Change ([profile contract](../profile/README.md), rules 3 and 9; M2-02.R2). `--propose` checks the new profile against the profile contract, as `check` does, and proposes a Change titled `Change the suite's profile`, through the gate the current profile's `profile-changes` names (by default `approve-suite-change`), affecting `profile.md` and, when the adapters change, the `app.md` of every app inside the suite. Its body says in plain English what the change does, as `profileChanges` does in `--json`, which apps it marks for regeneration, the current profile's SHA-256 it was proposed against, and the whole new profile, which the core writes in its canonical form, keeping the body given or, with `--migrate`, the current one. The Change is recorded through the repository adapter as `change --propose` is.

When the current profile's `profile-changes` says `needs-approval: false`, and whoever proposes it (`--by`) holds the gate, the Change is approved as it is proposed, by them, and applied at once: still a Change, in the log. Otherwise whoever holds the gate decides it with `change --approve` or `--reject`, and `--apply <id>` then writes it. `applied` in `--json` says whether the profile was written.

`--apply` writes the new profile and, when the adapters it binds change, adds `regenerate: "<id>"` to the `app.md` of every app inside the suite ([app contract](../app/README.md), rule 6), and records them as one change through the repository adapter by `--by`. No app's requirements, nor any other file, are changed. A standalone app is marked when it takes a suite version whose profile binds other adapters (`update --apply`), and a notice names them. If the adapter can't record it, every file is put back (exit 3).

`--propose` is refused, writing nothing, when there is no suite, when the profile isn't set up (`profile-not-set-up`: the setup interview sets it up), when the new profile can't be read or doesn't meet its contract (`profile-not-valid`), when it isn't the latest version (`profile-not-latest`: move it first with `--migrate`), when it binds another repository adapter (`repository-is-a-move`: that is `move-suite`), when the migration needs what isn't given (`supply-needed`, naming the flag), when another Change to the profile is still proposed, or approved and not yet applied (`profile-change-open`), and for the reasons `change --propose` is. When the new profile is the same as the current one, the outcome is `unchanged`, and nothing is proposed. `--apply` is refused, changing nothing, when the Change isn't a change to the profile (`not-a-profile-change`), isn't approved (`not-approved`), was applied already (`already-applied`), or was proposed against a profile that has changed since (`profile-changed-since`: propose it again), and when the profile it proposes no longer meets its contract here.

### `update`

Exactly one of:

| Flag | Meaning |
|---|---|
| `--offer` | In a suite repository: offers the suite's version to every app on an earlier one |
| `--apply <id>` | In an app: takes the suite version that Change `<id>`, approved, offers |
| `--adapters <folder>` | Where the installed adapters are, as for `init` |
| `--by <text>` | Who takes the step. Default: the name of the account running quorfee |

A new suite version never changes an app on its own (M2-07.R4). `--offer` proposes, in each app on an earlier suite version, a Change titled `Take suite version <version> of <suite id>`, through the app's gate, the responsibility `approve-app-change`, affecting `app.md` (and, in a standalone app, the inherited copy's stamp). Its body says in plain words what taking the version would change, as `status` does. Each Change is recorded through the suite's repository adapter: in the suite repository for an app inside it, in the app's own repository for a standalone one. An app with an offer still open (proposed or approved) isn't offered again. It refuses, writing nothing, when there is no readable `suite.md`, when the suite binds no repository adapter or it isn't installed, and when the suite's version isn't recorded yet. The outcome is `done` (exit 0), listing each offer (`offers`); `unchanged` (exit 0) when every app is on the suite's version or already has an offer; and `problems` (exit 1) when an offer couldn't be made, with the others still made.

Whoever holds `approve-app-change` decides each offer with `quorfee change --approve <id>` or `--reject <id>` in the app. `--apply <id>` then takes the version: it moves `app.md` to it and, in a standalone app, replaces the inherited copy with the suite's files at that version, read through the suite's repository adapter, and its stamp. When the version's profile binds other adapters than the app's inherited copy does, a standalone app's `app.md` also gets `regenerate` with the Change's id ([app contract](../app/README.md), rule 6). It records the files, the Change record and the decision log in one change. It refuses, changing nothing, when the Change isn't such an offer from the app's suite (`not-an-offer`), isn't approved (`not-approved`), or the app is on that version already (`already-on-it`); when the suite can't be reached; when the suite binds no repository adapter or it isn't installed; and when the version brings a file the app has its own of (`overrides-inherited`). If the adapter can't record it, the app is put back as it was (exit 3).

### `upgrade`

| Flag | Meaning |
|---|---|
| `--bundle <folder>` | The newer release. Default: the `bundle` folder beside the executable, as for `init` |
| `--roll-back` | Restores the installation from before the last upgrade, instead of upgrading |
| `--reinstall` | Replaces a damaged installation with a fresh copy of the same release, instead of upgrading |

`--roll-back` and `--reinstall` can't be given together, and `--roll-back` takes no `--bundle`. Each step has the results the bundle contract's **Install, upgrade and roll back** section gives: the same release again is `unchanged`; an earlier version, another bundle, or a damaged installation is refused; a step that fails part-way leaves the installation as it was.

An upgrade is meant to go through the suite's gate as a Change ([SUITE_REPOSITORY.md](../../SUITE_REPOSITORY.md)). Until the workflow and gate engine lands (M3-03), `upgrade` applies the release directly and says so in its notices.

### `change`

Exactly one of:

| Flag | Meaning |
|---|---|
| `--propose` | Proposes a Change. Needs `--title`, `--why`, at least one `--affects`, `--gate` and `--by` |
| `--approve <id>` | Approves the proposed Change with that id, which applies it |
| `--reject <id>` | Rejects the proposed Change with that id |
| `--withdraw <id>` | Withdraws the proposed Change with that id. Only whoever asked for it, or drafted it, may |

With any of them:

| Flag | Meaning |
|---|---|
| `--by <text>` | Who takes the step, as the profile names them. With `--propose`, who asks for the Change |
| `--adapters <folder>` | Where the installed adapters are, as for `init` |

With `--propose` only:

| Flag | Meaning |
|---|---|
| `--title <text>` | What changes, in one line |
| `--why <text>` | Why, in one line |
| `--affects <path>` | A file the Change adds, alters or removes, as a path from the repository's root. Given once for each file |
| `--gate <id>` | The id of the responsibility whose holder decides the Change. It must be a responsibility in the suite's catalogue that isn't retired |
| `--drafted-by <text>` | Who wrote the record, if not whoever asks: a person, or the role an AI session acts for |
| `--builds-on <text>` | What the Change follows from. Given once for each |
| `--body <file>` | A Markdown file holding the record's body. Default: a short body made from the title, why and affects |

`--propose` writes `changes/<id>-<slug>.md`, `proposed`, with the next id after every Change in the log or in `changes/`, and the slug made from the title. `--approve` and `--reject` set the record's `status`, `decided-by` and `decided-on`; `--withdraw` sets its `status`. Each step adds one entry to `decisions/log.jsonl`, with the time the step was taken, and writes the record and the entry together: if either can't be written, both are put back (exit 3). Then the step is recorded through the repository adapter the suite binds, as one change made by whoever takes it (`--by`; with `--propose`, whoever drafted it, or else whoever asks): the record, the log, and, on `--approve`, the files the Change lists, as they are then. So the owner makes the Change's edits first, and approves it once they are ready. In an app inside the suite, the step is recorded in the suite's repository; in a standalone app, in the app's own. If the adapter can't record it, the record and the log are put back (exit 3); the owner's files are left as they are. With no repository adapter bound, the step is written as before, and a notice says its history isn't kept, so whoever takes it commits the record and the log together.

A step is refused, writing nothing, when the log doesn't verify (see `log`), when what it is given doesn't meet the change contract, when the gate isn't a responsibility in the catalogue, when the Change isn't `proposed`, when this machine's clock is behind the log's last entry, or when the suite binds a repository adapter that isn't installed here, since the step's history couldn't be kept. `--approve` and `--reject` are refused (`not-gate-holder`) when `--by` doesn't hold the gate's responsibility, as the profile says: those its `gates` lists for it, or else its `owner` ([profile contract](../profile/README.md), rule 8). When the profile isn't set up, or is `profile/1` and names no owner, the step goes ahead with a notice that who holds the gate couldn't be checked. In an app, the profile is the suite's, read where the gate's catalogue is read from.

### `decision`

Exactly one of:

| Flag | Meaning |
|---|---|
| `--propose` | Proposes a decision. Needs `--title`, `--gate` and `--by` |
| `--accept <id>` | Accepts the proposed decision with that id. Each decision it supersedes becomes `superseded`, naming it in `superseded-by`, in the same step |
| `--reject <id>` | Rejects the proposed decision with that id. Any decision it names in `supersedes` stays in force |

With any of them:

| Flag | Meaning |
|---|---|
| `--by <text>` | Who takes the step, as the profile names them. With `--propose`, who drafts the decision: it becomes the record's `drafted-by` |
| `--adapters <folder>` | Where the installed adapters are, as for `init` |

With `--propose` only:

| Flag | Meaning |
|---|---|
| `--title <text>` | What is decided, in one line |
| `--gate <id>` | The id of the responsibility whose holder decides it. It must be a responsibility in the suite's catalogue that isn't retired |
| `--change <id>` | The Change it comes through, which must be in the log |
| `--supersedes <id>` | An accepted decision it replaces once it is accepted itself. Given once for each |
| `--body <file>` | A Markdown file holding the record's body. Default: a short body made from the title |

`--propose` writes `decisions/<id>-<slug>.md`, `proposed`, with the next decision id. `--accept` and `--reject` set its `status`, `decided-by` and `decided-on`. Each record a step writes gets its own entry in `decisions/log.jsonl`, all at the same time, and every record and entry is written together or none is (exit 3). Every record and the log are then recorded as one change through the repository adapter, as for `change`, and put back if it can't. A step is refused, writing nothing, when the log doesn't verify, when what it is given doesn't meet the decision contract, when the gate isn't in the catalogue, when a decision it supersedes isn't `accepted`, when the decision isn't `proposed`, when this machine's clock is behind the log's last entry, or when the bound repository adapter isn't installed here. As for `change`, `--accept` and `--reject` are refused (`not-gate-holder`) when `--by` doesn't hold the gate's responsibility, as the profile says, with a notice instead when the profile can't say.

### `log`

| Flag | Meaning |
|---|---|
| `--record <kind>` | Only entries for `change` or `decision` records |
| `--id <id>` | Only entries for the record with this number |
| `--against <file>` | An earlier copy of the log, such as the one in the repository's last release. The log must still start with it, byte for byte |

Reads `decisions/log.jsonl` and the records in `changes/` and `decisions/`, and changes nothing. It lists the entries asked for, each with its record's title where the record can be read, and verifies the whole log against its records, as the [decision contract](../decision/README.md)'s **What it shows** says: an entry edited, deleted, reordered or inserted, a line that isn't canonical, steps out of order, time going backwards, a record edited outside a Change, a record never logged, an entry whose record is gone, and, with `--against`, a log rewritten or cut short.

The outcome is `done` (exit 0) when the log verifies, and `problems` (exit 1) otherwise, with each problem naming the file and the line or entry. A log that doesn't exist yet is empty, and verifies when there are no records.

### `serve`

| Flag | Meaning |
|---|---|
| `--http` | Serve the JSON endpoint over HTTP on this machine, instead of the Model Context Protocol over standard input and output |
| `--port <number>` | With `--http`, the port to listen on, from 1024 to 65535. Default: 47100 |
| `--bundle <folder>` | The bundle release the `project.create` tool installs. Default: the `bundle` folder beside the executable, as for `init` |
| `--adapters <folder>` | Where the installed adapters are, which `project.create` provisions with, as `init` does. Default as for `init` |

Runs the tool server for the repository, as the [tool server contract](../tool-server/README.md) says, until its standard input closes (the default) or it is stopped (`--http`). Over standard input and output, the caller's token is the `QUORFEE_TOKEN` environment variable. The repository needn't be a suite yet: the `project.create` tool makes it one.

It refuses, with nothing served, when `--port` is given without `--http` or isn't a number in range, or when the port can't be listened on. Otherwise, when it stops, it exits 0. `--json` applies only to a refusal, since a running server writes its messages, not a result.

### `token`

Exactly one of:

| Flag | Meaning |
|---|---|
| `--name <text>` | Makes a token for a new caller with that name, and shows it once. A caller made when there is no owner becomes the owner: the first one, or the first after the owner's token is withdrawn. Withdrawing it never makes an existing caller the owner |
| `--list` | Lists the callers, with the owner marked. Never shows a token |
| `--revoke <text>` | Withdraws the token of the caller with that name |

A name is 1 to 100 characters, with no line breaks. `token` refuses a name another caller already has, and a `--revoke` of a name no caller has. It works in Quorfee's folder for this account, never in the repository ([tool server contract](../tool-server/README.md), **Where Quorfee keeps its files**), so it takes no `--repository`.

### `chat`

Not available in this version. It says so, and that chat clients reach Quorfee through `quorfee serve`. Exit 4.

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
7. **`chat` stays a stub; the chat way in is `serve`** (the owner's choice for M1-04, 15 December 2026). Nothing in Quorfee can understand free text yet (M3-04), so the chat endpoint takes tool calls, over HTTP, rather than being a conversation in the terminal.
8. **`token` shows a token once, in its output**, and in `--json` as `token`. It is never shown again, and only its hash is kept.
9. **`change` takes one step per run, chosen by a flag**, like `token`, since the command line reads one command and its flags, never a second word (M2-06.T2).
10. **`log` always verifies.** A list of entries that can't be trusted is worse than none, so every query of the log also checks it, and says when it doesn't verify (M2-06.T2).
11. **`--affects` and `--builds-on` are given once per item**, rather than split on commas, since a path may hold a comma (M2-06.T2).
12. **A decision supersedes others when it is accepted, not when it is proposed** (M2-06.T3). A proposed decision names what it would replace; the old ones stay in force until it is accepted, and stay in force if it is rejected. So `decision` has no separate supersede step, and the decision contract's rule 8 holds at every step.
13. **`decision --propose` takes `--by` as `drafted-by`**, since a decision record has no `requested-by`: whoever proposes it is whoever writes it (M2-06.T3).
14. **`interview` is its own command**, so a suite made with `--non-interactive`, as an AI tool makes one, can still have its interview answered later by the person, in their own terminal (M2-01.T2).
15. **The interview's questions go to standard error**, like `init`'s question for the name, so standard output holds only the result, and `--json` stays one JSON object (M2-01.T2).
16. **Repository adapters come from beside the executable, unless `--adapters` names a folder** (the owner's choice, 20 December 2026, on M2-07.T4), as the bundle does (decision 1). Until the adapter manifest (M4-03), each is found by the `package` its declaration carries ([repository capability](../capabilities/repository/README.md)). Quorfee's packages ship the reference repository adapter there.
17. **With no adapter installed, `init` still makes the suite**, and says plainly that its history isn't kept, rather than refusing: the owner can still try Quorfee out, and add an adapter later (M2-07.T4).
18. **`init --by` defaults to the account's name**, since the first change needs an author before the profile names anyone, and `init` asks nothing more than the suite's name. (M2-07.T4).
19. **`export` takes `--to`**, a folder that must be empty, so it never mixes an export into other files (M2-07.T4).
20. **Making an app is `init --app`**, as M1-02 named it (decision 2), inside the suite or, with `--suite`, standalone, since either way it makes a new app the same way (M2-07.T4).
21. **Moving an app out is its own command, `move-app`**, since it changes two repositories, and keeps the app's id, name and history rather than making anything new (M2-07.T4).
22. **An app is owned by whoever makes it, `--by`**, as the suite's first change is made by them: `app.md` needs an owner before the profile says who fills each role (M2-07.T4).
23. **Offering and taking a suite version are two flags of one command, `update`**, because between them sits the app's gate: the offer is a proposed Change, and only its approval lets `--apply` take the version (M2-07.T4).
24. **An offer is known by its title**, `Take suite version <version> of <suite id>`, so `--apply` and a later `--offer` can tell an offer from any other Change without a field the change contract doesn't have (M2-07.T4).
25. **An app's Changes are gated by the suite's catalogue**: an app inside the suite uses the suite's responsibilities, and a standalone app those in its inherited copy, so `change` and `decision` work in an app as they do in the suite (M2-07.T4).
26. **A step whose adapter isn't installed is refused, not written unrecorded** (M2-07.T5): a step written outside the history would leave the log and the history disagreeing, with no notice to whoever reads the history later. With no adapter bound at all there is no history to disagree with, so the step is written as before.
27. **Approving a Change records the files it lists as they are then** (M2-07.T5), so the Change's edits are made before it is approved, and its approval and its edits are one change in the history. A file the Change lists that isn't there is recorded as removed.
28. **Moving a suite to another adapter builds a new repository in a new folder** (M2-07.T6), rather than in the suite's own, so the old one stays whole until the owner removes it: nothing recorded is rewritten, and a move that fails part-way leaves the suite as it was. Like `update`, it is proposed and applied in two steps, with the suite's gate between them, and the move is known by its title (decision 24).
29. **`check` carries informers in its output** (M2-07.T6), with the fields an adapter's informer has (summary, options with consequences, recommended), until M3-09 writes an informer's own contract. Routing an informer to whoever the profile names comes with M3-09 too.
30. **`interview` records the profile as `init` records the suite** (M2-01.T4), through the bound repository adapter and by `--by`, so the profile is in the suite's history whether it is answered during `init` or later. It takes `--adapters` and `--by` for the same reasons `init` does (decisions 16 and 18), and, like a Change step, it is refused rather than written unrecorded when the bound adapter isn't installed (decision 26).
31. **The text to purge comes on standard input, given again to apply** (M2-09.T2). A flag would leave it in the shell's history and the list of processes, and quorfee keeping it between the two steps would be one more copy to purge. So `--apply` needs whoever has it, which a gate's holder may not: the owner or whoever reported it.
32. **A purge's places are named in its Change's `affects` as they will be after the purge**, so the record never holds a path that held the text (M2-09.T2).
33. **A purge's own Change gets a `purged` step when it is applied**, so the log shows which approved purges were applied and `--apply` can refuse a second run (M2-09.T2), and `check` can say when an approved purge waits to be applied.
34. **A standalone app is purged by a Change of its own, approved with the suite's purge**, naming it, so the app's log stays complete without a second decision by the app's gate holder (M2-09.T2): the suite's gate already decided it.
35. **The interview's `owner` is whoever answers it** (M2-02.T2). `profile/2` needs an owner once the profile is set up, so that every gate has a holder from the start ([profile contract](../profile/README.md), decision 4). Whoever runs the setup interview is setting up their own suite, so `--by`, which already names them as the change's author, names them as owner too, rather than adding a question to every flow. The owner changes it later, like any other answer, through a Change to the profile.
36. **A new profile is proposed whole, and kept in its Change's body** (M2-02.T2), so the record says exactly what approving it writes, the approver reads the same text that is applied, and nothing outside the log holds a proposal. `--apply` writes it only onto the profile it was proposed against, by its hash, so a Change approved after the profile moved on can't undo what came between. Applying is a step of its own, as `update --apply` and `move-suite --apply` are, because `change --approve` records the Change's files as they then are, and the profile isn't written until it is approved.
37. **One open change to the profile at a time** (M2-02.T2), so two proposals can't each be approved against the same profile and the second silently lost. The second is refused with the first's id.
38. **An app inside the suite is marked when the profile Change is applied; a standalone app, when it takes a suite version that binds other adapters** (M2-02.R2). An app inside the suite is recorded in the suite's repository, so the Change that changes the adapters lists its `app.md` and marks it in the same step. A standalone app's copy changes only when it takes a suite version, through its own gate (M2-07.R4), so that is when its technology changes.
