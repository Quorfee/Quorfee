# Tasks: load staging

Input for `scripts/backlog/load_github.py` (Change 0004). Once the load is done,
GitHub holds the Tasks and this file is deleted, so there is only ever one copy.
Each `##` is a Feature (its spec is in `features/`) and each `###` is one of its Tasks.

## M0-01: Write glossary and architecture overview

### M0-01.T1: Write `docs/GLOSSARY.md`
- **Owning role:** architect
- **Responsibility:** guard-contracts
- **Area:** docs
- **Implements:** M0-01.R1

**Done when**
- [ ] `docs/GLOSSARY.md` exists and `README.md`, `IDEAS.md` and `ISSUES.md` link to it. The Vision documents are not changed (owner decision, 14 December 2026).

### M0-01.T2: Write `docs/ARCHITECTURE.md` with a Mermaid diagram
- **Owning role:** architect
- **Responsibility:** guard-contracts
- **Area:** docs
- **Implements:** M0-01.R2, M0-01.R3

**Done when**
- [ ] `docs/ARCHITECTURE.md` exists with the diagram.
- [ ] Suggested changes to `LIFECYCLE.md` or `OPERATIONAL.md` are listed for the owner, not made.

## M0-02: Architecture decision records for core technology choices

### M0-02.T1: ADR – Quorfee's own core and CLI implementation language
- **Owning role:** architect
- **Responsibility:** guard-contracts
- **Area:** docs
- **Needs owner approval:** Yes
- **Implements:** M0-02.R1, M0-02.R3

Decided: .NET. Record the reasoning and the distribution approach (for example self-contained binaries per OS and a NuGet tool package), explicitly separate from any app technology, and show how .NET stays inside the core.

### M0-02.T2: ADRs – requirements and model language, and adapter mechanism
- **Owning role:** architect
- **Responsibility:** guard-contracts
- **Area:** docs
- **Needs owner approval:** Yes
- **Implements:** M0-02.R1, M0-02.R2, M0-02.R3

The technology-free requirements and model language; the adapter mechanism (how an adapter consumes requirements and produces code, schema, migrations and deployment; how adapters are versioned and swapped; the out-of-process protocol). Use the M0-05 recommendations.

### M0-02.T3: ADRs – formats, rules, AI provider abstraction and monorepo layout
- **Owning role:** architect
- **Responsibility:** guard-contracts
- **Area:** docs
- **Needs owner approval:** Yes
- **Implements:** M0-02.R1, M0-02.R4, M0-02.R5

Format of profiles, roles, responsibilities, skills, workflows, change records and issues: Markdown for documents people read and write, with a declared structure (for example front matter or field lines) and a schema for every part a machine checks; YAML/JSON plus schema where only machines read. Rules expression (policy-as-code); AI provider abstraction; Quorfee's monorepo layout (M0-02.R4); suite and app repository layouts, inheritance and the repository capability contract (M0-02.R5).

### M0-02.T4: ADR – the two reference technology profiles
- **Owning role:** architect
- **Responsibility:** recommend-adapters
- **Area:** docs
- **Needs owner approval:** Yes
- **Implements:** M0-02.R1

A: .NET and B: TypeScript/React, with their exact frameworks, data access and storage (proposed: A uses ASP.NET Core, Entity Framework Core, a relational database and Blazor; B uses Node.js, React and file-based storage; file-based storage for B is confirmed by the owner).

## M0-03: Repository scaffolding, CI and contribution rules

### M0-03.T1: Scaffold the layout and the dependency-rule check
- **Owning role:** release-engineer
- **Responsibility:** maintain-pipeline
- **Area:** scripts
- **Implements:** M0-03.R1, M0-03.R4

Add the empty layout confirmed by M0-02, with Quorfee's own governance files laid out as a suite repository, and a CI script that checks paths and references against the dependency table.

### M0-03.T2: Add CI workflows and lint, format and test tooling
- **Owning role:** release-engineer
- **Responsibility:** maintain-pipeline
- **Area:** .github
- **Implements:** M0-03.R2

GitHub Actions for build, test, secret scan, dependency scan and CodeQL.

### M0-03.T3: Add contribution rules and templates
- **Owning role:** release-engineer
- **Responsibility:** maintain-pipeline
- **Area:** .github
- **Implements:** M0-03.R3

`CONTRIBUTING.md`, issue templates for Feature, Requirement, Task and Test, the PR template, `AGENTS.md` and `.github/copilot-instructions.md`.

