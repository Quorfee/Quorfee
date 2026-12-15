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
| `src/Quorfee.Core/` | The engine. So far: the bundle (M1-01), in `Bundles/` |
| `tests/Quorfee.Core.Tests/` | Its unit tests |

### The bundle (M1-01)

`BundleInstaller` installs, reinstalls, upgrades and rolls back the bundle under a repository's `.quorfee/`, with the results the [bundle contract](../contracts/bundle/README.md) asks for. `BundleTree` checks a release or an installation on disk, and `BundleManifest` reads and checks a manifest, with its integrity hash over canonical JSON (`CanonicalJson`). Every refusal is a `BundleProblem` with a stable code and a plain-English message, never a .NET exception (ADR 0001, rule 4).

The core installs bundles but doesn't build them: building reads `roles/`, `skills/`, `workflows/` and `templates/`, which the core must never depend on. The builder is [`scripts/bundle/`](../scripts/bundle/README.md).

## Build and test

```bash
dotnet build Quorfee.slnx -c Release -warnaserror
dotnet test --solution Quorfee.slnx -c Release
dotnet format Quorfee.slnx --verify-no-changes
```

Set `DOTNET_CLI_TELEMETRY_OPTOUT=1` and `TESTINGPLATFORM_TELEMETRY_OPTOUT=1` first, as CI does: otherwise the SDK and its test platform report usage to their maker.

## Decisions made beyond the requirements

Recorded so the next change reads them rather than re-deciding them ([CONSISTENCY.md](../CONSISTENCY.md)):

1. **The library uses no packages.** Everything it needs is in .NET itself. The tests use one: xUnit v3 (Apache 2.0), on Microsoft's test platform, which the .NET 10 SDK runs with `dotnet test --solution`.
2. **The manifest's patterns are read from the contract's schema**, which is built into the core, so the schema stays the source of truth (ADR 0001, rule 1). A pattern must match the whole value, so .NET's `$` can't let a trailing line break through.
3. **Roll back restores from a kept copy in `.quorfee/previous/`.** An upgrade moves the installation it replaces there, and a roll back moves it back and removes it. Only the last upgrade can be rolled back. This needs nothing outside the repository, and no repository capability, which comes in M2-07. The contract left this choice to M1-01.T2.
4. **Each step stages the release in `.quorfee/.staging/`, checks the copy, then swaps it in.** If the swap fails part-way, what was moved out is moved back. If an upgrade fails part-way, the copy kept by the upgrade before it is lost, and the installation is as it was.
5. **Only files the manifest lists are copied**, so nothing else in a release folder comes along.
6. **Links are refused anywhere in a release or an installation**, even links that point nowhere, so a bundle can never reach outside itself.
7. **The SDK's source-link step is off.** It reads the repository's version control, which ties the build to one kind of repository (ADR 0010), and it can't read this repository's SHA-256 object format.
8. **The library is marked compatible with ahead-of-time compilation** (ADR 0001, decision 2), so the build warns about anything that would stop the CLI compiling to native binaries.
9. **Tests use neutral names** (`example-role`, `example-skill`), never a real role or responsibility id, which the core must never name.
10. **Packages come from nuget.org only** (`nuget.config`), and **lock files are made with Microsoft's own build of the pinned SDK**, which CI uses. Other builds of the same SDK version, such as a Linux distribution's, can ask for slightly different versions of the packages the SDK adds by itself, and carry their own copies of them. A lock file made with one then fails CI's locked restore.
