# `conformance/`

Black-box tests of the CLI and tool server, driven only through their contracts, so a rewrite of the core is proved by passing them untouched ([ADR 0001](../decisions/0001-core-and-cli-language.md), rule 5). Language-neutral fixtures, with a runner outside `core/`. Grown with M1-02 and M1-04.

- **May depend on:** `contracts/`, `samples/` as test input, and the built CLI as a black box.
- **Must never depend on:** `core/`'s source, or `adapters/`.

The rule is [ADR 0008](../decisions/0008-quorfee-repository-layout.md)'s, and `scripts/layout/check_layout.py` checks it on every change.