## M0-04: Licence, embedding model and data-privacy decision

### M0-04.T1: Write the licensing ADR
- **Owning role:** project-manager
- **Responsibility:** plan-work
- **Area:** docs
- **Needs owner approval:** Yes
- **Implements:** M0-04.R1, M0-04.R2, M0-04.R3

Map each of the five points to how it is delivered, comparing at least:
- (a) **Apache 2.0** for everything: free and commercial forks allowed; a NOTICE file every fork must keep (point 2); patent grant; no warranty or liability (point 5). Contributions back are voluntary.
- (b) **MPL 2.0** for the framework, with **Apache 2.0** for anything embedded in generated apps. Changes to Quorfee's own files must stay open (point 1), but the framework can be combined with closed code, so commercial forks and closed apps are fine.
- (c) **AGPL v3** for the framework, with a permissive licence for anything embedded in generated apps.

Also cover how framework and runtime code are kept apart in the repository so each carries the right licence.

### M0-04.T2: Draft NOTICE, TRADEMARKS.md, contribution terms and a funding file
- **Owning role:** project-manager
- **Responsibility:** plan-work
- **Area:** root
- **Needs owner approval:** Yes
- **Implements:** M0-04.R4

Prepared for the chosen option.

### M0-04.T3: Draft the replacement licence files as a pull request
- **Owning role:** project-manager
- **Responsibility:** plan-work
- **Area:** root
- **Needs owner approval:** Yes
- **Implements:** M0-04.R1

A draft `LICENSE.md` (MPL 2.0) and an Apache 2.0 licence file for the runtime folder, as a pull request for owner approval. Not merged until the ADR is accepted.

### M0-04.T4: Write `docs/PRIVACY.md`
- **Owning role:** privacy-compliance-officer
- **Responsibility:** assess-privacy
- **Area:** docs
- **Needs owner approval:** Yes
- **Implements:** M0-04.R5

## M0-05: Feasibility spike – one set of requirements, two stacks

### M0-05.T1: Write the requirements slice, domain acceptance tests and two stack briefs
- **Owning role:** business-analyst
- **Responsibility:** capture-requirements
- **Area:** spikes
- **Implements:** M0-05.R1

1. **Requirements slice.** By hand, write a small slice of the business analysis sample as technology-free requirements: Actors, Processes and Requirements; at least one many-to-many relationship (a process involves actors); at least one validation rule; a discussion thread and change history on a Requirement; a list screen and an edit screen described in user terms; one technology-free non-functional need (for example "two people can edit different items at the same time"). Use a simple, ad hoc format. The real language is designed later, in M0-02 and M4-01.
2. **Acceptance tests in domain terms.** Given / when / then style, with nothing specific to either stack.
3. **Two stack briefs**, each a short page: profile A, .NET (ASP.NET Core, Entity Framework Core, SQLite, Blazor), and profile B, TypeScript (Node.js, React, JSON files on disk). The briefs say how to build. They must not add or change any requirement.

### M0-05.T2: Generate both apps and a thin test adapter per stack
- **Owning role:** application-developer
- **Responsibility:** build-app
- **Area:** spikes
- **Implements:** M0-05.R1, M0-05.R2

4. **Generate both apps** with an AI agent, from the requirements plus one brief, with no other guidance. Record every human intervention needed.
5. Write a thin test adapter per stack so the domain tests drive each app's API or UI.
6. **Change scenario.** Add a field and tighten a validation rule in the requirements only. Regenerate both apps and carry existing data across.

### M0-05.T3: Write the spike report
- **Owning role:** architect
- **Responsibility:** recommend-adapters
- **Area:** spikes
- **Needs owner approval:** Yes
- **Implements:** M0-05.R3

`spikes/feasibility/REPORT.md`, covering everything in M0-05.R3, using the results of M0-05.V1 to V3.

## M1-01: Define the Quorfee "stack bundle" format

### M1-01.T1: Write the bundle spec and schema
- **Owning role:** architect
- **Responsibility:** guard-contracts
- **Area:** contracts
- **Implements:** M1-01.R1, M1-01.R3

### M1-01.T2: Implement bundle install, upgrade and rollback in the core
- **Owning role:** application-developer
- **Responsibility:** build-app
- **Area:** core
- **Implements:** M1-01.R2

## M1-02: Command line tool `quorfee` (init, status, upgrade)

