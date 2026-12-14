# M0-02.V1: review of decision records 0001 to 0011

- **Test:** [M0-02.V1](../backlog/features/M0-02.md#m0-02r1-every-core-choice-is-an-owner-accepted-decision-with-options) (Inspection; verifies M0-02.R1, R2, R3 and R4; R5 also checked)
- **Run by:** a fresh agent session acting as change-controller (`keep-change-record`). It wrote none of the records and edited nothing.
- **Date:** 14 December 2026
- **Result: PASS**, after one round of fixes.

| Pass | Verdict | Findings |
|---|---|---|
| 1 | PASS WITH NOTES | 0 blocking, 12 minor |
| 2 (recheck of commit 759963c) | PASS | all 12 resolved; 3 new minor wording findings (N1 to N3) |
| After pass 2 | | N1 to N3 fixed by the author, and the glossary follow-up recorded in ADR 0008 |

## Checklist per ADR (pass 1, confirmed in pass 2)

Every ADR, 0001 to 0011, has at least two options, trade-offs, a recommendation, and the status Proposed until the owner accepts it by approving the pull request. Sub-decisions without options now say why ("Alternatives" lines).

| Check from the spec | Result | Where |
|---|---|---|
| The requirements example contains no technology term | Met | ADR 0002, "Sample requirement with no technology terms" |
| The adapter example shows two adapters, one not written in .NET, running out of process | Met | ADR 0003, "Example: one requirement, two adapters" |
| The layout meets M0-02.R4 | Met | ADR 0008 (areas, dependency rule, capability and responsibility binding); ADR 0005 (role and responsibility formats, id rules) |
| The repository ADR names no version control system outside its examples | Met | ADR 0010; git and hosting services appear only under "Examples (not defaults)" |
| The inheritance mechanism needs no live link to the suite | Met | ADR 0009, "Inheritance" |

## Acceptance criteria

All met: R1 (one ADR per decision, each with options and a recommendation; acceptance by pull request), R2 (ADRs 0002 and 0003), R3 (ADR 0001's containment rules, ADR 0003, ADR 0004), R4 (ADRs 0005 and 0008), R5 (ADRs 0009 and 0010).

## Findings and how they were resolved

| # | Finding | Resolution |
|---|---|---|
| 1 | ADR 0008's dependency rule contradicted itself on `samples/`, and clashed with ADR 0011's test profiles | "Test input" defined; tests may read samples; `samples/profiles/` may name adapter ids and pinned versions as data |
| 2 | ADR 0009's `pins.json` against M2-08.R3 ("the profile records…") | `pins.json` is the machine-read part of the profile |
| 3 | No place for an app to add an adapter | App-level `profile.md` and `pins.json`, for additions only |
| 4 | Separation of duties for roles on `host` | Refused unless an informed choice is recorded |
| 5 | `host` called a built-in provider, against "the core never names an adapter" | `host` is a route in the core, allowed by name in M0-03's check |
| 6 | M1-01's description listed agent instruction files in the bundle | Description corrected; instruction packs are adapters |
| 7 | Who builds profile B's UI adapter, and when | Must exist by M5-09; raised as an informer in ADR 0011 |
| 8 | Shared test interface against M4-03.R6 | Stated as the reference profiles' own choice |
| 9 | Sub-decisions without options | "Alternatives" lines added |
| 10 | Scope of the sample-domain check | Named areas |
| 11 | Two version markers for requirements | The format's major version is the language's |
| 12 | References and wording; new glossary terms | Fixed; glossary additions recorded in ADR 0008 for after acceptance |
| N1 | ADR 0007's reason contradicted ADR 0010's definition of an actor | Stated as its own rule in both: two AI roles on one provider and model count as one actor for separation of duties |
| N2 | ADR 0008 said it "matches" ARCHITECTURE.md | "Has the same intent as"; the ARCHITECTURE.md update redraws the arrows |
| N3 | ADR 0011 overstated where its fixed choices came from | Reworded: proposed when the Task was planned; accepting the record accepts them |

## Open for the owner (not part of the Test)

- ADR 0011's informer: decided by the owner, option (a): Task M5-09.T2 (Quorfee/Quorfee#213).
