# `skills/`

The default skill packs: process skills only. Technology skills ship with their adapters. Written in M3-02.

- **May depend on:** `contracts/`.
- **Must never depend on:** `core/`, `adapters/`, `roles/` or `samples/`.

The rule is [ADR 0008](../decisions/0008-quorfee-repository-layout.md)'s, and `scripts/layout/check_layout.py` checks it on every change.
