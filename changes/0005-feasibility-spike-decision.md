# Change 0005: The feasibility spike decision: adjust

- **Status:** Approved by the owner on 14 December 2026: **adjust**. Applied: the backlog edits below are made in the Features' spec files. All three informers at the end are decided: the CONSISTENCY.md wording accepted, V4 run, and the spike's separation of duties accepted.
- **Kind:** Owner decision on the M0-05 feasibility spike (M0-05.R3), with the backlog edits that follow from it. No Vision document changes. One idea document is raised for the owner below, not edited.
- **Requested by:** owner, in conversation, 14 December 2026
- **Drafted by:** an AI agent session, acting for the architect role (`recommend-adapters`)
- **Gate:** owner (M0-05.R3: "the owner records their decision as a Change before Iteration 1 starts")
- **Builds on:** the [M0-05 spike report](../spikes/feasibility/REPORT.md)

> This record's format is provisional. The Change format is settled by M2-06.

## The decision

The report recommends **adjust**, and the owner chose **adjust** on 14 December 2026. The options were:

- **Go:** carry on as planned. The report's recommendations go to M0-02 as inputs only.
- **Adjust** *(recommended)*: carry on, and make the backlog edits below so Iteration 1 onwards builds on what the spike found.
- **Stop:** rethink the approach before Iteration 1. The report found nothing that points this way.

## Why adjust

What the spike showed ([report](../spikes/feasibility/REPORT.md), sections 1 and 5 to 8):

- One set of technology-free requirements drove two very different stacks to working apps that passed the same domain tests. A requirements-only change went through both with data kept and the stack briefs unchanged. The core assumption holds.
- **Regenerating loses data.** Two fresh generations of the same stack could not open the data the earlier generation had saved. Only changing the existing app kept the upgrade path.
- **Prose memory doesn't stop drift.** Changing the existing app made no incidental differences a person could see. Regenerating with the recorded decisions given back made 13, plus 3 renames in the API the tests use. Regenerating with no memory made about 16.
- **Nobody was asked.** Every generator met the same gaps and decided them alone. Most visibly, the two stacks treat a title the tightened rule now refuses differently (one blocks every save, the other allows saves that leave the title alone), and nothing stopped for a choice.

None of this needs a new principle or a new layer. Each finding has a home in a Feature that already exists.

## What changes (applied)

Each edit is to a Feature's spec file (`backlog/features/<ID>.md`). The IDs below are the ones given when applied; new tests are M3-09.V4, M4-01.V4, M4-02.V3, M4-03.V5, M5-02.V6 and M5-04.V3. Where a Feature already covers the point, it says so, and nothing is added.

### 1. Change the existing app; regenerating is an informed choice

- **M5-02** (plan-and-build orchestration), new requirement **M5-02.R6: A change is made to the app as it is**. A change to an app's requirements is built as a change to that app, keeping its memory and its adapters' technology state. Rebuilding an app from nothing (a new technology, or a lost app) raises an informer, with a declared conversion of the existing data as one of its options.
  - Test: change a sample app's requirements twice. The app opens the data it held before each change, and the structural comparison (M5-04.R2) shows no incidental differences.
- **M4-02** (versioned migrations), extra test for **M4-02.R1**: an app that was rebuilt (not changed) on the same adapter opens the data the previous build saved, through a declared conversion. Without one, the rebuild is refused.

### 2. Memory has a technology-free part and a technology part

- **M2-06.R3** (app memory), new acceptance criterion: the memory has two parts. One is the technology-free decisions, as now. The other is each adapter's technology state (schema and migration history, data format version, the names in any interface it exposes), held in the adapter's layer and never in the requirements. Both are in the app repository. This is what [CONSISTENCY.md](../CONSISTENCY.md) already says ("technology-specific choices stay with the adapter that made them"); the spike showed the technology part is what an upgrade needs.
- **M5-02.R3** (builds remember their decisions): **M5-02.V3**'s "makes the same decisions" is measured by the structural comparison of M5-04.R2, not by reading the memory.

### 3. What people see is remembered as structure

