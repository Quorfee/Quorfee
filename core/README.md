# `core/`

Quorfee's engine, CLI and tool server, with their unit tests. Written in .NET ([ADR 0001](../decisions/0001-core-and-cli-language.md)), which never leaks out of this folder.

- **May depend on:** `contracts/`. Its tests may read `samples/` as test input.
- **Must never depend on:** `adapters/`, `roles/`, `skills/`, `workflows/`, `templates/`, or any adapter id or role id. It finds adapters through capability bindings and gates through responsibilities. It never ships anything from `samples/`.

The rule is [ADR 0008](../decisions/0008-quorfee-repository-layout.md)'s, and `scripts/layout/check_layout.py` checks it on every change.

## What's here

| Path | Holds |
|---|---|
| `global.json` | The pinned .NET SDK (ADR 0001), and the test platform the tests run on |
| `Directory.Build.props`, `Directory.Packages.props` | Settings every project shares, and the exact version of every package |
| `Quorfee.slnx` | The solution CI builds |
| `src/Quorfee.Core/` | The engine. So far: the bundle (M1-01), in `Bundles/`, suite repositories (M1-02), in `Suites/`, the role registry (M3-01), in `Roles/`, the tool server (M1-04), in `Tools/`, Change records and the decision log (M2-06), in `Governance/`, and the requirements reader and its checks (M4-01), in `Requirements/` |
| `src/Quorfee.Cli/` | The `quorfee` command line tool (M1-02), built as the executable `quorfee`, with `serve` and `token` (M1-04) |
| `tests/Quorfee.Core.Tests/` | The unit tests of both |

### The bundle (M1-01)

`BundleInstaller` installs, reinstalls, upgrades and rolls back the bundle under a repository's `.quorfee/`, with the results the [bundle contract](../contracts/bundle/README.md) asks for. `BundleTree` checks a release or an installation on disk, and `BundleManifest` reads and checks a manifest, with its integrity hash over canonical JSON (`CanonicalJson`). Every refusal is a `BundleProblem` with a stable code and a plain-English message, never a .NET exception (ADR 0001, rule 4).

The core installs bundles but doesn't build them: building reads `roles/`, `skills/`, `workflows/` and `templates/`, which the core must never depend on. The builder is [`scripts/bundle/`](../scripts/bundle/README.md).

### Suite repositories and the command line tool (M1-02)

`SuiteRepository` makes a folder a suite repository (`Init`) and reports on one (`Status`), as the [command line contract](../contracts/cli/README.md) says. `SuiteDescription` reads and writes `suite.md` ([suite contract](../contracts/suite/README.md)). `IProfileInterview` is the hook `init` starts the profile interview through: the setup interview when there is someone to ask, and otherwise `PlaceholderProfileInterview`, which writes a placeholder `profile.md`.

`Quorfee.Cli` reads the command line, runs `init` (with `--app`), `interview`, `status`, `check`, `export`, `move-app`, `upgrade`, `change`, `log`, `serve`, `token` and `chat`, and writes text or `--json`, with the contract's exit codes. It finds the bundle release in a `bundle` folder beside the executable, unless `--bundle` names one. The conformance tests in [`conformance/`](../conformance/README.md) drive the built tool through its contract alone.

### The setup interview (M2-01)

`InterviewFlow` reads an interview flow and checks it against the [interview contract](../contracts/interview/README.md), schema and rules alike. `InterviewEngine` runs one: it asks the questions in order through an `IInterviewAsker`, passes over those that aren't for the owner or whose condition doesn't hold, applies defaults to skipped ones, gives the advice to start with one where the flow asks for it, and offers technology only from an `IAdapterCatalogue` and workflow patterns only from an `IWorkflowCatalogue`. It holds no question and names no technology. Until the adapter manifest (M4-03) and the workflow patterns (M3-03) land, the catalogue is `NothingInstalled`, so those questions are left to ask later, and the owner is told why. `SetupInterview` reads the installed bundle's flow, runs it and writes `profile.md` with `ProfileDocument` ([profile contract](../contracts/profile/README.md), provisional). The command line's `ConsoleAsker` puts the questions at the terminal.

### The role registry (M3-01)