### M1-02.T1: Implement the `quorfee` CLI commands
- **Owning role:** application-developer
- **Responsibility:** build-app
- **Area:** core
- **Implements:** M1-02.R1, M1-02.R2

### M1-02.T2: Build self-contained binaries per OS in CI
- **Owning role:** release-engineer
- **Responsibility:** maintain-pipeline
- **Area:** .github
- **Implements:** M1-02.R1

## M1-03: AI-platform adapters (instruction packs)

### M1-03.T1: Write the single-source instruction pack and two platform adapters
- **Owning role:** application-developer
- **Responsibility:** build-app
- **Area:** adapters
- **Implements:** M1-03.R1, M1-03.R2, M1-03.R3

## M1-04: Chat tool server (bot interface)

### M1-04.T1: Implement the tool server, chat endpoint and authorisation hook
- **Owning role:** application-developer
- **Responsibility:** build-app
- **Area:** core
- **Implements:** M1-04.R1, M1-04.R2

## M1-05: Quick-start documentation and demo script

### M1-05.T1: Write `docs/QUICKSTART.md` and the demo script
- **Owning role:** support-technician
- **Responsibility:** support-users
- **Area:** docs
- **Implements:** M1-05.R1

## M2-01: Setup interview engine

### M2-01.T1: Define the interview flow schema and the default flow
- **Owning role:** architect
- **Responsibility:** guard-contracts
- **Area:** contracts
- **Implements:** M2-01.R1, M2-01.R2

### M2-01.T2: Implement the interview engine and wire it to `quorfee init`
- **Owning role:** application-developer
- **Responsibility:** build-app
- **Area:** core
- **Implements:** M2-01.R1, M2-01.R3

## M2-02: Profile schema and storage

### M2-02.T1: Write the profile schema and its migrations
- **Owning role:** architect
- **Responsibility:** guard-contracts
- **Area:** contracts
- **Implements:** M2-02.R1, M2-02.R3

### M2-02.T2: Implement profile storage, validation, plain-English diff and change hooks
- **Owning role:** application-developer
- **Responsibility:** build-app
- **Area:** core
- **Implements:** M2-02.R1, M2-02.R2

## M2-03: Document ingestion for rules and requirements

### M2-03.T1: Implement document ingestion and rule extraction
- **Owning role:** application-developer
- **Responsibility:** build-app
- **Area:** core
- **Implements:** M2-03.R1, M2-03.R2, M2-03.R3

## M2-04: Machine-checkable rules engine

### M2-04.T1: Implement the rules representation and `quorfee check`
- **Owning role:** application-developer
- **Responsibility:** build-app
- **Area:** core
- **Implements:** M2-04.R1, M2-04.R3

### M2-04.T2: Write the technology-free rule and the open-standards list
- **Owning role:** business-analyst
- **Responsibility:** keep-requirements-technology-free
- **Area:** contracts
- **Implements:** M2-04.R2

## M2-05: Theme definition from branding

### M2-05.T1: Write the token schema and the branding-to-tokens step
- **Owning role:** ux-designer
- **Responsibility:** design-user-experience
- **Area:** contracts
- **Implements:** M2-05.R1

## M2-06: Minimal change record and decision log

### M2-06.T1: Write the Change, decision log and app memory schemas
- **Owning role:** architect
- **Responsibility:** guard-contracts
- **Area:** contracts
- **Implements:** M2-06.R1, M2-06.R3

### M2-06.T2: Implement the change record and tamper-evident log, with CLI and chat queries
- **Owning role:** application-developer
- **Responsibility:** build-app
- **Area:** core
- **Implements:** M2-06.R1, M2-06.R2

## M2-07: Suite repository and app inheritance

### M2-07.T1: Write the repository capability and inheritance schemas
- **Owning role:** architect
- **Responsibility:** guard-contracts
- **Area:** contracts
- **Implements:** M2-07.R1, M2-07.R3

### M2-07.T2: Implement provisioning, inheritance, update offers and checks in the core
- **Owning role:** application-developer
- **Responsibility:** build-app
- **Area:** core
- **Implements:** M2-07.R2, M2-07.R3, M2-07.R4, M2-07.R5

### M2-07.T3: Write the reference repository adapter, wrapping a distributed version control system
- **Owning role:** application-developer
- **Responsibility:** build-app
- **Area:** adapters
- **Implements:** M2-07.R1, M2-07.R2

Wraps existing tooling (proposed: git). It is a proof, not a default. It runs out of process, like every adapter.

