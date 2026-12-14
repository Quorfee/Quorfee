# ADR 0008: Quorfee's own repository layout and dependency rule

- **Status:** Accepted by the owner on 14 December 2026. The pull request that added it (Quorfee/Quorfee#215) was merged, and the owner confirmed acceptance.
- **Feature / Task:** M0-02 / M0-02.T3 (Quorfee/Quorfee#87)
- **Implements:** [M0-02.R1](../backlog/features/M0-02.md#m0-02r1-every-core-choice-is-an-owner-accepted-decision-with-options), [M0-02.R4](../backlog/features/M0-02.md#m0-02r4-the-layout-keeps-core-adapters-and-roles-apart)
- **Drafted by:** an AI agent session, acting for the architect role (`guard-contracts`)
- **Gate:** owner (needs owner approval: yes)
- **Layer:** Quorfee project
- **Related:** [docs/ARCHITECTURE.md](../docs/ARCHITECTURE.md) section 3 (the areas as first proposed), [ADR 0001](0001-core-and-cli-language.md) (containment rules), [ADR 0009](0009-suite-and-app-repository-layouts.md) (the suite layout, which Quorfee's governance files follow), [LAYERS.md](../LAYERS.md)

> This is the layout of **Quorfee's own source**: the framework's code, contracts and defaults. A suite repository and an app repository have their own layouts ([ADR 0009](0009-suite-and-app-repository-layouts.md)). Quorfee's repository is both: its source follows this record, and its governance files follow ADR 0009 (M0-03.R4).

## Context

- M0-02.R4: at least `contracts/`, `core/`, `adapters/`, `roles/`, `skills/` and `samples/`, with a dependency rule between them, capability binding for adapters and responsibility binding for roles.
- M0-03.R1 enforces the rule in CI. A change fails when a path or reference breaks it.
- [docs/ARCHITECTURE.md](../docs/ARCHITECTURE.md) section 3 drew the six areas and their rule. This record confirms them and adds the areas the bundle and the tests need.

## Options

| Option | For | Against |
|---|---|---|
| **A. One repository, with top-level areas per layer and a checked dependency rule** *(recommended)* | One history, one place to look, as Quorfee recommends to everyone ([SUITE_REPOSITORY.md](../SUITE_REPOSITORY.md)). A change that touches a contract and its users is one reviewable change. The rule is checked by path and reference, so it needs no build system's help. | Discipline is enforced by a check, not by separate access. |
| **B. One repository per area** (contracts, core, each adapter, roles, skills) | Boundaries enforced by separation; each area versioned on its own. | Many repositories to keep in step before anything exists. A contract change becomes several coordinated changes. Too early. |
| **C. Areas organised by the core's build system** (for example one solution with projects for everything) | Familiar to .NET developers. | Puts adapters, roles and contracts inside the core's language's tooling, which [LAYERS.md](../LAYERS.md) and ADR 0001 forbid. |

**Recommendation: A.** A reference adapter can still move to its own repository later, through a Change, because it already depends on nothing but `contracts/`.

## The layout

| Area | Holds | Written in |
|---|---|---|
| `contracts/` | Every contract: JSON Schemas and their documents ([ADR 0004](0004-document-formats.md)). `requirements/`, `profile/`, `role/`, `responsibilities/` (the default catalogue, as data: [ADR 0005](0005-roles-and-responsibilities-format.md)), `skill/`, `workflow/`, `rule/`, `change/`, `decision/`, `memory/`, `bundle/`, `adapter/` (manifest and protocol: [ADR 0003](0003-adapter-mechanism.md)), `capabilities/<capability>/`, `cli/`, `tool-server/` | Schemas and Markdown |
| `core/` | The engine, CLI and tool server, with their unit tests | .NET ([ADR 0001](0001-core-and-cli-language.md)) |
| `adapters/` | Reference adapters, one folder each: `adapters/<capability>/<adapter-name>/`, each with its own tests. Instruction packs for AI tools (M1-03) are adapters too, under `adapters/ai-tool/`, and so are not in the bundle (M1-01.R3; M1-01's description no longer lists agent instruction files, to match) | Any language, each adapter its own |
| `roles/` | Default role manifests | Markdown |
| `skills/` | Default skill packs (process skills only; technology skills ship with their adapters) | Markdown |
| `workflows/` | Default workflow patterns (M3-03) | Markdown |
| `templates/` | Templates the bundle installs, such as an empty profile or a Change record | Markdown |
| `samples/` | Sample domains as test data: `golf-society/`, `business-analysis/`, and test profiles under `profiles/` (reference profiles A and B, exception E3) | Markdown |
| `conformance/` | Black-box tests of the CLI and tool server, driven only through their contracts ([ADR 0001](0001-core-and-cli-language.md), rule 5) | Language-neutral fixtures, with a runner outside `core/` |
| `scripts/` | Tooling for Quorfee's own repository (for example the backlog loader) | Any |
| `spikes/` | Throwaway experiments, kept for their findings | Any |
| `docs/` | Documentation for people: glossary, architecture, guides | Markdown |

The **bundle** (M1-01) is built from `contracts/`, `roles/`, `skills/`, `workflows/` and `templates/`, and nothing else. It never includes `core/`, `adapters/`, `samples/` or `conformance/` (M1-01.R3).

## The dependency rule

"Depends on" means: names a path in, references, imports, includes or builds from. **Test input** means a test reads files from another area as data, without referencing its code or shipping it; it is allowed only where the table says so.

| Area | May depend on | Must never depend on |
|---|---|---|
| `contracts/` | nothing | anything else |
| `core/` | `contracts/`; its tests may read `samples/` as test input | `adapters/`, `roles/`, `skills/`, `workflows/`, `templates/`; never ships anything from `samples/` |
| `adapters/` | `contracts/`; each adapter only on itself; its tests may read `samples/` as test input | `core/`, any other adapter, `roles/`, `skills/`, `workflows/`; never ships anything from `samples/` |
| `roles/` | `contracts/`, `skills/` (by id) | `core/`, `adapters/`, `samples/` |
| `skills/` | `contracts/` | `core/`, `adapters/`, `roles/`, `samples/` |
| `workflows/` | `contracts/`, responsibilities by id | `core/`, `adapters/`, role ids, `samples/` |
| `templates/` | `contracts/` | `core/`, `adapters/`, `samples/` |
| `samples/` | `contracts/`. The test profiles in `samples/profiles/` name adapter ids and their pinned versions, as data | Any code in `core/` or `adapters/`. Nothing depends on `samples/` except as test input |
| `conformance/` | `contracts/`, `samples/` as test input, and the built CLI as a black box | `core/`'s source, `adapters/` |
| `scripts/`, `spikes/`, `docs/` | anything, to read | nothing may depend on them |

Two bindings keep the rule true at run time, not just in the source:

- **Capability binding.** The core finds adapters only through the capability bindings in a profile, and talks to them only through the adapter protocol. No adapter id appears in `core/` (M4-03.V1's lint, and M0-03's check).
- **Responsibility binding.** Gates, workflows and tool permissions name responsibility ids, never role ids. No role id appears in `workflows/` (M3-03.V2's lint) or in `core/` (M0-03's check).

Also checked: no sample-domain term appears in `core/`, `contracts/`, `roles/`, `skills/`, `workflows/` or `templates/` (illustrations in documentation are allowed: examples illustrate); and no .NET project, type or package appears outside `core/` except in an adapter that is itself written in .NET, or as a pinned version named as data in `samples/profiles/`.

This has the same intent as [docs/ARCHITECTURE.md](../docs/ARCHITECTURE.md) section 3: samples are test input to the areas they test, and nothing depends on them otherwise.

## Consequences

- **M0-03.T1** creates the empty areas with a short README in each, and the dependency-rule check, which fails CI and names the breach (M0-03.V1).
- **[docs/ARCHITECTURE.md](../docs/ARCHITECTURE.md) section 3** is updated to match this record once it is accepted: it adds `workflows/`, `templates/`, `conformance/` and the support areas, and redraws the samples arrows and table wording to match the rule above (tests may read samples; nothing references them). That is a documentation update, not a change of direction.
- **The glossary** adds, once ADRs 0001 to 0011 are accepted: requirements model, the `host` route, facts (rules), the neutral history format and `inherited.json`, and confirms its entries marked "Provisional until M0-02".
- **Quorfee's governance files** (its Vision, ideas, backlog, change records and decision records) stay where they are, which is where [ADR 0009](0009-suite-and-app-repository-layouts.md) puts a suite's. Nothing in this layout moves to make room for them (M0-03.V3).
