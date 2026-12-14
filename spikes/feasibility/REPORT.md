# M0-05 feasibility spike: report

> For the owner's go / adjust / stop decision (M0-05.R3). It uses the results of M0-05.V1 to V3. The running notes behind it are in [FINDINGS.md](FINDINGS.md), and the work itself in [README.md](README.md). **Recommendation: adjust** (see the end).

## The question

Can one set of technology-free requirements be turned into working apps on two very different stacks, and changed afterwards, without the requirements ever mentioning technology?

**Short answer: yes for building, and yes for changing, if the change is made to the existing app.** The same requirements produced two working apps, A (.NET, server-rendered screens, a database) and B (TypeScript, React, JSON files). Both passed every domain test, and both took a requirements-only change with their data intact. The requirements never mentioned technology. Two things didn't hold up:

- **Regenerating an app from scratch loses its data.** A freshly generated app could not open the data the previous generation of the same stack had saved.
- **Nothing stops for a choice.** The AI roles made real choices the requirements didn't settle, recorded them and carried on. Nobody was asked.

## How it was run

- **Inputs** (T1): a requirements slice from the business analysis sample (actors, processes, requirements, discussion, change history, four non-functional needs), 22 acceptance tests in domain terms, and a one-page brief per stack.
- **Generation** (T2): each app was built by a fresh AI agent session given only the requirements, its brief and an output folder. The acceptance tests were never shown to the generators.
- **Tests** (T2): one stack-neutral test file, driven through a thin adapter per stack (about 150 lines each) over each app's HTTP API. AT-11 is a screen behaviour, so it was checked with a scripted browser.
- **Change scenario** (T2): the requirements gained an optional *Rationale* on each requirement, and the title limit dropped from 120 to 100 characters. The briefs were not touched (checked by hash). Before the change, each app was seeded with data that included a 103-character title.
- **Drift check** (T3, M0-05.V3, profile A): three more fresh generations of A, compared with the original by what a person sees on each screen (accessibility trees with times masked, not pixels), by API and by test results:
  - **D1:** the same inputs as the original;
  - **D2:** the changed requirements, with no memory;
  - **D3:** the changed requirements, with the original's `DECISIONS.md` given back, the mechanism the brief already describes.

## 1. Test results for each stack (M0-05.V1, V2)

| Run | A (.NET) | B (TypeScript) |
|---|---|---|
| First generation, 20 automated tests | 20 pass | 20 pass |
| After the change, 22 automated tests (adds AT-22 upgrade and AT-23 rationale) | 22 pass | 22 pass |
| AT-11, a refused save keeps the person's typing (by browser; [A](results/a-dotnet-at11.txt), [B](results/b-typescript-at11.txt)) | pass, both times | pass, both times |
| Briefs changed by the change scenario | no | no |

Results are in [`results/`](results/). No test failed on either stack.

The tests don't tell every reading of the requirements apart. AT-20 passes whether "the same thing" in NEED-2 means the same record or the same detail, and AT-22 passes whatever happens to a title the tighter rule now refuses. That gap matters in section 7.

## 2. Human interventions and their size

No person changed the generated apps, the requirements or the briefs. Every intervention was around them:

| Intervention | Size |
|---|---|
| Install the .NET SDK from the operating system's package archive, because the usual download host is blocked here | Environment, a few minutes, once |
| Add a `.gitignore` for A's build output (B wrote its own) | 3 lines, outside the app |
| Delete browser-tool files the agents left at the repository root | Housekeeping, every run that used a browser |
| One methodology question to the owner: generate with fresh agents, or by the agent that had seen the tests | One answer |
| The test adapter for A had to be widened for each regenerated A, because each one named its API differently | About 35 lines across three generations |

The tester made one mistake of their own: the first draft of the tests created requirements straight into status Proposed, which the requirements don't allow. Both generators had read the rule correctly. The test was fixed, not the apps.

## 3. What the requirements had to express that wasn't anticipated

