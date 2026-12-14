# ADR 0011: The two reference technology profiles

- **Status:** Accepted by the owner on 14 December 2026. The pull request that added it (Quorfee/Quorfee#215) was merged, and the owner confirmed acceptance.
- **Feature / Task:** M0-02 / M0-02.T4 (Quorfee/Quorfee#88)
- **Implements:** [M0-02.R1](../backlog/features/M0-02.md#m0-02r1-every-core-choice-is-an-owner-accepted-decision-with-options)
- **Drafted by:** an AI agent session, acting for the architect role (`recommend-adapters`)
- **Gate:** owner (needs owner approval: yes)
- **Layer:** Adapters, selected by test profiles under `samples/profiles/`
- **Inputs:** the feasibility spike ([briefs](../spikes/feasibility/briefs/), [FINDINGS.md](../spikes/feasibility/FINDINGS.md), [REPORT.md](../spikes/feasibility/REPORT.md) sections 6, 7 and 10), [Change 0005](../changes/0005-feasibility-spike-decision.md)
- **Related:** [SELF_APPLIED.md](../SELF_APPLIED.md) exception E3, [ADR 0001](0001-core-and-cli-language.md) (the core's language, a separate decision), [ADR 0003](0003-adapter-mechanism.md) (adapters), [ADR 0009](0009-suite-and-app-repository-layouts.md) (pins)

## What these profiles are, and are not

Quorfee tests itself on two technology profiles: **A: .NET** and **B: TypeScript/React**. They are the owner's test choices. They prove that adapters can be swapped and give the framework something real to test against (exception E3).

They are **not defaults and not recommendations**. No suite gets them unless its owner chooses them. No requirement, contract, role, skill or core file may assume either. Profile A using .NET is unrelated to the core being written in .NET ([ADR 0001](0001-core-and-cli-language.md)): changing one never changes the other.

## What a profile binds

A technology profile is the set of adapters a profile binds, one per capability ([ADR 0003](0003-adapter-mechanism.md)). This record decides the app technology the two reference profiles use, which later Features build as adapters (see Consequences):

| Concern | Profile A: .NET | Profile B: TypeScript/React |
|---|---|---|
| Runtime and language | .NET 10 (long-term support), C# | Node.js, the current Active long-term-support line, TypeScript throughout |
| Server | ASP.NET Core | Fastify |
| Screens | Blazor (a Blazor Web App with interactive server rendering) | React, a single-page app built with Vite and served by the same server |
| Data access | Entity Framework Core | None: a thin data module generated for each app |
| Storage | A relational database: SQLite, one database file | JSON files on disk (confirmed by the owner) |
| Upgrades of stored data | Entity Framework Core migrations | A data format version, with upgrade steps run at start, keeping the previous file as a backup |
| Test interface | An HTTP API with JSON bodies, to one declared contract shared by both. This is the reference profiles' choice, so one test adapter serves both in the swap test; M4-03.R6 still lets any adapter declare its own | The same |

Capabilities not listed here (identity, hosting and deployment, other form factors) are decided by the Features that build them (M4-04, M5-06, M6-01 to M6-06), for each profile, through the same gate.

The two profiles are chosen to **differ as much as possible** while each is a usual, well-supported way to build a business app: a different language, server-rendered screens against a browser app, a relational database against plain files, a mapping library against none, and schema migrations against versioned data. A requirement that runs on both is unlikely to have leaned on either.

## Options considered

Runtime, server and data access for A (.NET, ASP.NET Core, Entity Framework Core) and the runtime and screens for B (Node.js, TypeScript, React) follow the owner's choice of the two profiles (exception E3) and the stacks proposed for them when this Task was planned, and are not reopened here; accepting this record accepts them. The options below are for what was still open.

### Profile A

| Concern | Options | Recommendation and why |
|---|---|---|
| Screens | **Blazor** · Razor Pages or MVC (server pages) · a JavaScript front end | **Blazor.** Interactive screens in the same language, as the spike used. A JavaScript front end would overlap profile B and weaken the swap test. Server pages give less interactive screens than users now expect. |
| Storage | **SQLite** · PostgreSQL · SQL Server | **SQLite.** Free, no server to install, runs offline on any machine and in CI ("it just works"), and passed every spike test. Its limit, one machine, is declared by the adapter, so a need beyond it raises an informer. PostgreSQL is the natural second relational option when hosting (M5-06) needs a shared database server, added then as an informed choice. SQL Server's paid editions and the free edition's limits make it an informed choice, never the reference. |
| Upgrades | **Migrations applied as a release step** · applied automatically at start | **A release step**, so a failed migration stops a release rather than a running app, and can be rolled back (M9-09). Local runs and tests may apply them at start. |

### Profile B

| Concern | Options | Recommendation and why |
|---|---|---|
| Server | Node.js's built-in server (as the spike) · **Fastify** · Express · a full-stack framework (for example Next.js) | **Fastify.** Small, maintained and widely used, and it validates requests against JSON Schemas natively, which matches Quorfee's contracts ([ADR 0004](0004-document-formats.md)). The built-in server needs more hand-written code in every generation, which is where the spike saw drift. Express is older and adds little. A full-stack framework ties screens and server together and brings its own hosting assumptions. |
| Build of screens | esbuild alone (as the spike) · **Vite** | **Vite.** The usual build tool for React, built on the same fast bundling, with a development server; fewer hand-written build steps in each generation. |
| Storage | **JSON files** · an embedded database | **JSON files**, as the owner confirmed. An embedded database would overlap profile A. Writes go to a temporary file and replace the old one in one step; the declared limits are one app process at a time and moderate data volume (report section 6), so needs beyond them raise informers (M4-03.V2). |

## Versions and pins

- Every runtime, library and build tool is **pinned exactly** in the suite's `pins.json` ([ADR 0009](0009-suite-and-app-repository-layouts.md), M2-08), with a lock file in each generated app. Nothing floats.
- **Runtimes stay on long-term-support releases.** Where the newest version of a library needs a newer runtime (as the spike found with Entity Framework Core), the pin keeps the last version that supports the pinned runtime, and the architect is told through an informer. Moving the runtime is a suite-level Change.
- Exact versions are chosen when M4-03 starts, from what is current then, and recorded in the test profiles under `samples/profiles/`.

## Licences and terms

Everything named above is open source under permissive licences: .NET, ASP.NET Core, Blazor and Entity Framework Core (MIT); SQLite (public domain); Node.js, React, Fastify and Vite (MIT); TypeScript (Apache 2.0). None puts an obligation on the generated app's code, and none needs a payment. Each adapter's manifest still declares the licence and terms of what it wraps (M4-03.R5), and they are checked again when the versions are pinned.

## Consequences

- **M4-03** builds both storage adapters and the shared test interface contract. **Both reference UI adapters must exist by M5-09** (Iteration 6), which swaps to B including its screens. Profile A's is built with the first slice (M5-02, rendering M4-06's technology-free UI definition); M6-02 (Iteration 7) generalises UI generation later. Profile B's is built by Task M5-09.T2 (the owner's decision on the informer below). **M5-02** generates on A first, then **M5-09** swaps to B with no requirement change, for both sample domains.
- **The test profiles** live under `samples/profiles/` ([ADR 0008](0008-quorfee-repository-layout.md)), as exception E3 says. They are never copied into the bundle or a starter.
- **Changing a reference profile** is a Change to this record, approved by the owner. It changes no requirement.
- **The spike's briefs become adapter skills.** What the briefs told a generator about each stack moves into the adapters' skills and templates, in M4-03 and M4-06, with the lessons in report section 10.

## Owner's decisions

Recorded on 14 December 2026, in conversation, while this record was proposed:

1. **Storage for A:** SQLite for the reference profile, with PostgreSQL added under M5-06 when a shared database server is needed. Agreed.
2. **Server for B:** Fastify, rather than Node.js's built-in server as in the spike. Agreed.

## Informer for the owner

**Decided by the owner on 14 December 2026: option (a).** Task M5-09.T2 (Quorfee/Quorfee#213) builds profile B's UI adapter.

**Profile B's UI adapter has no Feature before M5-09.** M5-09 swaps a sample app to profile B, screens included, in Iteration 6, but the backlog builds UI adapters generally only in M6-02 (Iteration 7). The options:
- **(a) Add a Task to M5-09** to build profile B's UI adapter *(recommended: smallest change, and the swap test is what needs it)*.
- **(b) Move the reference UI adapters into M5-02**, so both exist from the first slice.
- **(c) Move M6-02 before M5-09.**
