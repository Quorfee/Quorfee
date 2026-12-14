# `adapters/`

Reference adapters, one folder each: `adapters/<capability>/<adapter-name>/`, each with its own tests ([ADR 0003](../decisions/0003-adapter-mechanism.md)). An adapter may be written in any language and runs out of process. Instruction packs for AI tools are adapters too, under `adapters/ai-tool/`.

- **May depend on:** `contracts/`, and each adapter only on itself. Its tests may read `samples/` as test input.
- **Must never depend on:** `core/`, any other adapter, `roles/`, `skills/` or `workflows/`. It never ships anything from `samples/`.

The rule is [ADR 0008](../decisions/0008-quorfee-repository-layout.md)'s, and `scripts/layout/check_layout.py` checks it on every change.