## M2-08: Starting points: the starter repository and pinned technology

### M2-08.T1: Write the starter specification and the pin schema
- **Owning role:** architect
- **Responsibility:** guard-contracts
- **Area:** contracts
- **Needs owner approval:** Yes
- **Implements:** M2-08.R1, M2-08.R3

Includes the owner's choice on where an app's libraries come from at build time (see the informer in Change 0002).

### M2-08.T2: Generate and publish the starter with each bundle release
- **Owning role:** release-engineer
- **Responsibility:** maintain-pipeline
- **Area:** .github
- **Implements:** M2-08.R1, M2-08.R2

### M2-08.T3: Implement pin recording, inheritance and status in the core
- **Owning role:** application-developer
- **Responsibility:** build-app
- **Area:** core
- **Implements:** M2-08.R3

### M2-08.T4: Declare starter forms in the reference repository adapter
- **Owning role:** application-developer
- **Responsibility:** build-app
- **Area:** adapters
- **Implements:** M2-08.R2

Offers at least the offline form. A hosting service's template feature, if offered, is an addition.

## M3-01: Role definition model and registry

### M3-01.T1: Write the role manifest and responsibility catalogue contracts
- **Owning role:** architect
- **Responsibility:** guard-contracts
- **Area:** contracts
- **Implements:** M3-01.R1, M3-01.R2

Formats as confirmed in the M0-02 roles ADR.

### M3-01.T2: Write the default responsibility catalogue
- **Owning role:** architect
- **Responsibility:** guard-contracts
- **Area:** contracts
- **Implements:** M3-01.R1

The default responsibility catalogue in `contracts/responsibilities/`, covering every responsibility id used in this backlog and its incompatible pairs (at least testing against building).

### M3-01.T4: Write the default role manifests
- **Owning role:** architect
- **Responsibility:** guard-contracts
- **Area:** roles
- **Implements:** M3-01.R1

One `roles/<role-id>/role.yaml` per default role listed in the Feature, holding the responsibilities this backlog gives it, all taken from the catalogue written in M3-01.T2.

### M3-01.T3: Implement the role registry, profile mapping, separation-of-duties checks and authorisation
- **Owning role:** application-developer
- **Responsibility:** build-app
- **Area:** core
- **Implements:** M3-01.R2, M3-01.R3, M3-01.R4

## M3-02: Skill packs

### M3-02.T1: Write the skill manifest contract and the initial packs
- **Owning role:** architect
- **Responsibility:** guard-contracts
- **Area:** skills
- **Implements:** M3-02.R1, M3-02.R2

### M3-02.T2: Implement skill loading by profile and by step
- **Owning role:** application-developer
- **Responsibility:** build-app
- **Area:** core
- **Implements:** M3-02.R1, M3-02.R2

## M3-03: Workflow and gate engine for the development process

### M3-03.T1: Write the workflow contract and the corporate and lightweight patterns
- **Owning role:** architect
- **Responsibility:** guard-contracts
- **Area:** contracts
- **Implements:** M3-03.R1, M3-03.R2

### M3-03.T2: Implement the workflow and gate engine
- **Owning role:** application-developer
- **Responsibility:** build-app
- **Area:** core
- **Implements:** M3-03.R1, M3-03.R2, M3-03.R3

## M3-04: AI provider abstraction

### M3-04.T1: Write the AI provider capability contract and two provider adapters plus a mock
- **Owning role:** application-developer
- **Responsibility:** build-app
- **Area:** adapters
- **Implements:** M3-04.R1, M3-04.R2, M3-04.R3

## M3-05: Role challenge mechanism

### M3-05.T1: Implement structured challenges in the workflow engine
- **Owning role:** application-developer
- **Responsibility:** build-app
- **Area:** core
- **Implements:** M3-05.R1

## M3-06: Human responsibility mapping

### M3-06.T1: Implement the responsibility register and its queries
- **Owning role:** application-developer
- **Responsibility:** build-app
- **Area:** core
- **Implements:** M3-06.R1

## M3-07: Architect role, ethics and strategy guidance

### M3-07.T1: Add the architecture approval gate and the guidance documents
- **Owning role:** architect
- **Responsibility:** approve-app-design
- **Area:** contracts
- **Implements:** M3-07.R1, M3-07.R2

## M3-08: Cost tracking and budgets

