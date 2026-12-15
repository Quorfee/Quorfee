# Instruction pack: GitHub Copilot

An adapter for the AI tool capability ([contract](../../../contracts/capabilities/ai-tool/README.md)). Feature M1-03, Task M1-03.T1.

GitHub Copilot reads a repository's custom instructions from `.github/copilot-instructions.md`, for its chat and its coding agent. This pack has one template, [`pack/.github/copilot-instructions.md`](pack/.github/copilot-instructions.md), which holds nothing but the placeholder, so the generated file is the single source as it is.

| Template | Generated file, from the repository's root | Read by the platform |
|---|---|---|
| `pack/.github/copilot-instructions.md` | `.github/copilot-instructions.md` | With chat requests and coding agent tasks in the repository |

The templates in `pack/` are licensed MIT No Attribution, because they are copied into owners' repositories; this README takes the MPL 2.0, like the rest of the adapter. The pack is generated with every other instruction pack, from the one source. This adapter has no program and no tests of its own: the pack builder's tests generate it and check it.
