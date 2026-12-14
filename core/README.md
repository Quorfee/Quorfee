# `core/`

Quorfee's engine, CLI and tool server, with their unit tests. Written in .NET ([ADR 0001](../decisions/0001-core-and-cli-language.md)), which never leaks out of this folder.

- **May depend on:** `contracts/`. Its tests may read `samples/` as test input.
- **Must never depend on:** `adapters/`, `roles/`, `skills/`, `workflows/`, `templates/`, or any adapter id or role id. It finds adapters through capability bindings and gates through responsibilities. It never ships anything from `samples/`.

The rule is [ADR 0008](../decisions/0008-quorfee-repository-layout.md)'s, and `scripts/layout/check_layout.py` checks it on every change.