### M3-08.T1: Implement cost measurement, budgets, estimates and reports
- **Owning role:** application-developer
- **Responsibility:** build-app
- **Area:** core
- **Implements:** M3-08.R1, M3-08.R2

### M3-08.T2: Implement progress reporting from the workflow engine
- **Owning role:** project-manager
- **Responsibility:** report-progress
- **Area:** core
- **Implements:** M3-08.R3

## M3-09: Informers and informed choice

### M3-09.T1: Write the informer notice contract
- **Owning role:** architect
- **Responsibility:** guard-contracts
- **Area:** contracts
- **Implements:** M3-09.R1, M3-09.R3

### M3-09.T2: Implement informer routing, waiting, recording and queries
- **Owning role:** application-developer
- **Responsibility:** build-app
- **Area:** core
- **Implements:** M3-09.R1, M3-09.R2, M3-09.R3, M3-09.R4

## M3-10: Changes are proposed, gated and applied in the repository

### M3-10.T1: Write the proposal and review adapter contracts
- **Owning role:** architect
- **Responsibility:** guard-contracts
- **Area:** contracts
- **Implements:** M3-10.R1, M3-10.R2

### M3-10.T2: Implement proposing, gating, applying and the check in the core
- **Owning role:** application-developer
- **Responsibility:** build-app
- **Area:** core
- **Implements:** M3-10.R1, M3-10.R2

### M3-10.T3: Write the reference review adapter
- **Owning role:** application-developer
- **Responsibility:** build-app
- **Area:** adapters
- **Implements:** M3-10.R2

Wraps a hosting service's review features (proposed: pull requests on the hosting service Quorfee's own suite uses). It is a proof, not a default. It runs out of process, like every adapter.

## M4-01: Technology-free requirements and data model language

### M4-01.T1: Write the requirements and model language contract
- **Owning role:** business-analyst
- **Responsibility:** capture-requirements
- **Area:** contracts
- **Implements:** M4-01.R1, M4-01.R2, M4-01.R4

`contracts/requirements/`, as decided in the M0-02 requirements-language ADR, with a justification for each construct.

### M4-01.T2: Validate requirements files in the core
- **Owning role:** application-developer
- **Responsibility:** build-app
- **Area:** core
- **Implements:** M4-01.R3

## M4-07: Sample domain requirement sets

### M4-07.T1: Write the golf society requirement set
- **Owning role:** business-analyst
- **Responsibility:** capture-requirements
- **Area:** samples
- **Implements:** M4-07.R1

### M4-07.T2: Write the business analysis requirement set
- **Owning role:** business-analyst
- **Responsibility:** capture-requirements
- **Area:** samples
- **Implements:** M4-07.R1, M4-07.R2

### M4-07.T3: Write the domain-language acceptance tests for both sets
- **Owning role:** tester
- **Responsibility:** derive-tests
- **Area:** samples
- **Implements:** M4-07.R1

## M4-08: Ready to build: when a suite is set up and an app is defined

### M4-08.T1: Add readiness to the workflow contract and the shipped patterns
- **Owning role:** project-manager
- **Responsibility:** plan-work
- **Area:** contracts
- **Implements:** M4-08.R1, M4-08.R2

### M4-08.T2: Implement readiness checks in the core and `quorfee status`
- **Owning role:** application-developer
- **Responsibility:** build-app
- **Area:** core
- **Implements:** M4-08.R1, M4-08.R2, M4-08.R3

## M5-01: Requirements drafting (chat, document, or by example)

### M5-01.T1: Implement requirements drafting in the Business Analyst role and skills
- **Owning role:** business-analyst
- **Responsibility:** capture-requirements
- **Area:** roles
- **Implements:** M5-01.R1, M5-01.R2, M5-01.R3

### M5-01.T2: Implement process modelling in the Business Analyst role, switched by the workflow pattern
- **Owning role:** business-analyst
- **Responsibility:** model-processes
- **Area:** roles
- **Implements:** M5-01.R4

## M4-02: Versioned migrations

### M4-02.T1: Implement domain-level model diff in the core
- **Owning role:** application-developer
- **Responsibility:** build-app
- **Area:** core
- **Implements:** M4-02.R1

### M4-02.T2: Implement migrations, dry-run, rollback and adapter-to-adapter transfer in both storage adapters
- **Owning role:** database-developer
- **Responsibility:** build-database
- **Area:** adapters
- **Implements:** M4-02.R1, M4-02.R2

## M4-03: Adapter interface and the two reference profiles' storage adapters

