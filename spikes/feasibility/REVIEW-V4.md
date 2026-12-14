# M0-05.V4: Requirements slice review and report review

- **Test:** [M0-05.V4](../../backlog/features/M0-05.md) (Inspection; verifies M0-05.R1 and M0-05.R3)
- **By:** business-analyst (`keep-requirements-technology-free`), played by a fresh AI agent session that wrote none of what it reviewed. The session that wrote the report and the change scenario only recorded the result.
- **Date:** 14 December 2026, after the report was merged ([Quorfee/Quorfee#207](https://github.com/Quorfee/Quorfee/pull/207)) and Change 0005 applied
- **Result:** **PASS WITH NOTES**

## Part 1: the requirements slice has no technology terms

Both versions of [`requirements/REQUIREMENTS.md`](requirements/REQUIREMENTS.md) were read: v1, as written in T1, and v2, after the change scenario. The two differ only by the change scenario: the title limit, the Rationale row, and "rationale" added to the change record and the requirement screen. A search for technology words (database, table, column, API, HTTP, JSON, field, string, integer, null, URL, browser, button, page, session, server, file, version, UTC, Markdown) found none in either version.

**No real leaks were found.** Each borderline term was judged by whether a user would say it:

| Term | Verdict | Why |
|---|---|---|
| "At most N characters" | Acceptable | A user says "the title can be at most 100 characters". No storage type or column size is named. |
| "Ignoring upper and lower case" | Acceptable | Plain words for what a person experiences. No collation or normalisation is named. |
| "The date and time it was added" | Acceptable | User language, not a data type. Time zone and precision are left open: a gap, already in FINDINGS.md, not a leak. |
| "The app" | Acceptable | Neutral. No form factor, product or platform. |
| "`REQ-` followed by a number, never reused" | Acceptable | A business rule about a reference people see, with no identity or sequence mechanism. |
| "Screens", "list", "one per row", "beside the detail", "save / cancel" | Acceptable | How people talk about any interface. No toolkit or control type. (See the notes.) |
| "Change record", "detail" | Acceptable | Avoids "audit table", "row" and "field" on purpose. |
| NEED-1, NEED-2 | Acceptable | What people experience, not "optimistic concurrency" or "locking". |
| "Stopped and started again", "upgraded to a new version" | Acceptable | No migrations, schemas or files. |
| "Signing in and permissions are out of scope" | Acceptable | No mechanism or provider. |
| A process involves "one or more actors" | Acceptable | A many-to-many link in domain terms, with no link table or key. |

[`tests/ACCEPTANCE_TESTS.md`](tests/ACCEPTANCE_TESTS.md) has no stack specifics either. It mentions "each stack's thin test adapter" as a mechanism, but names no stack, API, body format or status code.

## Part 2: the report covers M0-05.R3 and ends with go / adjust / stop

| Item in M0-05.R3 | Status | Report section |
|---|---|---|
| Test results for each stack | Covered | 1 (matches `results/*.json`) |
| Human interventions and their size | Covered | 2 |
| What the requirements had to express that wasn't anticipated | Covered | 3 |
| Where technology tried to leak into requirements | Covered | 4 (also meets M0-05.R1's "listed in the report") |
| Drift between two generation runs | Covered | 5 |
| Incidental differences in the change scenario, with and without decisions given back | Covered | 5 |
| Whether file storage met the non-functional need | Covered | 6 |
| Every limit that needed a choice, what an informer should have said, and who decides | Covered | 7 |
| Whether the format was a bottleneck, or pushed either stack down | Covered | 8 |
| AI cost and elapsed time | Covered | 9 |
| Recommendations for the requirements language and the adapter mechanism | Covered | 10 |

**Ending:** the report ends with a recommendation of **adjust**, and reminds the owner to record the decision as a Change. The owner did, in [Change 0005](../../changes/0005-feasibility-spike-decision.md).

## Claims the evidence didn't fully support

All five were minor, and none changed a finding or the recommendation. Each is now corrected or backed by evidence; see "Corrections after review" at the end of the [report](REPORT.md).

1. Section 4 said both stacks used collations. Neither did.
2. Section 5 said D1 differed on 9 of 11 screens. It is 10 of 11, counting the requirement screen that moved address.
3. Section 9 said A's first generation took about 8 minutes; FINDINGS.md says about 9.
4. The AT-11 pass had no record beyond prose. It was run again and the output kept in `results/*-at11.txt`.
5. The crash message for D2 and D3 pointed at a log outside the repository. The upgrade attempts were run again and the error kept in `results/*-upgrade-error.txt`.

The reviewer checked these claims and found them supported:

- every generation chose per-record conflicts;
- A blocks saves of the long-titled requirement while B allows them;
- the screens-identical counts for in place, D2 and D3;
- D2's and D3's failed upgrades;
- the token total and the cost and time ratio;
- the 45-minute wall-clock time;
- B's copy-then-swap writes;
- A's environment workarounds.

## Notes for the owner

- **The slice assumes a visual interface** ("screens", "row", "beside the detail"). That isn't a technology leak, and it's fine for the spike. When M4-01 designs the requirements language, it may want a way to describe what a person sees and does without assuming a screen, so voice or command-line apps aren't quietly ruled out ([ETHOS.md](../../ETHOS.md), principle 5: requirements "never quietly narrow the platforms an app can reach").
- **The slice's ambiguities are gaps, not leaks:** the granularity of "the same thing", time zone, and the person's name rules. The report already carries them as language recommendations, and Change 0005 added them to M4-01.