`RoleRegistry` reads a suite repository's role manifests and responsibilities, as the [role](../contracts/role/README.md) and [responsibility](../contracts/responsibilities/README.md) contracts say: the defaults from the installed bundle (`.quorfee/roles/`, `.quorfee/contracts/responsibilities/`), then the suite's own `roles/` and `responsibilities/`, whose files replace the defaults with the same id (ADR 0009). `Check` refuses a role that holds both responsibilities of an incompatible pair, unless the pair is recorded as an informed choice, and a responsibility no role holds. It also refuses a pair listed on one side only, a pair naming an unknown responsibility, and a role holding one, or holding a retired one. A retired role or responsibility (`retired: true`, [Change 0007](../changes/0007-retired-roles-and-responsibilities.md)) keeps its id taken and is out of use: a retired role holds nothing, and no role need hold a retired responsibility. A suite retires a default by replacing it with a retired file. Each refusal is a `SuiteProblem` with a stable code that names the file.

The registry knows roles only as data: the core names no role or responsibility. Adding, splitting, merging or renaming a role is a change to manifests alone. `quorfee check` (M2-04) will report these problems; mapping roles to the profile's actors, checks per actor and authorisation come with a later Task of M3-01.

```bash
dotnet run --project src/Quorfee.Cli -- --help
dotnet publish src/Quorfee.Cli -c Release -r linux-x64 -p:RestoreLockedMode=true   # a native binary
```

### Repository adapters (M2-07.T4)

`Repositories/` runs repository adapters as [ADR 0003](../decisions/0003-adapter-mechanism.md) decides: `ProcessAdapterProgram` starts the adapter's program once per operation, writes the request to its standard input and reads the response from its standard output, and `RepositoryAdapter` speaks the [repository capability](../contracts/capabilities/repository/README.md)'s operations through it. `InstalledAdapters` finds the adapters in the `adapters` folder beside the executable, by the interim `package` each declaration carries until the adapter manifest (M4-03), and chooses the one to provision with. `SuiteRepository.Init` provisions the suite repository through it, and `Export` exports it. `SuiteHistory` reads what an app inherits at a suite version from the suite's history, which `AppInheritance` checks an app on an earlier version against, and `AppRepositories` makes apps, inside the suite or standalone with a pinned copy, and moves an app out with its history (`HistoryFilter`). `SuiteUpdates` offers a new suite version to each app as a Change through the app's gate, describes in plain English what taking it would change, and takes it once the Change is approved.

### Change records and the decision log (M2-06)

`ChangeControl` proposes a Change and approves, rejects or withdraws it, as the [change contract](../contracts/change/README.md) says, and queries the decision log. Each step writes the record in `changes/` and appends its entry to `decisions/log.jsonl` together, putting both back if either fails, and is refused while the log doesn't verify. `DecisionLog` writes an entry as one line of canonical JSON chained to the line before, and verifies a log against its records with every rule of the [decision contract](../contracts/decision/README.md) the core can check: by line and entry, it reports an entry edited, deleted, reordered or inserted, a record edited outside a Change, a record never logged, steps out of order, and, against an earlier copy, a log rewritten. `Records` reads Change and decision records, and `GovernanceContract` reads their fixed parts from the schemas built into the core. It also proposes, accepts and rejects decision records (M2-06.T3): accepting one that supersedes others marks each of them superseded in the same step, every record and entry written together. `quorfee change`, `quorfee decision` and `quorfee log`, and the `change.request` and `log.query` tools, run on `ChangeControl`. Through an `IStepRecorder`, which `StepRecorders` makes from the suite's repository adapter, each step is also recorded as one change in the repository's history (M2-07.T5).

### Requirements (M4-01)

`RequirementsReader` reads an app's requirements documents, one or several, into the requirements model, as the [requirements language contract](../contracts/requirements/README.md) says ("Reading the Markdown"), and `RequirementsModel.ToJson` writes the model as the JSON document the contract's schema checks. `RequirementsContract` reads the format, the kinds of detail and the patterns of ids, names and statements from the schema built into the core. `RequirementsCheck` checks a model against the rules the contract says the schema can't express, and against M4-01.R3: a rule is defined once, with its detail or as a rule of its own, never on a screen or a person or repeated in another rule, and nothing says how a rule is done. `RequirementsChange` compares the models before and after a change (M4-01.R5): it finds each rule that was tightened, refuses one that doesn't say what happens to existing data it now refuses, and raises an `Informer` with the three options; it does the same for a change of a detail's kind, and for a removed choice, whose informer offers the three stages of removal and checks that they only go forward (language 1.1); it lists new and changed rules of their own, which the core can't judge, for whoever changed them to say. Every refusal is a `RequirementsProblem` with a stable code, the document and the line. Nothing calls these from the command line yet: `quorfee check` (M2-04) reports them, and M3-09 routes the informers.