### M4-03.T1: Write the adapter manifest, protocol and capability catalogue contracts
- **Owning role:** architect
- **Responsibility:** guard-contracts
- **Area:** contracts
- **Implements:** M4-03.R1, M4-03.R4, M4-03.R5

The starting capabilities from `ADAPTERS.md`, without game engine (deferred to the games stream).

### M4-03.T2: Implement capability resolution and the out-of-process adapter protocol in the core
- **Owning role:** application-developer
- **Responsibility:** build-app
- **Area:** core
- **Implements:** M4-03.R1, M4-03.R4

### M4-03.T3: Build the reference storage adapters for profiles A and B
- **Owning role:** database-developer
- **Responsibility:** build-database
- **Area:** adapters
- **Implements:** M4-03.R1, M4-03.R2, M4-03.R4, M4-03.R5

### M4-03.T4: Write the adapter authoring guide
- **Owning role:** architect
- **Responsibility:** guard-contracts
- **Area:** docs
- **Implements:** M4-03.R3

## M4-04: Security layer – authentication, authorisation, audit

### M4-04.T1: Write the neutral security requirements constructs and identity capability contract
- **Owning role:** architect
- **Responsibility:** guard-contracts
- **Area:** contracts
- **Implements:** M4-04.R1

### M4-04.T2: Build authorisation, audit and data-security support, and the reference identity adapters
- **Owning role:** application-developer
- **Responsibility:** build-app
- **Area:** adapters
- **Implements:** M4-04.R1, M4-04.R2

### M4-04.T3: Write the threat model
- **Owning role:** security-officer
- **Responsibility:** review-security
- **Area:** docs
- **Implements:** M4-04.R3

## M4-05: Standard workflow steps for applications

### M4-05.T1: Add workflow primitives to the requirements language and adapters
- **Owning role:** application-developer
- **Responsibility:** build-app
- **Area:** contracts
- **Implements:** M4-05.R1

## M4-06: Themed UI component set and tokens

### M4-06.T1: Write the technology-free UI definition contract
- **Owning role:** ux-designer
- **Responsibility:** design-user-experience
- **Area:** contracts
- **Implements:** M4-06.R1, M4-06.R3

### M4-06.T2: Build the first UI adapter from the owner's profile
- **Owning role:** application-developer
- **Responsibility:** build-app
- **Area:** adapters
- **Implements:** M4-06.R1, M4-06.R2

## M5-02: Plan-and-build orchestration

### M5-02.T1: Implement plan-and-build orchestration through the workflow engine
- **Owning role:** application-developer
- **Responsibility:** build-app
- **Area:** core
- **Implements:** M5-02.R1, M5-02.R2, M5-02.R3, M5-02.R4, M5-02.R5

## M5-03: Security review gate

### M5-03.T1: Implement the security review step and gate
- **Owning role:** security-officer
- **Responsibility:** review-security
- **Area:** roles
- **Implements:** M5-03.R1

## M5-04: Test generation and verification

### M5-04.T1: Implement test derivation, execution and the coverage report
- **Owning role:** tester
- **Responsibility:** derive-tests
- **Area:** roles
- **Implements:** M5-04.R1

### M5-04.T2: Implement the structural release comparison
- **Owning role:** tester
- **Responsibility:** compare-with-release
- **Area:** core
- **Implements:** M5-04.R2

## M5-05: End-to-end demo and report

### M5-05.T1: Write the end-to-end test, demo script and cost report
- **Owning role:** release-engineer
- **Responsibility:** maintain-pipeline
- **Area:** .github
- **Implements:** M5-05.R1

## M5-06: Deploy generated apps to owner-chosen hosting, with a generated pipeline

### M5-06.T1: Build the hosting capability, one hosting adapter plus local run, and the pipeline generator
- **Owning role:** release-engineer
- **Responsibility:** maintain-pipeline
- **Area:** adapters
- **Implements:** M5-06.R1, M5-06.R2, M5-06.R3

## M5-07: Browser-based way in for non-developers

### M5-07.T1: Build the browser front end over the tool server
- **Owning role:** ux-designer
- **Responsibility:** design-user-experience
- **Area:** core
- **Implements:** M5-07.R1, M5-07.R2, M5-07.R3

## M5-08: Individual path check

### M5-08.T1: Run the individual path and write up the gaps
- **Owning role:** tester
- **Responsibility:** verify-app
- **Area:** docs
- **Needs owner approval:** Yes
- **Implements:** M5-08.R1, M5-08.R2