- **M5-04.R2** (nothing changes that the change didn't ask for) already requires a structural comparison against the last release. New acceptance criterion: the structure of each screen (actions, labels, hints, headings, navigation and addresses) is recorded as part of the app memory at release, so later builds are compared with it, and can read it, rather than with prose alone. The spike's [`snapshot.mjs`](../spikes/feasibility/drift/snapshot.mjs) and [`compare.mjs`](../spikes/feasibility/drift/compare.mjs) are throwaway evidence that it is cheap, not a design.

### 4. The test interface is a declared contract

- **M4-03** (adapter interface), new requirement **M4-03.R6: An app's test interface is a declared, versioned contract**. Each adapter declares how tests drive the apps it builds, in a language-neutral format. A change to it is a change to a contract, so test adapters don't drift between builds.
  - Test: rebuild a sample app; its test interface is unchanged, and the same test adapter passes without edits.
- **M5-04** (test generation and verification) uses that contract and nothing else to drive the app.

### 5. Rules that change say what happens to existing data

- **M4-01** (requirements language), new requirement **M4-01.R5: A changed rule says what happens to data it now refuses**. In users' terms: keep it as it is, keep it but require a fix at its next change, or fix it during the upgrade. A tightened rule without this is refused, and an informer is raised.
  - Test: tighten a rule on a sample domain with no clause about existing data; the check refuses it, and an informer lists the three options.
- **M4-01**, extra acceptance criteria for **M4-01.R3**, from the report's recommendations on the requirements language:
  - every default says whether people can change it;
  - "two people at once" names its granularity (per thing, or per detail);
  - details carry ids, so decisions and tests can point at them.
- **M4-02.R1** carries the chosen behaviour into each adapter's migration.

### 6. Generators stop and ask

- **M3-09** (informers), new requirement **M3-09.R5: A role that is building stops for a choice that changes behaviour or data**. A building role, human or AI, that meets a choice the requirements don't settle raises an informer and waits, if the choice changes what users can do or what happens to their data. Choices of wording or layout can be batched into one quick confirmation (CONSISTENCY.md, "Kept lightweight").
  - Test: give a build a requirements change that tightens a rule over existing data, with no clause about it. The build stops with an informer, and doesn't go ahead until the role the profile names decides.
- **M5-04**, extra test for **M5-04.R1**: where a requirement can be read two ways, the Tester writes a test for each reading, and the Business Analyst's choice decides which one stays. The spike's own tests couldn't tell two readings of "the same thing" apart.

### 7. Toolchain and environment are pinned and owned

- **M2-08** (starting points and pinned technology) already pins adapters and their libraries. New acceptance criterion: the pins include runtime, library and build-tool versions. A pin that can't be met (for example, the newest library needs a runtime outside the pinned support window) raises an informer to the architect rather than being worked around.
- **M3-09.R4** (security trade-offs are never decided silently) already covers the audit warning the spike met. No change.

### 8. M0-02 takes the report as input

- **M0-02** already depends on M0-05. Its ADRs take the report's section 10 as input, in particular for **M0-02.R2** (a requirement can be consumed by two different adapters). No spec change.

## Consequences

- No Iteration 0 work changes. Iteration 1 starts once this Change is decided.
- **Order of work:** the new requirements land in Iterations 3 to 6 (M3-09, M4-01, M4-02, M4-03, M5-02, M5-04), and M2-06 and M2-08 in Iteration 2. Nothing moves between iterations.
- **4 requirements and 6 tests are added, and 4 requirements sharpened**, across 9 Features (M2-06, M2-08, M3-09, M4-01, M4-02, M4-03, M5-02, M5-04, and M0-02 by input only). None is removed.
- The spike code stays throwaway. Nothing under `spikes/` is reused.

## Informers for the owner

1. **The idea document [CONSISTENCY.md](../CONSISTENCY.md)** says, under "What it gives": "Regenerating an app, even on a different technology, gives the same app back." The spike shows that holds only with the technology part of the memory and a declared data conversion. *Recommended:* the owner considers adding "with its memory and a conversion of its data" to that line. It is the owner's idea document, so this Change proposes it and doesn't edit it.

   **Decided by the owner on 14 December 2026: accepted.** The line in CONSISTENCY.md now reads: "Regenerating an app with its memory and a conversion of its data, even on a different technology, gives the same app back, not a new interpretation of it." Its header notes the amendment.
2. **M0-05.V4** *(since run: PASS WITH NOTES, see [REVIEW-V4.md](../spikes/feasibility/REVIEW-V4.md))*. When this Change was drafted, it hadn't been run. That is the Business Analyst's review of the requirements slice and the report (`keep-requirements-technology-free`). *Recommended:* run it before the owner decides, so the decision rests on a reviewed report. Alternatively, accept the report as merged and record V4 afterwards.
3. **Separation of duties in the spike.** The same agent session built the apps and verified them as Tester. The results are recorded in the pull requests that closed M0-05.T2 ([#206](https://github.com/Quorfee/Quorfee/pull/206)) and T3 ([#207](https://github.com/Quorfee/Quorfee/pull/207)). *Recommended:* accept that for a throwaway spike, and record it here as an informed choice. Alternatively, have the V1 to V3 results re-run by a separate session acting as Tester.

   **Decided by the owner on 14 December 2026: accepted.** For the M0-05 spike only, the same agent session building the apps and verifying them as Tester (M0-05.V1 to V3) is accepted as an informed choice, as [ISSUES.md](../ISSUES.md) allows ("unless the profile records that as an informed choice"). The reason: the spike's code is throwaway, and its findings were independently reviewed in M0-05.V4. This sets no precedent: separation of duties applies as usual to all other work.

## Applied

Applied on 14 December 2026, after the owner chose adjust. Every edit above is in its Feature's spec file, and the requirement and test counts in [backlog/README.md](../backlog/README.md) are updated. No Feature's iteration, dependencies or Tasks changed. One difference from the draft: **M3-09.V4** uses a scripted building role rather than a real build, so that M3-09 (Iteration 3) doesn't depend on building, which comes in Iteration 6. The end-to-end case is covered by M4-01.V4 and M5-02.V6.

The three informers above were not decided by applying this Change. All three have since been decided by the owner (see each).
