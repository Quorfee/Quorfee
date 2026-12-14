# ADR 0007: The AI provider abstraction

- **Status:** Accepted by the owner on 14 December 2026. The pull request that added it (Quorfee/Quorfee#215) was merged, and the owner confirmed acceptance.
- **Feature / Task:** M0-02 / M0-02.T3 (Quorfee/Quorfee#87)
- **Implements:** [M0-02.R1](../backlog/features/M0-02.md#m0-02r1-every-core-choice-is-an-owner-accepted-decision-with-options)
- **Drafted by:** an AI agent session, acting for the architect role (`guard-contracts`)
- **Gate:** owner (needs owner approval: yes)
- **Layer:** Contracts (the capability), Adapters (each provider)
- **Related:** [ADR 0003](0003-adapter-mechanism.md) (adapter mechanism), [ADR 0005](0005-roles-and-responsibilities-format.md) (roles), [AI_ROLE_BASED.md](../AI_ROLE_BASED.md), [LICENSING_INTENT.md](../LICENSING_INTENT.md) point 4

## Context

- **Two different things are both "AI platforms":**
  - the **AI tool the owner switches Quorfee on from** (a chat app, a command-line agent, a bot). It reaches Quorfee through an instruction pack (M1-03) or the chat tool server (M1-04). The person is already talking to a model there.
  - an **AI provider** that Quorfee itself asks to do a role's work, so that each role can use any model, including local ones (M3-04.R1), and roles either side of an incompatible pair can use different models.
- M3-04: two providers and a mock; no prompt or data goes to a provider the profile doesn't name; keys come only from the owner's secret store; each provider's terms are linked, and a planned use that may conflict with them raises an informer first (M3-04.R2, R3; [LICENSING_INTENT.md](../LICENSING_INTENT.md) point 4).
- M3-08 tracks cost per role and per change, so every use must report what it cost.
- Quorfee wraps, never reinvents ([ETHOS.md](../ETHOS.md), principle 1), and must not shrink every provider to what all of them can do.

## Options

| Option | For | Against |
|---|---|---|
| **A. The owner's own AI tool only.** Quorfee never calls a model; every role's AI work is done by the tool the person is using. | Nothing to configure, no keys, no extra cost. Matches the everyday path ("Switch Quorfee on from the AI tool of your choice"). | All AI roles share one model, so separation of duties between AI roles rests on one model checking its own work. No unattended work (bots, scheduled checks). |
| **B. Quorfee calls providers directly**, through provider adapters, for every AI role. | Each role on its own model. Works unattended. | Needs a provider and a key before anything works, even for someone already in an AI tool. Pays twice when the person's own tool could do the work. |
| **C. Both: the owner's own tool is the default provider, and any role can be put on a provider adapter instead** *(recommended)* | It just works from the tool the person already has. Roles the profile moves to another provider (for example the Tester, to keep it apart from the builder) run there. Unattended work uses provider adapters. | Two paths to keep consistent. The default path depends on what the person's tool can do. |

## Recommendation: Option C

### The `ai-provider` capability

AI providers are adapters for a capability named `ai-provider`, using the mechanism in [ADR 0003](0003-adapter-mechanism.md): a manifest, skills where useful, and a program run out of process.

- **The unit of work is a role task, not a chat message.** The core sends: the role id, the task, the skills to load, the files the task may read, and what to return (for example a proposed Change). The adapter does the work however its provider does best (an agent loop, tools, long context, a local model) and returns the result. So no provider is reduced to the lowest common denominator; a provider's special strengths stay inside its adapter.
- **The agent's tools are Quorfee's command line.** A role working through a provider adapter acts in a working copy of the repository and uses `quorfee` commands, like a person would. It needs no callback into the core, and every action passes the same checks.
- **Results are proposals.** Anything a role task changes comes back as a proposed Change, held apart until its gate passes ([ADR 0010](0010-repository-capability.md)). It never writes straight into the suite or app.
- **Every response reports usage**: the provider, model, the units the provider bills in and their cost where known, for M3-08. A provider that can't report it says so.
- **A role task can stop and ask**: `needs-choice`, with informers, as any adapter can.

### The default provider: the owner's own AI tool

- `host` is a route in the core, not an adapter: it hands the role task back to the AI tool the person is using, through the instruction pack or chat tool server, and receives the result the same way. No key, no extra provider. Because it is not an adapter id, it is the one provider name the core may know; M0-03's check allows `host` by name and no other.
- If no AI tool is connected (for example unattended work), a role assigned to `host` can't run. The core raises an informer: wait, or assign the role to a provider adapter.

### The profile assigns

- Each role is assigned to people, or to a provider and model, in the profile ([ADR 0005](0005-roles-and-responsibilities-format.md)). Unassigned AI roles use `host`.
- **Separation of duties still applies on `host`.** For separation of duties, **two AI roles on the same provider and model count as one actor** ([ADR 0010](0010-repository-capability.md)), because one model would be checking its own work. So a profile that puts both sides of an incompatible pair on `host`, or on the same provider and model, is refused unless the owner records it as an informed choice (M3-01.R2). The informer offers to move one side to a provider adapter. It comes up during setup (M2-01), since a new profile leaves every AI role on `host` until the owner chooses.
- The core only ever calls providers the profile names. Each provider adapter's manifest declares the hosts it talks to, and nothing else is allowed (M3-04.R2).
- **Keys** come from the owner's secret store, through its own adapter, and are handed to the provider adapter only when it runs. They are never written to a repository, a log or a Change.
- **Terms:** each provider adapter's manifest links the provider's terms and usage policies, and declares known restrictions in a form the core can compare with the planned use (for example the kinds of data it may receive, or uses it forbids). A possible conflict raises an informer before the first call (M3-04.R3).

### The mock

A mock provider adapter returns scripted results for tests, with no network. It is a test fixture under `samples/` or the adapters' tests, never selectable in a real profile.

## Consequences

- **M3-04** writes the `ai-provider` capability contract, two provider adapters, the mock, the `host` provider, and the terms check.
- **M1-03 and M1-04** carry role tasks to and from the person's own AI tool for `host`.
- **M3-01** assignments name providers and models; **M3-09** gives `needs-choice` its route; **M3-08** totals the usage reports.
- **Instruction packs** (M1-03) stay separate: they are how an AI tool finds Quorfee, not how Quorfee calls a model.
