# Instruction pack: Claude Code

An adapter for the AI tool capability ([contract](../../../contracts/capabilities/ai-tool/README.md)). Feature M1-03, Task M1-03.T1.

Claude Code reads a repository's instructions from `CLAUDE.md` at the repository's root, in every session. This pack has one template, [`pack/CLAUDE.md`](pack/CLAUDE.md), which holds nothing but the placeholder, so the generated file is the single source as it is.

| Template | Generated file, from the repository's root | Read by the platform |
|---|---|---|
| `pack/CLAUDE.md` | `CLAUDE.md` | At the start of every session |

The templates in `pack/` are licensed MIT No Attribution, because they are copied into owners' repositories; this README takes the MPL 2.0, like the rest of the adapter. The pack is generated with every other instruction pack, from the one source. This adapter has no program and no tests of its own: the pack builder's tests generate it and check it.
