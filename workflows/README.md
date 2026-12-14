# `workflows/`

The default workflow patterns, written in M3-03. Gates name responsibilities, never roles.

- **May depend on:** `contracts/`, and responsibilities by id.
- **Must never depend on:** `core/`, `adapters/`, any role id, or `samples/`.

The rule is [ADR 0008](../decisions/0008-quorfee-repository-layout.md)'s, and `scripts/layout/check_layout.py` checks it on every change.
