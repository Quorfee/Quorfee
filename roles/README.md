# `roles/`

The default role manifests ([ADR 0005](../decisions/0005-roles-and-responsibilities-format.md)), written in M3-01.

- **May depend on:** `contracts/`, and `skills/` by id.
- **Must never depend on:** `core/`, `adapters/` or `samples/`.

The rule is [ADR 0008](../decisions/0008-quorfee-repository-layout.md)'s, and `scripts/layout/check_layout.py` checks it on every change.
