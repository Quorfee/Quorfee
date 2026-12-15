# Quorfee's CI

`ci.yml` builds, tests and scans every pull request and every push to `main` (M0-03.R2). Feature M0-03, Task M0-03.T2. Owned by the Release Engineer role (`maintain-pipeline`).

| Job | What it does | Tool |
|---|---|---|
| **Dependency rule** | Fails, naming each breach, when a change breaks the layout's dependency rule ([ADR 0008](../../decisions/0008-quorfee-repository-layout.md)) | [`scripts/layout/check_layout.py`](../../scripts/layout/README.md) |
| **Licences** | Fails when any file has no licence or copyright line, or names a licence whose text isn't in `LICENSES/` ([ADR 0012](../../decisions/0012-licensing-and-embedding.md); the map is [`REUSE.toml`](../../REUSE.toml)) | `reuse lint` ([REUSE](https://reuse.software)) |
| **Lint and format** | Lints the repository's Python for bugs, and checks its formatting | ruff (MIT), configured in [`ruff.toml`](../../ruff.toml) |
| **Test** | Runs every `test_*.py` under `scripts/`. The tests that validate against the contracts' schemas must run, not be skipped | Python's `unittest`, and `jsonschema` for those tests |
| **Build and test the core** | Restores from lock files, builds with warnings as errors, tests, and checks formatting. Then runs the conformance tests in `conformance/` against the `quorfee` tool it built, driving it only through its contract. It fails if `core/global.json` doesn't pin the SDK. If `core/` ever has no solution, it says so and passes | The .NET SDK pinned in `core/global.json` ([ADR 0001](../../decisions/0001-core-and-cli-language.md)) |
| **Secret scan** | Scans the whole history, not just the change | gitleaks (MIT) |
| **Dependency scan** | Checks every lock file outside `spikes/` against the open OSV vulnerability database | OSV-Scanner (Apache 2.0) |
| **Static security analysis** | Runs the security rules for every language, pinned to one commit of the rules, so an adapter in any language is covered | Semgrep Community Edition (LGPL 2.1), with the Semgrep rules (Semgrep Rules License v1.0) |
| **CodeQL** | Runs only once the repository is public. Skipped until then | CodeQL (GitHub) |

## Decisions made beyond the requirements

Recorded so the next change reads them rather than re-deciding them ([CONSISTENCY.md](../../CONSISTENCY.md)):

1. **No paid service by default.** The repository is private. On a private repository, CodeQL, dependency review and GitHub's own secret scanning need GitHub's paid security products (Code Security and Secret Protection), and CodeQL's terms don't allow it on private code without it. So the scans use free, open-source tools that run anywhere, and CodeQL turns on by itself when the repository is made public (when it is free). The owner chose this on 14 December 2026, from the informer in the pull request that added this file (Quorfee/Quorfee#218), over paying for GitHub Code Security now.
2. **Every pin is exact.** Actions are pinned to a full commit, with the version in a comment. gitleaks and OSV-Scanner are pinned to a version and a SHA-256 hash, checked before they run. ruff, Semgrep, jsonschema and reuse are pinned to a version. The Semgrep rules are pinned to one commit, so a result changes only when the code or the pin does.
3. **Security rules only.** Semgrep runs only the rules in the rules repository's `security` folders. Its correctness and style rules aren't the job of this scan.
4. **`spikes/` is not scanned for dependencies or by static analysis.** Spikes are throwaway and never ship, and a new advisory in one would fail every unrelated change. The secret scan still covers them, because a leaked secret is leaked wherever it sits.
5. **The finished backlog scripts keep their formatting.** `scripts/backlog/` was one-off tooling, already run ([Change 0004](../../changes/0004-lightweight-backlog.md)). It is linted, with three style rules switched off for it, but not reformatted ([`ruff.toml`](../../ruff.toml)).
6. **Lint finds bugs, not style.** ruff runs pycodestyle's error rules, pyflakes and bugbear (`E4`, `E7`, `E9`, `F`, `B`), with 120-character lines.
7. **No telemetry from the tools.** The .NET SDK and its test platform would otherwise report usage to their maker. CI switches both off, in keeping with [docs/PRIVACY.md](../../docs/PRIVACY.md) (M1-01.T2).
8. **Not yet covered:** adapters' own builds and tests, added by the Feature that writes their first code (M4-03). The conformance runner was added by M1-02.T1, in the core's job, since it needs the tool that job builds; M1-02.T2 runs it on each operating system against the native binaries.

## Updating a pin

- **An action:** find the release's commit (`git ls-remote --tags https://github.com/<owner>/<action> 'v*'`; for an annotated tag, use the `^{}` line), and replace both the commit and the version comment.
- **gitleaks or OSV-Scanner:** change the version, and replace the hash with the one in the release's own checksums file, after checking it matches the downloaded file.
- **ruff, Semgrep or the Semgrep rules:** change the version or commit, and run the job once before merging, since new rules can find new things.

A new tool needs a reason, and a licence that allows Quorfee's ([ADR 0001](../../decisions/0001-core-and-cli-language.md), rule 6). The Security Officer (`approve-security`) approves it.

## Settings only the owner can change

CI reports results, but doesn't block merging on its own. To make every job required, protect `main` in the repository's settings and mark the jobs above as required checks. That is the owner's setting, not this file's.
