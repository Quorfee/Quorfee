# Instruction pack: Claude Code

An adapter for the AI tool capability ([contract](../../../contracts/capabilities/ai-tool/README.md)). Feature M1-03, Task M1-03.T1.

Claude Code reads a repository's instructions from `CLAUDE.md` at the repository's root, in every session. Its instructions come from one template, [`pack/CLAUDE.md`](pack/CLAUDE.md), which holds nothing but the placeholder, so the generated file is the single source as it is. A second template, [`pack/.mcp.json`](pack/.mcp.json), sets up Quorfee's tool server as a project MCP server (M1-03.T2).

| Template | Generated file, from the repository's root | Read by the platform |
|---|---|---|
| `pack/CLAUDE.md` | `CLAUDE.md` | At the start of every session |
| `pack/.mcp.json` | `.mcp.json` | When a session starts; Claude Code asks the person to approve the server the first time |

**The tool server.** `.mcp.json` runs `quorfee serve --repository "${CLAUDE_PROJECT_DIR:-.}"`, because Claude Code passes the project's folder in `CLAUDE_PROJECT_DIR` rather than promising to start the server there. The token comes from the person's environment: `QUORFEE_TOKEN` is passed as `${QUORFEE_TOKEN:-}`, so the file never holds it. Set it in the shell Claude Code is started from. If it isn't set, the server starts with no token, says so, and refuses every call as `unauthenticated`, rather than Claude Code passing the unexpanded text.

The templates in `pack/` are licensed MIT No Attribution, because they are copied into owners' repositories; this README takes the MPL 2.0, like the rest of the adapter. The pack is generated with every other instruction pack, from the one source. This adapter has no program and no tests of its own: the pack builder's tests generate it and check it.