## M5-09: Technology swap proof

### M5-09.T1: Automate the swap proof in CI
- **Owning role:** release-engineer
- **Responsibility:** maintain-pipeline
- **Area:** .github
- **Implements:** M5-09.R1, M5-09.R2

## M5-10: Product acceptance gate

### M5-10.T1: Add app goals to the requirements contract and the acceptance gate to both workflow patterns
- **Owning role:** architect
- **Responsibility:** guard-contracts
- **Area:** contracts
- **Implements:** M5-10.R1, M5-10.R2, M5-10.R3

### M5-10.T2: Implement goal tracing and the acceptance evidence pack
- **Owning role:** application-developer
- **Responsibility:** build-app
- **Area:** core
- **Implements:** M5-10.R1, M5-10.R2

## M5-11: Privacy and compliance review gate

### M5-11.T1: Add the privacy inventory to the requirements contract and the gate to both workflow patterns
- **Owning role:** architect
- **Responsibility:** guard-contracts
- **Area:** contracts
- **Implements:** M5-11.R1, M5-11.R3

### M5-11.T2: Implement the privacy assessment and compliance checks in the Privacy and Compliance Officer role
- **Owning role:** privacy-compliance-officer
- **Responsibility:** assess-privacy
- **Area:** roles
- **Implements:** M5-11.R1, M5-11.R2, M5-11.R3

## M6-01: Form-factor abstraction

### M6-01.T1: Write the target definitions and adaptation rules
- **Owning role:** architect
- **Responsibility:** guard-contracts
- **Area:** contracts
- **Implements:** M6-01.R1

## M6-02: Cross-framework UI generation

### M6-02.T1: Build further UI adapters against the UI definition
- **Owning role:** application-developer
- **Responsibility:** build-app
- **Area:** adapters
- **Implements:** M6-02.R1, M6-02.R2

## M6-03: Windows and Linux desktop packaging

### M6-03.T1: Build the Windows and Linux packaging adapters
- **Owning role:** release-engineer
- **Responsibility:** deploy-app
- **Area:** adapters
- **Implements:** M6-03.R1

## M6-04: Android packaging

### M6-04.T1: Build the Android packaging adapter
- **Owning role:** release-engineer
- **Responsibility:** deploy-app
- **Area:** adapters
- **Implements:** M6-04.R1

## M6-05: Progressive web app output

### M6-05.T1: Build PWA output
- **Owning role:** application-developer
- **Responsibility:** build-app
- **Area:** adapters
- **Implements:** M6-05.R1

## M6-06: iOS and macOS packaging

### M6-06.T1: Build the iOS and macOS packaging adapters and document the owner's prerequisites
- **Owning role:** release-engineer
- **Responsibility:** deploy-app
- **Area:** adapters
- **Implements:** M6-06.R1

## M7-01: Change record and approval model

### M7-01.T1: Extend the Change contract and implement the app and suite gates
- **Owning role:** application-developer
- **Responsibility:** build-app
- **Area:** core
- **Implements:** M7-01.R1, M7-01.R2, M7-01.R3

## M7-02: Issue-driven change pipeline

### M7-02.T1: Implement the issue-driven change pipeline
- **Owning role:** application-developer
- **Responsibility:** build-app
- **Area:** core
- **Implements:** M7-02.R1, M7-02.R2, M7-02.R3

## M7-03: Zero-code draft editing

### M7-03.T1: Implement draft editing on top of the preview
- **Owning role:** ux-designer
- **Responsibility:** design-user-experience
- **Area:** core
- **Implements:** M7-03.R1

## M7-04: Code-assisted editing and PR review

### M7-04.T1: Implement PR review, requirement back-translation and module ownership
- **Owning role:** application-developer
- **Responsibility:** build-app
- **Area:** core
- **Implements:** M7-04.R1, M7-04.R2

### M7-04.T2: Propose a draft of Example 6
- **Owning role:** business-analyst
- **Responsibility:** capture-requirements
- **Area:** root
- **Needs owner approval:** Yes
- **Implements:** M7-04.R2

Example 6 is currently "to be documented". Draft it for the owner to approve or rewrite, raised as a change, not merged directly.

## M7-05: Security challenge of changes and breach recording

### M7-05.T1: Add security review to every change and the per-release audit report
- **Owning role:** security-officer
- **Responsibility:** review-security
- **Area:** core
- **Implements:** M7-05.R1