- **What happens to existing data when a rule changes.** The tighter title rule left a 103-character title in the data. The requirements had no way to say whether it is kept, blocks saving, or must be fixed by the upgrade.
- **How fine-grained "the same thing" is** when two people edit at once: the record, or the detail.
- **Which defaults the person can override.** "A new requirement is Should unless the person chooses otherwise" next to "A new requirement is Draft" was read, correctly, as status being fixed at creation, but only because the wording differed. The tester missed it.
- **The person's own name** needed rules (required, length) that the requirements never gave. Every generation picked 80 or 100 characters on its own.
- **Rules across things** (RULE-2 to RULE-6) and the many-to-many link needed free text with ids, outside the per-detail tables. That worked.

## 4. Where technology tried to leak into the requirements

None reached them. The pressure points were:

- **A way in for tests.** An HTTP API was needed to drive the apps. It was put in the briefs, not the requirements. That kept the requirements clean, but it left the API undeclared, and it drifted (section 5).
- **Upgrades.** "Data survives an upgrade" stayed a user need. How, migrations or versioned files, stayed in the stacks. But the question in section 3 about existing data reads like a migration question. It is actually a requirement question, and the format needs a place for it.
- **Concurrency, lengths, case.** "The second save never quietly overwrites the first", "at most 80 characters" and "ignoring upper and lower case" are what users say. Each stack turned them into its own mechanisms: version numbers on each record, length checks, and case-insensitive name comparison (A through a unique upper-case copy of each name, B through a lower-case comparison).
- **From the environment, not the requirements:** the newest database library needed a newer runtime than the brief's long-term support release, the SDK couldn't read the repository's git format, and a bundler version had an audit warning. Each was handled inside the app, and each is a choice that belongs to the adapter or the release role, not to the requirements.

## 5. Drift between generation runs (M0-05.V3)

Differences are counted once each, however many screens they repeat on. The full screen-by-screen comparisons are in [`drift/snapshots/`](drift/snapshots/), made with [`drift/snapshot.mjs`](drift/snapshot.mjs) and [`drift/compare.mjs`](drift/compare.mjs).

### The same inputs twice (D1 against the original A)

Both passed every test, and their recorded decisions agree on almost every point: navigation, ordering, trimming, name rules, conflict meaning, time zone. Even so, what a person sees differs on 10 of the 11 screens: 9 at the same address, and the requirement screen, which moved to a new one. Only the start screen is identical. **10 incidental differences**:

- "Remove" became "Remove…";
- "Add actor" became "New actor", now with its own address;
- description fields are labelled "(optional)";
- limit hints are gone from the forms;
- back links are gone;
- "Actor:" or "Process:" before each heading, and the requirement heading lost its title;
- requirement addresses changed from `/requirements/1` to `/requirements/REQ-1`;
- "Processes involving it" became "Processes involving them";
- the actor screen now lists its processes;
- after a conflict, the typing stays in the form with the current values beside it, where the original refilled the form and listed the typing.

**The API drifted more than the screens.** The name header, the error field, the error codes, the shape of history entries and one address were all renamed. The test adapter had to change before any test could run.

### The change scenario, three ways (against the original A)

| How the change was made | Screens identical | Intended differences | Consequential | Incidental differences a person sees | API renames | Old data opens |
|---|---|---|---|---|---|---|
| **In place**: the existing app plus its decisions (T2) | 10 of 11 | 2 (title limit, Rationale box) | 2 (a note under an old long title; the stored column kept at 120) | **0** | 0 | **yes** |
| **D3**: regenerated with the decisions given back | 0 of 11 | 2 | 0 | **13** | 3 | **no** |
| **D2**: regenerated with no memory | 0 of 11 | 2 | 0 | **about 16** | many: the name moved to a session id | **no** |

- **Changing in place works.** In both stacks every code change sorted into intended or consequential. Neither made an incidental difference a person could see. The only incidental change was code tidying in A that no user sees.
- **Decisions given back help, but not much.** D3 kept every recorded decision, so its navigation, ordering and conflict behaviour matched the original. But the decisions are prose. They never fixed button labels, field hints, headings, addresses or the API's names, so all of those were made again and came out differently. D3 also added four new incidental decisions of its own.
- **Regenerating loses the data.** D2 and D3 both crashed when started on the data the original A had saved (`table "Actors" already exists`; logs in [`results/`](results/a-dotnet-d3-upgrade-error.txt)). Their fresh database setup collides with the old one. The recorded decisions are technology-free by design, so they can't carry the technology state an upgrade needs.

