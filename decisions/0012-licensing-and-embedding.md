# ADR 0012: Licensing and the embedding model

- **Status:** Accepted by the owner on 15 December 2026, with the changes recorded in [Owner's decisions](#owners-decisions), when the owner approves the pull request that records them. The owner chose in conversation, from the questions at the end of this record.
- **Feature / Task:** M0-04 / M0-04.T1 (Quorfee/Quorfee#92)
- **Implements:** [M0-04.R1](../backlog/features/M0-04.md#m0-04r1-every-point-of-the-licensing-intent-is-shown-as-delivered), [M0-04.R2](../backlog/features/M0-04.md#m0-04r2-generated-app-code-belongs-entirely-to-the-app-owner), [M0-04.R3](../backlog/features/M0-04.md#m0-04r3-the-owner-can-decide-with-options-trade-offs-and-open-questions-in-plain-english)
- **Drafted by:** an AI agent session, acting for the project manager role (`plan-work`)
- **Gate:** owner (needs owner approval: yes)
- **Layer:** Quorfee project
- **Related:** [LICENSING_INTENT.md](../LICENSING_INTENT.md) (the requirements this must meet), [ETHOS.md](../ETHOS.md) principle 3 (Open), [ADR 0008](0008-quorfee-repository-layout.md) (the areas each licence applies to), [ADR 0009](0009-suite-and-app-repository-layouts.md) (what is installed into owners' repositories)

> **This is not legal advice.** It sets out options and their consequences so the owner can choose knowingly, and lists questions to take to an open source lawyer. **A review by an open source lawyer is recommended before the repository is made public or accepts outside contributions.** Licence summaries below are simplified; the licence texts govern.
>
> Amended by the owner on 16 December 2026 ([Change 0013](../changes/0013-outside-contributions-and-lawyer-review.md)). The repository went public, and accepts outside contributions, at version 0 and alpha, without that review. As an informed choice, the review is recommended before version 1.0 instead.

## In plain English

As the owner decided ([Owner's decisions](#owners-decisions)):

- **Quorfee's engine and its bundle** (the core, CLI, reference adapters, and the schemas, default roles, skills and workflows installed into owners' repositories) are licensed so that anyone can use them, fork them and sell things built with them, but **changes to Quorfee's own files must stay open** when they are passed on. That is the Mozilla Public License 2.0 (MPL 2.0). It works file by file: an owner's own new files, their suite and their apps stay theirs, and can be closed.
- **The bundle's templates**, from which owners make their own documents such as their profile and Change records, carry no conditions at all (MIT No Attribution, MIT-0), so those documents are wholly the owner's.
- **Code generated for an app belongs to the app's owner.** Quorfee claims nothing in it. Anything Quorfee copies into that code is MIT-0 too. Any **Quorfee code that ships inside an app**, only where the owner approves it, is licensed permissively (Apache 2.0).
- **Documentation** is Creative Commons Attribution 4.0 (CC BY 4.0): free to reuse, with credit.
- **What a licence can't do** (keep the Quorfee name meaning the original, keep relicensing possible, encourage funding) is done by a trademark policy, a charter, contribution terms and a funding file (Task M0-04.T2).
- All options give **no warranty and no liability**.

The record as proposed refined the owner's direction (b): it confirmed MPL 2.0 for the engine and Apache 2.0 for runtime code, and added two things the proposal didn't cover, the bundle content installed into owners' repositories and code copied into generated apps. The owner then chose MPL 2.0 for the bundle too, with MIT-0 for its templates. The sections below keep the options and the recommendation as proposed, so the choice can be read against them.

## Context

- The five points of [LICENSING_INTENT.md](../LICENSING_INTENT.md) are the requirements.
- Generated app code belongs entirely to the app's owner, with no lock-in ([ETHOS.md](../ETHOS.md), Open). Closed business apps and store publishing must be possible (M0-04.R2).
- A generated app never needs Quorfee to run or be maintained ([LAYERS.md](../LAYERS.md)).
- The bundle is installed into every owner's suite repository, and apps inherit a copy ([ADR 0009](0009-suite-and-app-repository-layouts.md)). Owners edit those files: they split roles, change workflows, add skills.
- Relicensing is simplest now, while all contributions come from the owner.

## The embedding model: what of Quorfee ends up where

Before choosing licences, this record fixes what Quorfee material reaches each place, because that is what a licence attaches to.

| Where | What of Quorfee is there | Recommended |
|---|---|---|
| The owner's machine | The `quorfee` CLI and tool server, and the adapter programs the profile pins | Used, not copied into anything the owner makes |
| The owner's suite and app repositories | The installed bundle (schemas, default roles, responsibilities, skills, workflows, templates), and files made from templates (a profile, a Change record) | Owners may change them freely and keep them private |
| A generated app's code | Code the adapters and building roles write for this app, sometimes from an adapter's templates | **Owned by the app's owner.** No Quorfee code is required at run time |
| A generated app's libraries | The third-party libraries the adapters pin, under their own licences (point 3). Quorfee runtime libraries only if a later Feature needs one (for example M4-04's audit log or M4-06's components) | Any Quorfee runtime library is optional, pinned, and permissively licensed |

**Options for Quorfee code inside apps:**

| Option | For | Against |
|---|---|---|
| **A. None required: shared behaviour is generated or copied into the app's own code, with libraries only from third parties** *(recommended default)* | The app is wholly the owner's; nothing of Quorfee's is needed to run or change it, which is what [LAYERS.md](../LAYERS.md) asks. No licence questions for owners. | Fixes to shared behaviour don't flow into existing apps automatically; each app takes them as a Change. |
| **B. Quorfee runtime libraries shipped in every app** | Shared fixes flow through a library upgrade. | Every app depends on Quorfee's libraries, and on their licence. Closer to lock-in. |
| **C. A or B per Feature, with A as the default** | A Feature that genuinely needs a library (for example a tamper-evident audit log, M4-04) can ship one. | Two paths. |

**Recommendation: C.** A by default. A Feature that wants a Quorfee runtime library raises an informer and ships it only with the owner's approval, as a pinned, permissively licensed library that the app can keep using, or replace, without Quorfee.

## The licence options

Each option is tested against the five points. ✅ delivered · ◐ partly (gap stated) · ➜ delivered by something other than the licence.

### (a) Apache 2.0 for everything

| Point | Delivery |
|---|---|
| 1. Open, Quorfee as root, good work goes back | ◐ Open and freely forkable. **Gap:** nothing requires changes to be shared; forks can be closed. "Goes back to Quorfee" rests on goodwill and contribution terms ➜ |
| 2. Credit kept; intent carries forward | ◐ The NOTICE file must be kept by every fork that redistributes. "Intent carries forward" ➜ trademark policy and charter (M0-04.R4) |
| 3. Adapters respect wrapped technology | ➜ Framework behaviour: adapters declare licences and terms (M4-03.R5) |
| 4. Providers' terms respected | ➜ Framework behaviour: provider terms check (M3-04.R3) |
| 5. No guarantees, no liability | ✅ Sections 7 and 8 |

### (b) MPL 2.0 for the engine, Apache 2.0 for what reaches owners and apps (recommended)

| Point | Delivery |
|---|---|
| 1. Open, Quorfee as root, good work goes back | ◐ Anyone passing on a changed Quorfee engine file must make that file's source available under MPL 2.0, so improvements to Quorfee itself stay open and Quorfee can take them. **Gap:** MPL has no network clause; someone running a changed Quorfee only as a hosted service needn't share. "Quorfee as the root of ownership" ➜ contribution terms (M0-04.R4) |
| 2. Credit kept; intent carries forward | ◐ MPL forbids removing licence notices from the engine's files, and Apache 2.0's NOTICE must be kept for the rest. "Intent carries forward" ➜ trademark policy and charter |
| 3. | ➜ M4-03.R5 |
| 4. | ➜ M3-04.R3 |
| 5. | ✅ MPL sections 6 and 7; Apache 2.0 sections 7 and 8 |

### (c) AGPL v3 for the engine, permissive for what reaches apps

| Point | Delivery |
|---|---|
| 1. | ✅ Changes must be shared, even when the changed Quorfee is only offered as a service. "Quorfee as root" ➜ contribution terms |
| 2. | ◐ Notices kept; intent ➜ trademark policy and charter |
| 3., 4. | ➜ framework behaviour, as above |
| 5. | ✅ Sections 15 and 16 |

**But:** AGPL is strong copyleft. Anything combined with the engine into one program, such as a commercial fork's own additions, or an adapter linked to it, would also have to be AGPL. Many organisations' policies forbid using AGPL software at all, which would keep Quorfee out of exactly the organisations [ORGANISATIONS.md](../ORGANISATIONS.md) describes. Some app stores' terms are widely considered to conflict with GPL-family licences; the engine doesn't ship in apps, so this would bite only if engine code were ever embedded.

### Trade-offs by owner type and for store publishing

In **every** option, generated app code carries no Quorfee obligation (M0-04.R2), because no engine code goes into apps and anything copied in is MIT-0.

| | (a) Apache 2.0 | (b) MPL 2.0 + Apache 2.0 | (c) AGPL v3 + permissive |
|---|---|---|---|
| **Organisation using Quorfee** for its own apps | No obligations beyond keeping notices | No obligations unless it passes on a changed engine; then only the changed engine files are shared | Usually blocked by policy. Changing the engine and offering it inside the organisation's network may require sharing |
| **Organisation making a commercial fork** | Allowed, can be closed | Allowed; its own new files can be closed, changed Quorfee files stay open | Allowed, but the whole combined program must be AGPL |
| **Individual** | Simplest | Simple; nothing to do unless they pass on a changed engine | Simple for personal use; sharing duties if they host it |
| **Closed business apps** | ✅ | ✅ | ✅ (engine not in the app) |
| **Publishing apps to stores** | ✅ | ✅ | ✅ while no engine code is embedded; a risk if it ever is |
| **Customising the installed bundle** (roles, workflows) | ✅ | ✅ (bundle is Apache 2.0) | ✅ only if the bundle is permissive, as proposed |

## Recommendation: option (b), refined

| Area ([ADR 0008](0008-quorfee-repository-layout.md)) | Licence | Why |
|---|---|---|
| `core/`, `adapters/` (reference adapters), `conformance/`, `scripts/` | **MPL 2.0** | The engine. Changes to Quorfee's files stay open; combining with closed code is allowed |
| `contracts/`, `roles/`, `skills/`, `workflows/`, `templates/` (the bundle) | **Apache 2.0** | Installed into owners' repositories, where owners change them; anyone in any language can implement the contracts. Patent grant included |
| Any Quorfee runtime library shipped in apps (only per the embedding model above) | **Apache 2.0** | As the owner proposed: permissive, with a patent grant, store-friendly |
| Adapter templates whose output is copied into generated app code | **MIT No Attribution (MIT-0)** | The output is the owner's, with no condition at all, not even keeping a notice (M0-04.R2) |
| `samples/` | **Apache 2.0** | Test data people may copy |
| Documentation (`docs/`, the Vision and idea documents, `decisions/`, `changes/`, `backlog/`) | **Creative Commons Attribution 4.0 (CC BY 4.0)** | Documents, not code: free to reuse, with credit (point 2) |
| `spikes/` | **MPL 2.0** | Throwaway engine experiments |

**Keeping them apart in the repository.**
- A `LICENSE` file at the root (MPL 2.0) states the default, and a `LICENSE` file in each area with a different licence states that area's.
<!-- REUSE-IgnoreStart: the line below shows an identifier as an example; it declares nothing. -->
- Every source file carries a one-line licence identifier in the standard format (`SPDX-License-Identifier: MPL-2.0`). Documentation carries it in a footer or a folder-level file.
<!-- REUSE-IgnoreEnd -->
- The repository follows the REUSE specification, an open, tool-checkable way of recording every file's licence. M0-03's CI checks it, so a file with no licence, or the wrong one for its area, fails.
- The bundle build (M1-01) includes only the bundle's areas, each file with its area's licence, and checks it.

**Contribution terms** (detail in M0-04.T2): a Contributor Licence Agreement that grants Quorfee a broad licence (not an assignment), so the owner keeps the freedom to relicense later, which is easiest to set up now. The alternative is the lighter Developer Certificate of Origin sign-off, which keeps contributors' friction low but makes relicensing need every contributor's consent.

## Owner's decisions

Recorded on 15 December 2026, in conversation, from the questions below. Where they differ from the recommendation, they replace it.

1. **Licences: option (b), with the bundle under MPL 2.0.** The roles, skills, workflows and contracts of the bundle are MPL 2.0, like the engine, rather than Apache 2.0. Owners who pass on Quorfee's files that they have changed share those changed files under MPL 2.0; their own new files, their suites and their apps carry no duty.
2. **The bundle's templates are MIT-0.** A document made from an MPL 2.0 template could count as a changed copy of it, which would put a sharing duty on owners' own profiles and Change records. MIT-0 keeps those wholly the owner's ([ETHOS.md](../ETHOS.md), Open: "The owner of an app stack sets their own terms").
3. **The hosted-service gap is accepted.** Someone running a changed Quorfee only as a hosted service needn't share their changes. AGPL is not used, so organisations whose policies forbid it can still use Quorfee.
4. **Contribution terms: a Contributor Licence Agreement**, granting Quorfee a broad licence (not an assignment), so the owner keeps the freedom to relicense.
5. **Documentation: CC BY 4.0.**
6. **The embedding model: C**, as recommended. No Quorfee runtime library in apps by default; one ships only with the owner's approval, pinned and Apache 2.0.
7. **The questions for the lawyer stand**, with one added: whether documents made from MIT-0 templates are fully free, and how MPL 2.0 applies to bundle files that owners change in their own repositories.

**The licences by area, as decided:**

| Area ([ADR 0008](0008-quorfee-repository-layout.md)) | Licence |
|---|---|
| `core/`, `adapters/` (reference adapters), `conformance/`, `scripts/`, `spikes/` | MPL 2.0 (the default, in the root `LICENSE`) |
| `contracts/`, `roles/`, `skills/`, `workflows/` (the bundle, apart from its templates) | MPL 2.0 |
| `templates/` (the bundle's templates) | MIT-0 |
| Adapter templates whose output is copied into generated app code | MIT-0 |
| Any Quorfee runtime library shipped in apps (only with the owner's approval) | Apache 2.0 |
| `samples/` | Apache 2.0 |
| Documentation (`docs/`, the Vision and idea documents, `decisions/`, `changes/`, `backlog/`) | CC BY 4.0 |

Generated app code carries no Quorfee obligation under this choice (M0-04.R2): no engine or bundle code goes into apps, and anything copied in is MIT-0.

## Consequences

- **M0-04.T2** drafts NOTICE, TRADEMARKS.md, the Contributor Licence Agreement and a funding file for the option chosen. **M0-04.T3** drafts the licence files for the areas in [Owner's decisions](#owners-decisions), as a pull request that stays unmerged until the owner approves it. **M0-04.T4** writes the privacy statement.
- **M0-03** adds the REUSE check to CI.
- **M4-03, M4-04, M4-05 and M4-06** follow the embedding model: no Quorfee runtime library in apps unless approved, and adapter templates licensed MIT-0.
- **M10-03** keeps licence and notice files in every release, the bundle and the starter.
- The glossary's entry for framework libraries is updated to match (done with this record's acceptance).

## Questions for the owner

1. **Option (b), refined as above?** In particular, is it right that the bundle content installed into owners' repositories is Apache 2.0 rather than MPL 2.0, so owners can change their roles and workflows without any sharing duty?
2. **The hosted-service gap in point 1.** MPL doesn't require someone who runs a changed Quorfee only as a hosted service to share their changes. Accept that gap, or would you prefer AGPL for the engine despite organisations' policies against it?
3. **Contribution terms:** a Contributor Licence Agreement (keeps relicensing freedom; more friction), or a Developer Certificate of Origin (less friction; relicensing needs every contributor)?
4. **Documentation under CC BY 4.0?** Or keep everything under the code licences for simplicity?
5. **For the lawyer:** whether the split by area holds up when the CLI ships as one binary containing MPL code and Apache 2.0 schemas; whether MIT-0 for templates fully frees generated code; and how AI-generated code's ownership is best stated in the README and terms.