### The tool server (M1-04)

`ToolServer` runs the tools the [tool server contract](../contracts/tool-server/README.md) lists, for the two ways in: `McpServer`, the Model Context Protocol as JSON-RPC lines on standard input and output, and `HttpToolServer`, a JSON endpoint on `localhost` that answers this machine's loopback address only. Both pass every request through `Admit`, which authenticates the caller's token against `CallerStore` (`callers.json`), asks the single authorisation hook, `ToolAuthorisation.Decide`, and writes the decision to `AccessLog` (`access.log`). Until roles exist only the owner is allowed; M3-01.T5 extends the hook to responsibility checks. `ToolContract` reads the tools, their input schemas and the result schema from the contract built into the core, and `InputCheck` checks a call's input against them. `status`, `project.create` and `profile.get` run on `SuiteRepository`, and `change.request` and `log.query` on `ChangeControl`; the others say they aren't available yet.

`quorfee serve` starts either way in, and `quorfee token` makes, lists and withdraws callers. The conformance tests in [`conformance/tools/`](../conformance/README.md) drive both ways in through the built program.

### Native binaries (M1-02.T2)

The tool ships as a native binary for each of six targets, which need no .NET installed (ADR 0001, decision 2): `linux-x64`, `linux-arm64`, `osx-arm64`, `osx-x64`, `win-x64` and `win-arm64`. A native build can only be made on its own OS, and is made on its own architecture too, so CI builds each on a runner of its kind ([`.github/workflows/native.yml`](../.github/workflows/README.md)). The Linux binaries need glibc 2.34 or later.

Each target has its own lock files, `packages.<target>.lock.json`, beside `packages.lock.json` in each project the tool builds from (decision 17). After a package or SDK change, make them again from `core/`:

```bash
for target in linux-x64 linux-arm64 osx-arm64 osx-x64 win-x64 win-arm64; do
  dotnet restore src/Quorfee.Cli -p:RuntimeIdentifier=$target --force-evaluate
done
```

A new target needs its lock files committed: CI fails a build that writes one.

## Build and test

```bash
dotnet build Quorfee.slnx -c Release -warnaserror
dotnet test --solution Quorfee.slnx -c Release
dotnet format Quorfee.slnx --verify-no-changes
```

Set `DOTNET_CLI_TELEMETRY_OPTOUT=1` and `TESTINGPLATFORM_TELEMETRY_OPTOUT=1` first, as CI does: otherwise the SDK and its test platform report usage to their maker.

### If the locked restore fails with NU1403

CI restores with `dotnet restore Quorfee.slnx --locked-mode`, which checks every package against the hash in the lock files. If it fails with **NU1403** for `Microsoft.NET.ILLink.Tasks`, your machine's package cache, `~/.nuget/packages`, already holds a copy that isn't byte for byte nuget.org's: Ubuntu's .NET packages bring their own (decision 10). The lock files are right; the cache is not. Either:

- delete that one package from the cache, then restore again:

  ```bash
  rm -rf ~/.nuget/packages/microsoft.net.illink.tasks
  ```

- or restore into a fresh cache of your own, by setting `NUGET_PACKAGES` to an empty folder first, for example `export NUGET_PACKAGES="$HOME/.nuget/quorfee-packages"`.

Don't regenerate the lock files to make the error go away: that would record the wrong copy's hash, and CI's locked restore would then fail.

## Decisions made beyond the requirements

Recorded so the next change reads them rather than re-deciding them ([CONSISTENCY.md](../CONSISTENCY.md)):