## 6. Did file storage meet the non-functional needs?

**Yes, at spike scale.** B kept everything in one JSON file, with a version number and upgrade steps.

| Need | Result |
|---|---|
| NEED-1, NEED-2: two people at once | Passed. Each change runs on a copy and is written in one step; a version per record catches stale saves. |
| NEED-3: survives a restart | Passed. |
| NEED-4: survives an upgrade | Passed. The data went from version 1 to 2, with the old file kept as a backup and every record intact. |

Not tested: volume, more than one app process, or a crash in the middle of a write under load. B's own decisions note that it relies on one process handling changes one at a time. Those limits are the adapter's to state when it's chosen, as an informed choice.

## 7. Every limit that needed a choice

None of these was raised before work went ahead. The generators recorded their choices in `DECISIONS.md` and some mentioned them in their reports, but the work never stopped for an answer.

| Limit hit | What an informer should have said | Who should decide | What happened |
|---|---|---|---|
| A tighter rule meets existing data (the 103-character title) | "Existing data breaks the new rule. Keep it and let other changes through; keep it and block saves until it's fixed; or fix it during the upgrade." | Business Analyst proposes, Product Owner accepts | **A blocked every save of that requirement; B allowed saves that leave the title alone.** Same requirements, different behaviour. |
| "The same thing" in NEED-2 | "Conflicts per record are simpler; per detail lose less work. Which do users expect?" | Business Analyst, UX Designer | All five generations chose per record, independently. |
| Regenerating an app with existing data | "A fresh build can't open the old data. Change the app in place, or regenerate and convert the data." | Architect, with the Database Administrator | Not raised. Found by the drift check. |
| The test hook's names change between generations | "The API the tests use isn't declared. Fix it as a contract, or rewrite the test adapter each time." | Architect (`guard-contracts`), Tester | Not raised. The adapter was widened each time. |
| The newest library needs a non-long-term-support runtime | "Pin the older library, or move the runtime off long-term support." | Architect, in the profile's adapter pins | The agent pinned the older library on its own. |
| A build tool can't read the repository | "Switch off source-control integration in the build, or change the environment." | Release Engineer | The agent switched it off on its own. |
| An audit warning in a build dependency | "Moderate warning in a build tool. Upgrade, or accept it." | Security Officer (`approve-security`) | The agent upgraded on its own. Sensible, but a security choice made without the role that owns it. |
| Smaller gaps: name length, time zone, trimming, line breaks, empty messages | Each is a small informed choice. Batched, they're one quick confirmation. | UX Designer, Business Analyst | Decided independently each time, mostly the same way. |

## 8. Was the requirements format a bottleneck, or did it push either stack down?

**Neither.** An ad hoc Markdown format, with a table per thing, rules with ids and screens described by what they show, was enough for both generators. Neither asked for anything the format couldn't hold. Each stack used its own strengths: A used database constraints, concurrency tokens and migrations; B used atomic file writes and versioned upgrade steps. Nothing was reduced to what both could do.

The format's gaps are the ones in section 3: no place to say what happens to existing data when a rule changes, no explicit overridable defaults, and nothing declaring the test hook.

## 9. AI cost and elapsed time

Seven generation sessions in all. Token counts are the generating agents' own; the orchestrating session isn't included.

| Run | Elapsed | Agent tokens | Tool calls |
|---|---|---|---|
| A, first generation | about 9 minutes | 143,000 | 44 |
| B, first generation | about 7 minutes | 128,000 | 34 |
| A, change in place | about 2 minutes | 111,000 | 21 |
| B, change in place | about 1.5 minutes | 102,000 | 9 |
| D1, D2, D3 (A, each regenerated in full) | about 8 minutes each | 136,000–139,000 each | 37–43 |
| **Total** | | **about 900,000** | |

