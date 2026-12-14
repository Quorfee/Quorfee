# ADR 0001: Quorfee's own core and CLI implementation language

- **Status:** Accepted by the owner on 14 December 2026. The pull request that added it (Quorfee/Quorfee#215) was merged, and the owner confirmed acceptance.
- **Feature / Task:** M0-02 / M0-02.T1 (Quorfee/Quorfee#85)
- **Implements:** [M0-02.R1](../backlog/features/M0-02.md#m0-02r1-every-core-choice-is-an-owner-accepted-decision-with-options), [M0-02.R3](../backlog/features/M0-02.md#m0-02r3-quorfees-implementation-language-stays-inside-its-core)
- **Drafted by:** an AI agent session, acting for the architect role (`guard-contracts`)
- **Gate:** owner (needs owner approval: yes)
- **Layer:** Quorfee core
- **Related:** [SELF_APPLIED.md](../SELF_APPLIED.md) exception E2, [LAYERS.md](../LAYERS.md) ("The core language never leaks"), [ISSUES.md](../ISSUES.md)

> Decision records live in the suite's `decisions/` folder ([ADR 0009](0009-suite-and-app-repository-layouts.md)). This record uses field lines; it moves to front matter when the decision log's check lands (M2-06), as [ADR 0004](0004-document-formats.md) says.

## Scope: this decision is about Quorfee, not about apps

This decision covers **only the program that is Quorfee itself**: the `quorfee` command line tool, the tool server that chat clients drive (M1-04), and the engine behind them (checks, the role and workflow engine).

It says **nothing** about the technology of the apps Quorfee helps build. That is chosen by each owner, through the adapters their profile selects ([ADAPTERS.md](../ADAPTERS.md)). In particular:

- Reference technology profile A also uses .NET. That is a coincidence of two separate decisions: profile A is the owner's test choice (exception E3, [ADR 0011](0011-reference-technology-profiles.md)), and this record is the core's language (exception E2). Neither depends on the other. Changing one must never change the other.
- Nothing in this record is a default, a recommendation or a preference for any app, suite or adapter.

## Context

- The owner has decided that Quorfee's core and CLI are written in .NET ([ISSUES.md](../ISSUES.md); exception E2, approved 13 December 2026). This record writes down that decision, the options it was taken over, and the rules that keep it contained.
- Principle 1 (Minimalistic) says Quorfee never says "at its core is" a particular platform. E2 is the declared exception: legitimate only while it sits in the core, is declared, and is contained ([ETHOS.md](../ETHOS.md), "Quorfee applied to itself").
- [LAYERS.md](../LAYERS.md) sets three rules for the core language: contracts are language-neutral, adapters can be written in any language and run out of process, and the core stays thin enough to rewrite in weeks.
- M1-02.R1 needs the CLI to work on Linux, macOS and Windows with nobody needing Quorfee's implementation language installed.
- The feasibility spike (M0-05, [report](../spikes/feasibility/REPORT.md) section 10) recommends a declared, language-neutral contract for the test hook and pinned toolchains. Both rely on the contracts being independent of the core's language, which this record requires.

## Decision 1: the implementation language

### Options

| Option | For | Against |
|---|---|---|
| **A. .NET (C#)** *(owner's decision)* | Mature, open source (MIT) and supported on Linux, macOS and Windows. Long-term-support releases on a predictable yearly cycle. Self-contained single-file and native ahead-of-time builds, so users need no runtime. Strong standard library for files, processes, JSON and HTTP, which is most of what the core does. The owner's choice. | Native builds must be made on each target OS (no full cross-compiling), so release builds need one runner per OS. Native ahead-of-time compilation restricts reflection-heavy libraries. Binaries are larger than Go's or Rust's. Shares a language with reference profile A, which risks the two being confused. |
| **B. TypeScript on Node.js** | Very large ecosystem, familiar to many contributors, and the language of most chat tool server examples. | Needs Node.js installed, or a bundled runtime with larger binaries. Shares a language with reference profile B, the same confusion risk as A. Not the owner's choice. |
| **C. Go** | Single static binaries, cross-compiled from one machine. Small and fast to start. | Smaller standard tooling for schema-driven code. Not the owner's choice. |
| **D. Rust** | Small, fast, safe binaries, cross-compiled. | Slowest to write and change, which works against keeping the core quick to rewrite. Not the owner's choice. |

### Recommendation

**Option A, .NET**, as the owner has decided. B, C and D each have real strengths, Go in particular for distribution, and A meets every need the core has. The owner's reasons are their own and are not recorded here. The containment rules below are what make the choice safe: because nothing outside the core depends on it, the choice can be revisited later through a Change ([OPEN_ADAPTATION.md](../OPEN_ADAPTATION.md)) without touching any requirement, profile, contract or adapter.

### Version

- **Recommended:** the current long-term-support release, **.NET 10** (supported to November 2028), pinned exactly for the SDK and for every package, with a lock file.
- Move to the next long-term-support release (expected .NET 12, November 2027) through a Change, within six months of its release and before .NET 10 support ends. Short-term-support releases are not used.
- The pin is the core's own. It never constrains the runtime versions an adapter pins for an app ([Change 0005](../changes/0005-feasibility-spike-decision.md), section 7; spike report section 10, "Pin the toolchain with the adapters").

## Decision 2: how the CLI reaches people

M1-02.R1: nobody needs .NET installed to use Quorfee.

### Options

| Option | For | Against |
|---|---|---|
| **A. Self-contained binaries per OS and architecture, native ahead-of-time compiled** *(recommended)* | One file per platform, no runtime needed, fast to start (which matters when chat clients start the tool server often). Ahead-of-time compilation also keeps the core honest: it rules out heavy reflection and plugin loading, which the containment rules forbid anyway. | One build runner per OS. Every library the core uses must work with ahead-of-time compilation. |
| **B. Self-contained single-file binaries, not ahead-of-time compiled** | No runtime needed, and no restrictions on libraries. | Larger files, slower start. |
| **C. A .NET tool package on a .NET package registry** | One command to install for people who already have .NET. | Needs .NET installed, so it can't be the main way in (M1-02.R1). Shows the core's language to users. One more channel to sign and secure. |

### Recommendation

- **A as the main way to get Quorfee**, for at least Windows (x64, Arm64), Linux (x64, Arm64) and macOS (Arm64, x64). If a library the core needs can't be compiled ahead of time, the release engineer raises an informer with B as the fallback, rather than switching quietly.
- **B is the fallback**, used only as above.
- **C is not offered for now** (owner's decision, 14 December 2026). It is reconsidered later under M10-03 (release and versioning), and if added it is only ever an extra, never the main way.
- The tool server for chat clients (M1-04) ships in the same binaries; the commands are M1-02's and M1-04's to define.
- Signing, checksums, the software bill of materials and wrappers for OS package managers are M10-03's and M0-03's, and they wrap these same binaries. No channel may need .NET installed except C.

## How .NET stays inside the core

These rules are what make exception E2 *contained*. Each one names how it is checked, so a leak is found rather than discovered later.

| # | Rule | Checked by |
|---|---|---|
| 1 | **Contracts are language-neutral schemas, and the schema is the source of truth.** The requirements language, profile, rules, roles, responsibilities, adapter interface, test hook and tool server tools are defined as schemas under `contracts/`, as JSON Schemas ([ADR 0004](0004-document-formats.md)). Any .NET types for them are generated from, or tested against, the schemas. A schema never refers to a .NET type, namespace or convention. | M0-03's dependency-rule check; `quorfee check` (core-language types in contracts, [LAYERS.md](../LAYERS.md)); contract tests that validate fixtures against the schemas, not against .NET types |
| 2 | **Adapters, and everything else outside the core, run out of process**, through the language-neutral protocol settled in [ADR 0003](0003-adapter-mechanism.md). The core never loads code from an adapter, role, skill or app into its own process, even when that code is .NET. Reference profile A's adapters therefore run as their own processes, just as profile B's do. | M0-03's dependency-rule check (nothing outside `core/` references the core's projects, and the core references nothing outside it but `contracts/`); M0-02.V1 checks the adapter example has one adapter not written in .NET |
| 3 | **Nothing Quorfee installs or generates carries .NET.** The bundle (M1-01), suite and app repositories (M2-07), and generated apps contain no core binaries, .NET project files or .NET configuration from the core. A generated app needs no part of Quorfee to run or be maintained ([LAYERS.md](../LAYERS.md), generated apps). Any .NET in a generated app comes from the adapters the owner chose, and only from them. | M1-01's bundle tests; M5-09's technology swap proof |
| 4 | **What users see is language-neutral.** Commands, flags, exit codes, machine-readable output and error messages are defined by the CLI's own contract. Users never see .NET stack traces, .NET configuration files or .NET terms; internal errors are reported in Quorfee's terms, with detail in a log. | M1-02.V1 (runs on machines without .NET); review of the CLI contract |
| 5 | **The core stays rewritable.** The core is tested from outside as a black box: a conformance suite drives the CLI and the tool server through their contracts only. A rewrite in another language is proved by passing the same suite, untouched. If the core can no longer plausibly be rewritten in weeks, the architect raises an informer ([LAYERS.md](../LAYERS.md)). | The conformance suite, set up in M0-03 and grown with M1-02 and M1-04 |
| 6 | **The core's dependencies are few, pinned and checked.** The SDK and every package are pinned with a lock file. A new dependency needs a reason, and its licence must allow Quorfee's licence (M0-04). Security covers Quorfee's own supply chain ([ETHOS.md](../ETHOS.md), Governed). | M0-03's CI; the security officer (`approve-security`) for new dependencies |

## Consequences

- **Exception E2 is now backed by this record.** Its "how it's contained" column already says what rules 1 to 4 say. No change to [SELF_APPLIED.md](../SELF_APPLIED.md) is proposed.
- **M0-02.T2 and T3 build on this record.** The adapter protocol (T2) must be usable from any language with no .NET libraries. The layout (T3) places `core/` so that rules 1 to 3 can be checked mechanically.
- **M0-03** adds the dependency-rule check, the pinned SDK and lock files, and the start of the conformance suite.
- **M1-02 and M1-04** build to Decision 2, and their tests run on machines without .NET.
- **M10-03** adds signing and any extra channels, wrapping the same binaries.
- **Release builds need a runner on each OS** (Decision 2A). This is a cost of the choice, not a leak: it stays in Quorfee's own build.
- **Revisiting the choice** is a Change to this record and to E2. Because of rules 1 to 5, it touches no requirement, profile, contract, adapter or app.

## Owner's decisions

Recorded on 14 December 2026, in conversation, while this record was proposed:

1. **The .NET tool package (Decision 2C):** left out for now, and considered later under M10-03.
2. **The reasons for .NET:** the owner's own. This record states the choice and does not record the reasons.
