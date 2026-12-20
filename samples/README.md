# `samples/`

The sample domains, as test data only: `golf-society/` and `business-analysis/` (M4-07), and the test profiles under `profiles/` (reference profiles A and B: [ADR 0011](../decisions/0011-reference-technology-profiles.md)). Examples illustrate; they never specify.

[`requirements-language-trace.md`](requirements-language-trace.md) traces each construct of the requirements language to the sample requirement that needs it (M4-01.R2); M4-07 includes each of those requirements in its sample set.

Each sample domain lists its distinctive terms in `<domain>/terms.txt`, one per line (`#` starts a comment). The dependency-rule check fails if one of them appears in `core/`, `contracts/`, `roles/`, `skills/`, `workflows/` or `templates/`. List only terms that belong to the domain, not words Quorfee itself uses: the business analysis sample shares vocabulary with Quorfee's own concepts.

- **May depend on:** `contracts/`. The test profiles in `profiles/` name adapter ids and their pinned versions, as data.
- **Must never depend on:** any code in `core/` or `adapters/`. Nothing depends on `samples/` except as test input.

The rule is [ADR 0008](../decisions/0008-quorfee-repository-layout.md)'s, and `scripts/layout/check_layout.py` checks it on every change.