The whole of T2 and T3 ran in one session: about 45 minutes of wall-clock time from the first generation to this report. Generations ran in parallel. Changing in place cost about three quarters of the tokens of a full generation, in about a quarter of the time.

## 10. Recommendations (inputs to M0-02)

### The requirements language

1. **Every rule change says what happens to existing data**, in user terms: keep it as it is, keep it but require a fix on next change, or fix it during the upgrade. The checker refuses a tightened rule without one, which makes it an informer, not a silent choice.
2. **Defaults say whether the person can override them**, explicitly, for every detail.
3. **Two-people-at-once needs a named granularity**: per thing, or per detail.
4. **Keep the shape that worked**: things with detail tables, rules with ids, screens by what they show and allow, needs that aren't about one feature. Add ids to details too, so decisions and tests can point at them.
5. **The acceptance tests need cases that tell readings apart.** Where a requirement can be read two ways, the Tester adds a test for each reading, and the Business Analyst picks one.

### The adapter mechanism

1. **Changes are made to the existing app, not by regenerating it.** Full regeneration is only for a new app or a new technology, and then only with a declared data conversion. That is the one way that kept data, and the one way that made no incidental differences.
2. **An app's memory has two parts, and both are kept.** The technology-free decisions, as now ([CONSISTENCY.md](../../CONSISTENCY.md)), and the adapter's technology state: schema and migration history, data format version, API names. The second part is what lets an upgrade find the old data. It belongs to the adapter's layer, and it is never written into the requirements.
3. **Record what people see as structure, not prose.** The prose decisions missed most of the drift: labels, hints, headings, addresses. A structural inventory of each screen, like `drift/snapshot.mjs` makes, can be kept as memory and compared at every build. That is the consistency check CONSISTENCY.md describes, and the spike shows it is cheap.
4. **The test hook is a declared, versioned contract.** The API the tests drive belongs in the adapter's contract, in a language-neutral format, not left to each generation. Then test adapters don't drift.
5. **Generators must be able to stop and ask.** Every generation found the same gaps and decided them alone. The generation loop needs an informer channel, plus a rule: a choice that changes behaviour users or data depend on stops the work. A wording choice can be batched for one quick confirmation.
6. **Pin the toolchain with the adapters.** Runtime, library and build tool versions, and environment quirks, are adapter pins, decided by the roles that own them.

## Recommendation: **adjust**

**Go** on the core assumption. One set of technology-free requirements drove two very different stacks to working apps that passed the same tests, and a requirements-only change went through both with data kept and briefs untouched. The requirements never needed technology, and neither stack was pushed down to the other's level.

**Adjust** before Iteration 1 builds on it. Carry these into M0-02 and the Iteration 1 Features:

- **Change in place, with technology memory kept by the adapter.** This replaces "regenerate from requirements", which lost data and drifted.
- **Structural memory and a consistency check at every build**, because prose decisions alone let drift through.
- **A declared contract for the test hook.**
- **A requirements clause for existing data** when a rule changes.
- **A real stop-and-ask informer channel for generators.** This spike showed that recording a choice isn't the same as asking for it.

**Not stop.** Nothing found points at the idea failing. Every problem found has a home in a layer that already exists: requirements, adapters, memory or informers.

The owner records the decision as a Change before Iteration 1 starts (M0-05.R3).

## Corrections after review (M0-05.V4)

The Business Analyst's review ([REVIEW-V4.md](REVIEW-V4.md)) found five claims the evidence didn't fully support. None changed a finding or the recommendation. Corrected on 14 December 2026:

- Section 4 said both stacks used collations. Neither did; the wording now says what each did.
- Section 5 said D1 differed on 9 of 11 screens. It is 10 of 11, counting the requirement screen that moved address.
- Section 9 said A's first generation took about 8 minutes. It was about 9, as FINDINGS.md says.
- Section 1's AT-11 result and section 5's crash message had no record in the repository. AT-11 was run again on both stacks and the output kept in `results/*-at11.txt`, with the script as `tests/at11-browser.cjs`. The D2 and D3 upgrade attempts were run again and the error kept in `results/*-upgrade-error.txt`. Both gave the same result as before.