1. **The library uses no packages.** Everything it needs is in .NET itself. The tests use one: xUnit v3 (Apache 2.0), on Microsoft's test platform, which the .NET 10 SDK runs with `dotnet test --solution`.
2. **The manifest's patterns are read from the contract's schema**, which is built into the core, so the schema stays the source of truth (ADR 0001, rule 1). A pattern must match the whole value, so .NET's `$` can't let a trailing line break through.
3. **Roll back restores from a kept copy in `.quorfee/previous/`.** An upgrade moves the installation it replaces there, and a roll back moves it back and removes it. Only the last upgrade can be rolled back. This needs nothing outside the repository, and no repository capability, which comes in M2-07. The contract left this choice to M1-01.T2.
4. **Each step stages the release in `.quorfee/.staging/`, checks the copy, then swaps it in.** What it replaces is moved to `.quorfee/.outgoing/`, and if the swap fails part-way, it is moved back. An upgrade makes it the new `previous/` only once the swap has succeeded, renaming the earlier copy aside first and putting it back if that fails. So a failed upgrade leaves both the installation and the earlier rollback copy as they were (M1-01.T4).
5. **Only files the manifest lists are copied**, so nothing else in a release folder comes along.
6. **Links are refused anywhere in a release or an installation**, even links that point nowhere, so a bundle can never reach outside itself.
7. **The SDK's source-link step is off.** It reads the repository's version control, which ties the build to one kind of repository (ADR 0010), and it can't read this repository's SHA-256 object format.
8. **The library is marked compatible with ahead-of-time compilation** (ADR 0001, decision 2), so the build warns about anything that would stop the CLI compiling to native binaries.
9. **Tests use neutral names** (`example-role`, `example-skill`), never a real role or responsibility id, which the core must never name.
10. **Packages come from nuget.org only.** `nuget.config` names nuget.org as the only source, and `Directory.Build.props` switches off the folder of packages that some builds of the SDK add by themselves, such as Ubuntu's. Those copies are not byte for byte nuget.org's, so a lock file made from them fails CI's locked restore. Run the `dotnet` commands from `core/`, where `global.json` pins the SDK: from anywhere else, a newer SDK on the machine is used instead, and it asks for other versions of the packages it adds by itself.
11. **The format versions the core knows are the contracts built into it.** Every `contracts/<kind>/<kind>.schema.json` is embedded in the core, and each one's `$id`, `urn:quorfee:contract:<kind>/<major>`, is a format version the core reads. A bundle whose `formats` names any other is refused (the bundle contract's rule 7). The bundle builder takes a bundle's `formats` from the same schemas, so a contract added to the repository is known to both at once.
12. **The command line tool uses no packages.** Its few commands and flags are read by a small parser of its own (`CommandLine`), so nothing is added to the core's dependencies (ADR 0001, rule 6) and nothing stops it compiling ahead of time. JSON is written with .NET's own writer.
13. **Front matter is read by a small, flat reader** (`FrontMatter`): one `key: value` per field, each value plain, single- or double-quoted, with comments. Role manifests and responsibilities also need lists of strings, written in brackets (`["a", "b"]`) or as indented `- item` lines, and `true` or `false` for `retired`; a nested list or a map is refused, and a quoted `"true"` is a string. `suite.md` is still read with strings only, exactly as before. The full safe YAML subset comes with `quorfee check` (M2), which reads every kind of document.
14. **A failed `init` removes what it made**: the folder if it made it, the installation, `suite.md`, the folders it made and the placeholder profile. It never touches a file that was already there.
15. **The placeholder profile has no front matter**, so nothing reads it as a profile, and `status` reports the profile as not set up until a `profile.md` with front matter replaces it.
16. **The tests reference the command line project** and run it in-process through `CliApp.Run`, with their own input, output and bundle folder. The conformance tests run the built program instead.
17. **One lock file per target.** A native build pulls in the ahead-of-time compiler for its target, about 14 MB each. With every target in `packages.lock.json`, every restore would fetch all six, the everyday build and tests included. So `Directory.Build.props` points a restore for a target at `packages.<target>.lock.json`, and `packages.lock.json` stays as it was. Every package is still pinned and hash-checked (ADR 0001, rule 6).
18. **The registry reads every document before it checks any.** A document it can't read is reported and left out, and the rest are still read and checked, so one run reports every problem. Only the `.md` files directly in each folder are read; `README.md` describes the folder.
19. **Informed choices are passed in.** `Load` and `Check` take the pairs the owner has recorded as informed choices; reading them from the profile comes with the profile (M2-02) and the later Task of M3-01.
20. **An incompatible pair is reported once per role**, under the role's file, naming both responsibilities in id order.
21. **The roles are checked as they will be: defaults and the suite's own together.** A suite file replaces the default with the same id; `Replaced` lists those files so `quorfee upgrade` can report them (ADR 0009).
22. **A retired role is not checked further.** Its responsibilities aren't counted as held, its pairs aren't checked, and an unknown responsibility in it isn't reported: it is kept only so its id stays taken ([Change 0007](../changes/0007-retired-roles-and-responsibilities.md)). Pairs naming a retired responsibility are still checked on both sides, so retiring one doesn't loosen the others.
23. **The tool server uses no packages either.** MCP's JSON-RPC lines are read and written with .NET's own JSON reader and writer, and HTTP is served by the listener .NET itself has, so nothing stops the tool compiling ahead of time (decision 12).
24. **The tools, their input schemas and the result schema are read from the contract built into the core** (decision 11), so `tools/list` publishes exactly the contract's schemas. `InputCheck` checks only what those input schemas use: an object, its properties' types, unknown properties when the schema closes them, and string lengths in characters. A schema that uses more must extend it.
25. **A caller token is kept only as its SHA-256 hash**, and a token is checked against every caller's hash with a fixed-time comparison, so neither the file nor the time taken gives a token away. `callers.json` is written to a new file and then moved into place, so a failed write leaves it as it was, and both it and `access.log` are made readable by their owner only where the system has file permissions.
26. **The HTTP endpoint handles one request at a time.** It serves one person's bots and scripts on one machine, and a tool changes the repository, so one at a time keeps two calls from changing it at once. A failure while handling one request answers it with `500` and writes a failure log; the server carries on.
27. **The HTTP endpoint checks the request's own address as well as its `Host`.** Some systems' listeners match a request to `localhost` by its `Host` header alone, so a request from another machine could otherwise reach it.
28. **Every step verifies the whole log first**, and is refused if it doesn't verify. Reading every record on each step is quick at the sizes a suite has, and it means a step is never chained onto a log that was tampered with (M2-06.T2).
29. **A step's time comes from this machine's clock, and is refused when the clock is behind the log's last entry**, rather than quietly moved forward, which would make the entry untrue (the decision contract's rule 7).
30. **Approving or rejecting edits the record's front matter in place**: `status` is replaced, and `decided-by` and `decided-on` go before `gate`. Every other line, the body and the line endings are kept, so a record checked out with CRLF line endings keeps them.
31. **A gate is checked against the catalogue the role registry reads**, the bundle's defaults and the suite's own `responsibilities/`, and a retired responsibility is refused. Who holds it is not checked yet: that needs the profile (M2-02).
32. **Only the person who asked for a Change, or who drafted it, may withdraw it**, matching the names as written, since the change contract says it is withdrawn "by whoever asked".
33. **The log's last line is protected only by an earlier copy.** No later line holds its hash, so a change to it shows only as a record that no longer matches it, or against `--against` (the decision contract's rule 1). The core reads no version control (ADR 0010), so the earlier copy is passed in.
34. **The tool server's input checks gained lists, `required`, `enum` and `pattern`**, which the `change.request` and `log.query` inputs use (decision 24).
35. **A step that writes more than one record writes them all, and their entries, together**: accepting a decision that supersedes others writes every record, then appends every entry in one write, and puts every record and the log back if anything fails (M2-06.T3).
36. **Decisions and Changes share `ChangeControl`**, so both use one verification, one clock check and one writer, and their ids are numbered separately, each after the highest of its own kind.
37. **A requirements folder is read like the role registry's folders** (decision 18): every `.md` file directly in it, in name order, except `README.md`. Each document's first `#` heading is an app heading, so the app's heading in a second document is refused rather than taken as a title: split documents use `##` and lower headings.
38. **The reader refuses what looks like a construct but can't be read as one**, rather than leaving it to people: a heading starting `THING-`, `PERSON-`, `SCREEN-`, `RULE-` or `NEED-` that isn't `### <ID>: <Name>`, a `RULE-` or `NEED-` bullet that isn't written as the contract says, and `Can be` or `Change history` outside a thing. Lines inside fenced code blocks are skipped, so an example in a description is never read as requirements. A bullet may start with `-`, `*` or `+`.
39. **"Defined once" (M4-01.R3) is checked on the language's own rule sentences.** A screen's or a person's statement that says `at most N characters`, `between A and B`, `up to N decimal places`, `no two … the same`, `starts as`, or names a detail and says it `is required`, defines a rule there and is refused. A rule of its own is refused only when it names a detail and says what one of that detail's rules already says, with the same values, since a rule of its own may use the same words about something else.
40. **"Says how" is checked against a short list of words for where or by what a rule is done**: enforced, validated or implemented by or in something, client or server side, on the server, in the database or the browser, (a)synchronously, in threads, queues or background jobs, from a cache, stored procedures, foreign keys, unique indexes or constraints, database triggers and regular expressions. It covers statements and descriptions. Technology terms in general are `quorfee check`'s (M2-04), with the owner's list.
41. **The tightenings the core finds are the contract's list, plus a new required detail of a thing the app already keeps**, since every one already kept has no value for it. A new thing has no data, so nothing in it is a tightening, and loosening a rule never is. A tightened rule's clause is accepted whatever it says, including one carried over from an earlier tightening.
42. **A change to a detail's kind needs the clause that opens its Rules cell** (language 1.1, Change 0019): any change of kind, a change of what a link links to, and a link to many becoming a link to one. A whole number becoming a number refuses nothing, so it needs none. Until 1.1 these had nowhere to put a clause and were refused (`tightened-without-place`, now gone).
43. **Rules of their own are listed, not refused.** The contract says whoever changes one says whether it now refuses what was allowed, so a new or changed rule of its own with no clause is returned in `ToJudge` for them to judge, and isn't a problem.
44. **The informer recommends none of the three options.** Which is right depends on the data the users already keep, which the core can't see. M3-09 adds routing to whoever the profile names, and a recommendation where one can be made.
45. **A removed choice's stages are checked from one change to the next** (Change 0019): a removed choice must say its stage; a stage may go forward one step or more, never back; its sentence may be taken out only once it is deleted or the choice is offered again; and offering a choice again needs nothing more. The informer for a removed choice recommends deactivating it first, since that breaks nothing and can be reversed (the owner's words, 20 December 2026).
46. **One-way inheritance is checked by id** (contracts/app, decision 7): an app's rule, role, responsibility or skill whose id (its front matter's `id`, otherwise its file name) is one it inherits fails as `overrides-inherited`, whatever it says. What it inherits is the suite's own files, or a standalone app's copy, plus the bundle the suite installed, under `.quorfee/`. A `README.md` is for people and has no id.
47. **An app inside its suite on an earlier suite version isn't checked for overrides yet.** Its suite's files at that version are read from history through the repository adapter, which the core doesn't reach yet, so the check says so in a notice rather than checking against the wrong version (M2-07). *Amended by M2-07.T4:* it now is, through the suite's repository adapter when it is installed (decision 61); without one, the notice says so.
48. **A profile's bindings are read from the indented `capability: adapter` lines under `adapters:`**, since the front matter reader reads only flat fields and lists. An app binding a capability its inherited profile binds fails as `overrides-binding`.
49. **The front matter reader reads a list of flat maps** (`- id: "a"`, then the map's other lines indented further), for `suite.md`'s `apps`. A list that mixes strings and maps is refused. `suite.md` is otherwise still read with strings only: any other field that isn't a string makes it unreadable, as before.
50. **Secrets are found by shape, never repeated** (M2-07.R5): private key blocks, access keys and tokens that services issue with a fixed prefix, signed web tokens, a password or key given a value of eight or more characters, and a password in an address. A value that refers to a secret (a variable, a placeholder, or a `secret:` reference) isn't one. A finding names the file and line, never the value. Files over 5 MB, and files with a NUL byte in their first 8 KB, aren't read for secrets.
51. **Live data is found by kind of file**: tables, spreadsheets, database files and backups. Inside a `tests` folder, where an app keeps the data its tests use (ADR 0009), they are allowed.
52. **The scan skips folders whose names start with a dot, other than `.quorfee`**, because tools keep their own state there. Files whose names start with a dot, such as an environment file, are scanned. Asking the repository adapter which folders are its own comes with reaching it (M2-07). *Amended by M2-07.T4:* the scan now asks the repository adapter which folders are its own, and scans every other folder, dot-folders included; this rule applies only when no adapter is installed to ask, and a notice lists what was skipped.
53. **`status` lists a suite's apps** (M2-07.R4): those under `apps/`, with the suite version their `app.md` gives, and the standalone ones `suite.md` lists, whose versions are read through the repository adapter and are shown as not known until the core reaches it, with a notice. *Amended by M2-07.T4:* a standalone app's version is now read through the suite's repository adapter, from its `app.md` as recorded at its `location` (decision 63).
54. **One runner for repository adapters, minimal until M4-03** (M2-07.T4, the owner's choice of 20 December 2026): one process per operation, with no shell, in the repository's folder. A response that isn't what the protocol allows is a failure, with the last line of the program's log. A program that doesn't answer in ten minutes is stopped. M4-03 generalises it to every capability.
55. **A program may be started several ways, tried in order** (the declaration's `package.run`). The same runtime goes by different names on different systems, and one package serves them all. The way that started is used for the rest of the command.
56. **`init` provisions with the adapter the owner names, or the one free and local adapter installed** (M2-07.R2). Two free local adapters and no choice is refused, rather than picking one. None installed makes a plain folder, with a notice, as before.
57. **The binding goes into `profile.md` before the interview runs**, as a profile that isn't set up yet holding only `adapters` (profile contract, rule 5). The interview keeps it; an answer that would change it is left out, with a notice that changing it is a Change that moves the history.
58. **`init` records every file in the folder but the adapter's own folders**, the owner's files included, as the first change. If the adapter can't record it, everything `init` made is removed again, the adapter's own store included, and the owner told why.
59. **`init` refuses to provision over a `profile.md` already there**, since the binding would have nowhere to go without overwriting the owner's file.
60. **The tool server's `project.create` doesn't provision yet.** It makes a plain-folder suite, as before. It gains provisioning with the rest of M2-07.T4, in the Task's second pull request. *Superseded by decision 66.*
61. **A suite version's files are read from the change that first gave `suite.md` that version** (contracts/app, decision 9): `SuiteHistory` walks the history of `suite.md` from the newest change, reading each version it had, and stops once versions fall below the one asked for. A version the suite never had is a problem; history that can't be read is a notice, since the app may still be right.
62. **What an app inherits is read as the inherited copy holds it**: the profile and pins, the suite's rules, roles, responsibilities, skills, workflows and theme, and the bundle's manifest and folders, never `.quorfee/previous`. The same list makes a standalone app's copy and checks an app on an earlier version.
63. **A location and a stamp's source are folders on this machine, from the suite's or the app's folder, until M4-09** (suite contract, decision 5). The core runs the adapter in that folder and reads nothing there itself.
64. **Moving an app out goes through `export` and `import`**, filtering the neutral history to the app's folder (`HistoryFilter`), so any adapter that meets the contract can do it, and who made each change, when and why are kept exactly. It refuses when the app's files on disk aren't as last recorded, so nothing moves without its history.
65. **Making or moving an app records the suite's side last**: the new app repository can be removed if the suite's record fails, but nothing recorded is ever rewritten, so the order keeps a failure from leaving either half behind.
66. **The tool server's `project.create` provisions as `init` does**, through the one free local adapter beside quorfee, recorded as made by the caller; with `app: true` it makes an app inside its own suite.
67. **What an update would change is the difference between what the app inherits at its version and at the suite's**, read from the suite's history through its adapter: files added, changed and removed, named by kind and id, with the profile, the pins and the installed bundle named as a whole. Up to five ids are named for each kind, then how many more.
68. **An app with an offer still open isn't offered again**, matching the offer's title and its status `proposed` or `approved`, so running `update --offer` twice proposes nothing new. A rejected offer can be offered again.
69. **Taking a version records the approved Change record and the decision log with the files**, in one change through the adapter, so the history shows the approval and the move together. Recording the other Change and decision steps through the adapter is M2-07.T5 (Quorfee/Quorfee#299). *Amended by M2-07.T5:* approving the Change now records its record and log entry, so taking the version records only the app's files (decision 72).
70. **Taking a version checks the app against the new files before writing anything**, so a version that brings a file the app has its own of is refused, and the owner drops or renames the app's first.
71. **An app's catalogue is its suite's**: `ChangeControl.CatalogueRoot` is the suite's folder for an app inside it, and the inherited copy for a standalone app, so a gate is checked against the responsibilities the app inherits.
72. **Governance records through an `IStepRecorder` it is given**, never an adapter it finds (M2-07.T5): `ChangeControl` knows nothing of suites or adapters, and `StepRecorders.Control` gives it the suite's adapter, with where the repository is and the app's folder inside it. Each step's records, the log and, on approval, the Change's files go in one `record`.
73. **A step is written first and recorded second**, and put back if the adapter can't record it, since the log's next entry needs the records' hashes, and the adapter records files as they are. The owner's files an approved Change lists are never put back: they were the owner's edits before the step.
74. **Who a step is recorded as made by is a person**, by the name `--by` or the caller's token gives, until the profile says which names are AI roles (M2-02).
