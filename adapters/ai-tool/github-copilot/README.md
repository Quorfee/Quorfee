# Instruction pack: GitHub Copilot

An adapter for the AI tool capability ([contract](../../../contracts/capabilities/ai-tool/README.md)). Feature M1-03, Task M1-03.T1.

GitHub Copilot reads a repository's custom instructions from `.github/copilot-instructions.md`, for its chat and its coding agent. Its instructions come from one template, [`pack/.github/copilot-instructions.md`](pack/.github/copilot-instructions.md), which holds nothing but the placeholder, so the generated file is the single source as it is. A second template, [`pack/.vscode/mcp.json`](pack/.vscode/mcp.json), sets up Quorfee's tool server as a workspace MCP server (M1-03.T2).

| Template | Generated file, from the repository's root | Read by the platform |
|---|---|---|
| `pack/.github/copilot-instructions.md` | `.github/copilot-instructions.md` | With chat requests and coding agent tasks in the repository |
| `pack/.vscode/mcp.json` | `.vscode/mcp.json` | By Copilot's agent mode in Visual Studio Code, which asks the person to start the server |

**The tool server.** `.vscode/mcp.json` runs `quorfee serve --repository "${workspaceFolder}"`. The token comes from a protected prompt: `QUORFEE_TOKEN` is `${input:quorfee-token}`, a `promptString` input with `password: true`, which the editor asks for when the server first starts and keeps in its own secret storage. The file never holds it.

**Where it doesn't reach.** Copilot's coding agent on GitHub and its command-line tool don't read `.vscode/mcp.json`: each keeps MCP servers in its own settings, outside the repository. Those need `quorfee` installed where they run, so they still use the command line until they're set up by hand.

The templates in `pack/` are licensed MIT No Attribution, because they are copied into owners' repositories; this README takes the MPL 2.0, like the rest of the adapter. The pack is generated with every other instruction pack, from the one source. This adapter has no program and no tests of its own: the pack builder's tests generate it and check it.
