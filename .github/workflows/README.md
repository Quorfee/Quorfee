# Quorfee's CI

`ci.yml` builds, tests and scans every pull request and every push to `main` (M0-03.R2). Feature M0-03, Task M0-03.T2. `native.yml` builds and tests the native `quorfee` binaries (M1-02.T2, [below](#native-builds)). Both are owned by the Release Engineer role (`maintain-pipeline`).

| Job | What it does | Tool |
|---|---|---|
| **Dependency rule** | Fails, naming each breach, when a change breaks the layout's dependency rule ([ADR 0008](../../decisions/0008-quorfee-repository-layout.md)) | [`scripts/layout/check_layout.py`](../../scripts/layout/README.md) |
| **Licences** | Fails when any file has no licence or copyright line, or names a licence whose text isn't in `LICENSES/` ([ADR 0012](../../decisions/0012-licensing-and-embedding.md); the map is [`REUSE.toml`](../../REUSE.toml)) | `reuse lint` ([REUSE](https://reuse.software)) |
| **Lint and format** | Lints the repository's Python for bugs, and checks its formatting | ruff (MIT), configured in [`ruff.toml`](../../ruff.toml) |
| **Test** | Runs every `test_*.py` under `scripts/`, then every reference adapter's own `test_*.py` under `adapters/`. The tests that validate against the contracts' schemas must run, not be skipped | Python's `unittest`, and `jsonschema` for those tests |
| **Build and test the core** | Restores from lock files, builds with warnings as errors, tests, and checks formatting. Then runs the conformance tests in `conformance/` against the `quorfee` tool it built, driving it only through its contract, and the repository capability's contract tests against the reference repository adapter (`QUORFEE_REPOSITORY_ADAPTER`, M2-07.V1). `native.yml` runs them again against each native binary. It fails if `core/global.json` doesn't pin the SDK. If `core/` ever has no solution, it says so and passes | The .NET SDK pinned in `core/global.json` ([ADR 0001](../../decisions/0001-core-and-cli-language.md)) |
| **Secret scan** | Scans the whole history, not just the change | gitleaks (MIT) |
| **Dependency scan** | Checks every lock file outside `spikes/` against the open OSV vulnerability database | OSV-Scanner (Apache 2.0) |
| **Static security analysis** | Runs the security rules for every language, pinned to one commit of the rules, so an adapter in any language is covered | Semgrep Community Edition (LGPL 2.1), with the Semgrep rules (Semgrep Rules License v1.0) |
| **CodeQL** | Runs on every change, now the repository is public (16 December 2026, [Change 0012](../../changes/0012-quorfee-is-public.md)). A private fork skips it | CodeQL (GitHub) |

## Decisions made beyond the requirements

Recorded so the next change reads them rather than re-deciding them ([CONSISTENCY.md](../../CONSISTENCY.md)):

1. **No paid service by default.** The repository is private. On a private repository, CodeQL, dependency review and GitHub's own secret scanning need GitHub's paid security products (Code Security and Secret Protection), and CodeQL's terms don't allow it on private code without it. So the scans use free, open-source tools that run anywhere, and CodeQL turns on by itself when the repository is made public (when it is free). The owner chose this on 14 December 2026, from the informer in the pull request that added this file (Quorfee/Quorfee#218), over paying for GitHub Code Security now. *Since 16 December 2026 the repository is public, so CodeQL runs and the free tools stay as they are ([Change 0012](../../changes/0012-quorfee-is-public.md)).*
2. **Every pin is exact.** Actions are pinned to a full commit, with the version in a comment. gitleaks and OSV-Scanner are pinned to a version and a SHA-256 hash, checked before they run. ruff, Semgrep, jsonschema and reuse are pinned to a version. The Semgrep rules are pinned to one commit, so a result changes only when the code or the pin does.
3. **Security rules only.** Semgrep runs only the rules in the rules repository's `security` folders. Its correctness and style rules aren't the job of this scan.
4. **`spikes/` is not scanned for dependencies or by static analysis.** Spikes are throwaway and never ship, and a new advisory in one would fail every unrelated change. The secret scan still covers them, because a leaked secret is leaked wherever it sits.
5. **The finished backlog scripts keep their formatting.** `scripts/backlog/` was one-off tooling, already run ([Change 0004](../../changes/0004-lightweight-backlog.md)). It is linted, with three style rules switched off for it, but not reformatted ([`ruff.toml`](../../ruff.toml)).
6. **Lint finds bugs, not style.** ruff runs pycodestyle's error rules, pyflakes and bugbear (`E4`, `E7`, `E9`, `F`, `B`), with 120-character lines.
7. **No telemetry from the tools.** The .NET SDK and its test platform would otherwise report usage to their maker. CI switches both off, in keeping with [docs/PRIVACY.md](../../docs/PRIVACY.md) (M1-01.T2).
8. **Adapters' own tests run in the Test job.** The first adapter code, the reference repository adapter (M2-07.T3), is Python with no dependencies, so its tests need no build. An adapter in another language adds its build when it comes (M4-03). The capability's contract tests run in the conformance step instead, since they live in `conformance/`, which may not name `adapters/`: CI names the reference adapter to them in `QUORFEE_REPOSITORY_ADAPTER`. The conformance runner was added by M1-02.T1, in the core's job, since it needs the tool that job builds; `native.yml` runs it on each operating system against the native binaries (M1-02.T2).

## Native builds

`native.yml` builds the `quorfee` tool as a native binary for each of the six targets ADR 0001 names, and runs M1-02.V1 against each one on a machine without .NET. Feature M1-02, Task M1-02.T2.

| Target | Runner |
|---|---|
| `linux-x64` | `ubuntu-24.04` |
| `linux-arm64` | `ubuntu-24.04-arm` |
| `osx-arm64` | `macos-15` |
| `osx-x64` | `macos-15-intel` |
| `win-x64` | `windows-2025` |
| `win-arm64` | `windows-11-arm` |

Each target's job:

1. builds the binary from the target's own lock files, with warnings as errors, and fails if the build wrote or changed a lock file;
2. packages it with a bundle built from this repository in a `bundle` folder beside it, as the tool expects, and keeps the package as a build artifact, `quorfee-<target>`, for 14 days;
3. on Linux, fails if the binary needs a glibc newer than 2.34;
4. removes every copy of .NET from the runner, and checks that none is left;
5. runs the conformance tests in `conformance/` against the binary, and the repository capability's against the reference repository adapter, so it is proved on each operating system an owner's machine may run;
6. makes a suite repository with the bundle shipped beside the binary, and checks its status.

osx-arm64 is retried once, then skipped with a warning, when GitHub has no runner for it (decision 15).

### Decisions made beyond the requirements

9. **Each target is built on a runner of its own OS and architecture.** A native build can't be made for another OS. Building for another architecture on the same OS needs extra toolchains, and its binary still has to run somewhere to be tested. A runner of the target's own kind does both.
10. **.NET is removed, not just left off the PATH.** The runners come with .NET installed, and a binary that wrongly needed it could find it by its default install folders. Removing every copy makes "without .NET" true, not assumed.
11. **It runs only when the tool could have changed**: a change to `core/`, `conformance/`, `contracts/`, `adapters/repository/`, `scripts/bundle/` or this workflow, on a pull request or on `main`. It can also be run by hand. On a private repository, macOS minutes count ten times and Windows minutes twice against the plan's free minutes, so running it on every change would use them up for nothing (decision 1). Since the repository became public (16 December 2026, [Change 0012](../../changes/0012-quorfee-is-public.md)) its minutes are free, and the paths stay so runs aren't made for nothing. The owner chose this on 15 December 2026, from the informer in the pull request that added `native.yml` (Quorfee/Quorfee#233), over running it on every change or only on `main`.
12. **The artifacts are builds, not releases.** They are for testing a change on a real machine. Signing, checksums, a software bill of materials and licence notices come with releases (M10-03), which wrap these same binaries.
13. **The Linux binaries need glibc 2.34 or later**, which Ubuntu 22.04, Debian 12 and RHEL 9 have. CI fails if that rises, so a newer runner image can't quietly drop those systems. Linux systems without glibc, such as Alpine, aren't covered yet.
14. **Every text file is checked out with LF line endings, on every OS** ([`.gitattributes`](../../.gitattributes)). A bundle's text files must use LF only, and Git on Windows checks files out with CRLF unless told otherwise, so the Windows jobs, and any Windows contributor, would build a bundle the builder refuses.
15. **osx-arm64 is retried once, then skipped, when GitHub has no runner for it.** GitHub is often short of macOS arm64 runners, and gives up on a job it can't place after about 15 minutes ("The job was not acquired by Runner of type hosted even after multiple attempts"). That says nothing about the code, and waiting longer would only hold the pipeline up. So three small jobs decide: `osx-arm64 runner check` reads, from GitHub's API, whether the job ran (a job never given a runner has no steps and no runner name); `osx-arm64 retry` runs the same steps once more if it didn't; and `osx-arm64 result` passes, fails if the build or its tests ran and failed, or, if the retry got no runner either, passes with a warning in the run's summary that osx-arm64 was skipped. It also fails if the retry should have run and didn't, or can't be found, so a broken retry can't pass as "no runner". A build that ran and failed always fails the run. **`osx-arm64 result` is the job to read.** GitHub records a job it never placed as cancelled, not failed, and `continue-on-error` covers only failures, so a run whose first osx-arm64 job got no runner still shows as failed overall, even when the retry passes (first seen in run 49647736490, and fixed in M1-02.T3, Quorfee/Quorfee#247). The retry's condition starts with `!cancelled()` because of this: without a status function GitHub adds `success()`, which is false once the first job has been cancelled. The retry is named from its matrix (`${{ matrix.rid }} retry`) so GitHub doesn't add the matrix's values to its name, and the result job can find it by name. Only osx-arm64 is treated this way: the other targets haven't been short of runners so far. When a skipped target's output is needed, build it by hand: run Native builds from the Actions tab (it can be started by hand, decision 11), or build on an Apple silicon Mac with the steps in `native.yml`. The owner chose this on 15 December 2026, over waiting, failing, or GitHub's paid larger runners (decision 1). Mac support costs extra on every hosted CI service, which is why some projects support Macs only in part; if runners stay short, osx-arm64 could become an experimental target, or move to a later phase.

## In progress

`in-progress.yml` runs when an issue gets the label `in progress`. It adds the issue to the owner's project if it isn't there, sets its status to "In progress", then removes the label. Removing the label raises an `unlabeled` event, not `labeled`, so it doesn't run again.

It needs three settings, which only the owner can make:

| Setting | What |
|---|---|
| Secret `PROJECT_TOKEN` | A personal access token (classic) with the `project` scope. It needed `repo` too while the repository was private; since 16 December 2026 it is public, and `repo` can be dropped. The repository is owned by a user, and GitHub's own `GITHUB_TOKEN` can't edit a user's project. Fine-grained tokens can't reach a user's project either |
| Variable `PROJECT_NUMBER` | The number in the project's URL (`github.com/users/<owner>/projects/<number>`) |
| Label `in progress` | Must exist in the repository. The workflow doesn't create it |

Two optional variables, `PROJECT_STATUS_FIELD` (default `Status`) and `PROJECT_IN_PROGRESS_VALUE` (default `In progress`), cover a project that names them differently.

If a setting is missing, or the project, field or option can't be found, the job fails with a message saying which, and leaves the label on the issue.

### Decisions made beyond the requirements

16. **Not a Task of the backlog.** It was asked for in conversation, so there is no Feature or Task ID for it. The owner can raise one if the backlog should carry it.
17. **The project is found at run time, by number, field name and option name**, not by stored node IDs, so a renamed or rebuilt option fails loudly instead of using a stale ID.
18. **The label comes off last.** If setting the status fails, the label stays, so the request isn't lost.
19. **No third-party actions.** It uses the `gh` tool already on the runner, so there is nothing new to pin.
20. **The token is the owner's choice.** A classic personal access token is the only kind that can edit a user's project, and it is broad. The owner sets it up and can switch to a GitHub App token if the repository moves to an organisation.

## Updating a pin

- **An action:** find the release's commit (`git ls-remote --tags https://github.com/<owner>/<action> 'v*'`; for an annotated tag, use the `^{}` line), and replace both the commit and the version comment.
- **gitleaks or OSV-Scanner:** change the version, and replace the hash with the one in the release's own checksums file, after checking it matches the downloaded file.
- **ruff, Semgrep or the Semgrep rules:** change the version or commit, and run the job once before merging, since new rules can find new things.

A new tool needs a reason, and a licence that allows Quorfee's ([ADR 0001](../../decisions/0001-core-and-cli-language.md), rule 6). The Security Officer (`approve-security`) approves it.

## Settings only the owner can change

CI reports results, but doesn't block merging on its own. To make every job required, protect `main` in the repository's settings and mark the jobs above as required checks. That is the owner's setting, not this file's. `native.yml` runs only on some changes (decision 11), so a pull request that doesn't touch them never reports its jobs; GitHub would wait for them forever if they were required.