## M8-01: Portal shell and shared master data

### M8-01.T1: Build the portal shell and shared master data
- **Owning role:** application-developer
- **Responsibility:** build-app
- **Area:** core
- **Implements:** M8-01.R1

## M8-02: Standalone app from a suite app

### M8-02.T1: Build the standalone option with offline sync
- **Owning role:** application-developer
- **Responsibility:** build-app
- **Area:** adapters
- **Implements:** M8-02.R1

## M8-03: Marketplace publication

### M8-03.T1: Build the first store publication adapter and the publication gate
- **Owning role:** release-engineer
- **Responsibility:** deploy-app
- **Area:** adapters
- **Implements:** M8-03.R1

## M8-04: Data exploitation and reporting

### M8-04.T1: Build reporting and AI exploration over the security layer
- **Owning role:** data-analyst
- **Responsibility:** build-reports
- **Area:** adapters
- **Implements:** M8-04.R1, M8-04.R2

### M8-04.T2: Add measure definitions to the requirements language
- **Owning role:** data-analyst
- **Responsibility:** define-measures
- **Area:** contracts
- **Implements:** M8-04.R3

This is a framework construct for any app's measures. The business analysis sample's own "measures and metrics" are app data in that sample, and are only test data for it.

## M9-01: In-app change request capture

### M9-01.T1: Build the in-app change request widget
- **Owning role:** application-developer
- **Responsibility:** build-app
- **Area:** adapters
- **Implements:** M9-01.R1, M9-01.R2

## M9-02: Usage telemetry (opt-in)

### M9-02.T1: Build opt-in usage telemetry
- **Owning role:** application-developer
- **Responsibility:** build-app
- **Area:** adapters
- **Implements:** M9-02.R1

## M9-03: Exception and performance monitoring (opt-in)

### M9-03.T1: Build opt-in error and performance monitoring
- **Owning role:** application-developer
- **Responsibility:** build-app
- **Area:** adapters
- **Implements:** M9-03.R1

## M9-04: Recommendation engine to change issues

### M9-04.T1: Build the recommendation step
- **Owning role:** application-developer
- **Responsibility:** build-app
- **Area:** core
- **Implements:** M9-04.R1

## M9-05: Application support workflow

### M9-05.T1: Build the support queue and escalation
- **Owning role:** support-technician
- **Responsibility:** manage-incidents
- **Area:** roles
- **Implements:** M9-05.R1, M9-05.R2

## M9-06: Ongoing vulnerability management for deployed apps

### M9-06.T1: Build scheduled scanning and the expedited gate
- **Owning role:** security-officer
- **Responsibility:** manage-vulnerabilities
- **Area:** core
- **Implements:** M9-06.R1, M9-06.R2

## M9-07: Upgrade deployed apps when the framework changes

### M9-07.T1: Build upgrade assessment, upgrade changes and version pinning
- **Owning role:** release-engineer
- **Responsibility:** deploy-app
- **Area:** core
- **Implements:** M9-07.R1, M9-07.R2

## M9-08: Retirement and data retention

### M9-08.T1: Build retirement, export and archive
- **Owning role:** release-engineer
- **Responsibility:** deploy-app
- **Area:** core
- **Implements:** M9-08.R1

## M9-09: Live data operations

### M9-09.T1: Add backup and restore to the storage capability contract
- **Owning role:** architect
- **Responsibility:** guard-contracts
- **Area:** contracts
- **Implements:** M9-09.R2

### M9-09.T2: Implement backup, restore tests and limit monitoring in both reference storage adapters
- **Owning role:** database-administrator
- **Responsibility:** operate-database
- **Area:** adapters
- **Implements:** M9-09.R1, M9-09.R2, M9-09.R3

## M10-01: Security assessment of Quorfee itself

### M10-01.T1: Assess Quorfee and fix findings
- **Owning role:** security-officer
- **Responsibility:** review-security
- **Area:** docs
- **Implements:** M10-01.R1

## M10-02: Documentation and examples library

### M10-02.T1: Write the guides and worked examples
- **Owning role:** support-technician
- **Responsibility:** support-users
- **Area:** docs
- **Implements:** M10-02.R1

## M10-03: Release and versioning process

### M10-03.T1: Set up signed, versioned bundle releases
- **Owning role:** release-engineer
- **Responsibility:** maintain-pipeline
- **Area:** .github
- **Implements:** M10-03.R1
