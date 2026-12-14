# `templates/`

The templates the bundle installs, such as an empty profile or a Change record.

- **May depend on:** `contracts/`.
- **Must never depend on:** `core/`, `adapters/` or `samples/`.

The rule is [ADR 0008](../decisions/0008-quorfee-repository-layout.md)'s, and `scripts/layout/check_layout.py` checks it on every change.
