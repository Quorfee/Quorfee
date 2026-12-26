# The tool server contract (`tool-server/1`)

- **Status:** Proposed, with the pull request that adds it. Changed only through a Change, like every contract.
- **Feature / Task:** M1-04 / M1-04.T1 (Quorfee/Quorfee#101); `change.request` and `log.query` by M2-06 / M2-06.T2 (Quorfee/Quorfee#106), through [Change 0015](../../changes/0015-change-and-log-commands-in-the-cli-and-tool-server-contracts.md); provisioning and apps in `project.create` by M2-07.T4 (Quorfee/Quorfee#289), through [Change 0023](../../changes/0023-apps-through-the-repository-adapter.md); `change.request` recorded through the repository adapter by M2-07.T5 (Quorfee/Quorfee#299), through [Change 0025](../../changes/0025-change-and-decision-steps-recorded-through-the-adapter.md); `purged` steps in `log.query`, and a purge's fields in a Change, by M2-09.T2 (Quorfee/Quorfee#284), through [Change 0028](../../changes/0028-purge-command-in-the-cli.md); `profile.set` by M2-02.T2 (Quorfee/Quorfee#111), through [Change 0032](../../changes/0032-profile-changes-through-a-change.md).
- **Implements:** [M2-06.R1](../../backlog/features/M2-06.md#m2-06r1-every-change-to-a-profile-or-rule-is-recorded) (`change.request`, `log.query`), [M1-04.R1](../../backlog/features/M1-04.md#m1-04r1-any-chat-client-can-drive-quorfee-through-published-tool-schemas), [M1-04.R2](../../backlog/features/M1-04.md#m1-04r2-only-authorised-callers-can-use-the-tools)
- **Drafted by:** an AI agent session, acting for the application developer role (`build-app`)
- **Schema:** [`tool-server.schema.json`](tool-server.schema.json) (JSON Schema, draft 2020-12): each tool's input under `$defs/inputs`, and the one result every tool returns. **Worked example:** [`examples/status.json`](examples/status.json)

Quorfee's **tool server** offers what Quorfee can do as tools that any chat client, bot or script can call ([ADR 0001](../../decisions/0001-core-and-cli-language.md): it ships in the same `quorfee` binary as the command line tool). This document is its contract: the tools, how a caller reaches them, how a caller is authenticated and authorised, and what every call returns. Quorfee's conformance tests drive the server through it alone (ADR 0001, rule 5).

## The tools

Every tool works on one suite repository: the one the server was started for (`quorfee serve --repository <folder>`, default the current folder). A tool's input is a JSON object, as `$defs/inputs/<tool>` in the schema says; what it returns is a `tool-server/1` result, as the schema's top level says.

| Tool | What it does | In this version |
|---|---|---|
| `status` | Says what is in the suite repository: the suite, the installed bundle and whether it is valid, whether a roll back is possible, and whether the profile is set up. Changes nothing | Available. The same report as `quorfee status` ([command line contract](../cli/README.md)) |
| `project.create` | Makes the server's folder a suite repository, as `quorfee init` does, with the bundle that ships beside `quorfee`, provisioned through the free, local repository adapter installed beside it and recorded as made by the caller. `name` and `id` as `init`'s flags. With `app: true`, makes an app inside the server's suite instead, as `quorfee init --app` does, owned by the caller | Available. A standalone app repository is another folder than the server's, so it is made with `quorfee init --app --suite` (M2-07.T4) |
| `profile.get` | Says whether the profile is set up, and gives the text of `profile.md` | Available. Reading the profile's fields comes with the profile's format (M2-02) |
| `profile.set` | Sets the suite's profile from the whole profile given (`profile`, as `profile.md` would hold it, in `profile/2`). When the profile isn't set up yet, it writes it, as the setup interview would, once it meets its contract and keeps every binding already there, and records it through the suite's repository adapter by the caller: an AI tool asks the interview's questions in its chat, then sets the profile. Once it is set up, it proposes the new profile as a Change, through the gate the profile names, as `quorfee profile --propose --file` does ([command line contract](../cli/README.md)), with `why` as the Change's why, and returns the Change and `profileChanges`, what it changes in plain English | Available. It proposes only, even when the profile says a change to it needs no approval: approving and applying are on the command line (decision 9) |
| `requirements.draft` | Drafts requirements for an app | `not-available`: it comes with requirements drafting (M5-01) |
| `change.request` | Asks for a change to the repository's profile, rules or other governed files: writes its Change record, `proposed`, and adds its first entry to the decision log, and records them through the suite's repository adapter, as `quorfee change --propose` does ([command line contract](../cli/README.md)). Whoever asks is the caller, by the name their token was made for. The result's `change` is the record | Available. Approving, rejecting and withdrawing are on the command line: deciding through chat comes once the hook can check that the caller holds the gate's responsibility (M3-01.T5) |
| `log.query` | Lists the decision log's entries, optionally only one kind of record or one id, each with its record's title, and verifies the log against its records. Changes nothing | Available. The same entries and checks as `quorfee log`; outcome `problems` when the log doesn't verify |

A tool that isn't available yet is still listed, with an input schema that takes any object, so a client sees every tool Quorfee will have. Calling it returns `not-available` and says which Feature brings it.

## Reaching the tools

Both ways in offer the same tools, the same results and the same authorisation.

### Model Context Protocol, over standard input and output

`quorfee serve` speaks the [Model Context Protocol](https://modelcontextprotocol.io) (MCP) over standard input and output: JSON-RPC 2.0 messages, one per line. A chat client starts it as a local server, for example with the command `quorfee serve --repository <suite folder>` and the environment variable `QUORFEE_TOKEN` set to the caller's token. The server runs until its standard input closes. It writes nothing to standard output that isn't a message; anything for people goes to standard error.

| Method | What it does |
|---|---|
| `initialize` | Agrees the protocol version and says the server offers tools. Versions `2025-06-18`, `2025-03-26` and `2024-11-05` are understood; asked for any other, the server answers with `2025-06-18` |
| `notifications/initialized` | Accepted, with no answer |
| `ping` | Answers with an empty result |
| `tools/list` | Lists every tool with its name, title, description and `inputSchema`, copied from the schema's `$defs/inputs`. From `2025-06-18`, each also has an `outputSchema`: the schema's `$defs/result` |
| `tools/call` | Calls a tool with `name` and `arguments`. The result's `content` holds the `tool-server/1` result as JSON text; from `2025-06-18` it is also the `structuredContent`. `isError` is true when the outcome isn't `done` |

`initialize`, `notifications/initialized` and `ping` need no caller. Every other method needs one (see **Authentication**). Errors are JSON-RPC errors, with the `tool-server/1` result as their `data` where there is one:

| Code | When |
|---|---|
| -32700 | A line isn't JSON |
| -32600 | A message isn't a JSON-RPC 2.0 request or notification. Batches are refused here |
| -32601 | The method isn't one the server has |
| -32602 | `tools/call` names no tool Quorfee has, or its `arguments` aren't an object |
| -32001 | The caller isn't authenticated (outcome `unauthenticated`) |
| -32003 | The caller may not use the tools (outcome `forbidden`) |
| -32603 | An unexpected failure (outcome `error`) |

### The chat endpoint: JSON over HTTP, on this machine only

`quorfee serve --http` listens on `http://localhost:<port>/`, port 47100 unless `--port <number>` names another, and answers only requests from this machine's loopback address, sent to `localhost`. It is for bots and scripts that don't speak MCP. It runs until it is stopped.

| Request | Answer |
|---|---|
| `GET /tools` | `200`, with `{"format": "tool-server/1", "tools": [...]}`: each tool's `name`, `title`, `description`, `inputSchema` and `outputSchema`, as `tools/list` gives them |
| `POST /tools/<tool>` | The body is the tool's input as a JSON object, sent as `application/json` with a `Content-Length`. An empty body, with `Content-Length: 0`, is `{}`. `200` with the `tool-server/1` result, whatever the tool's outcome |

Every request needs `Authorization: Bearer <token>`. The other status codes, each with a `tool-server/1` result as the body:

| Status | When |
|---|---|
| `400` | The body isn't a JSON object, isn't `application/json`, or the input doesn't meet the tool's schema (outcome `usage`) |
| `401` | No token, or a token the server doesn't know (outcome `unauthenticated`), with `WWW-Authenticate: Bearer` |
| `403` | A caller who may not use the tools (outcome `forbidden`); a request from another machine; or a request whose `Host` isn't `localhost:<port>`, which a web page could otherwise send through DNS rebinding. Some systems' listeners refuse a request with another `Host` themselves, with a `404` and no body |
| `404` | No such tool or path (tool `none`) |
| `405` | Another method on a known path |
| `413` | A body over 1 MiB |
| `500` | An unexpected failure (outcome `error`) |

A `POST` without a `Content-Length` may be refused by the system's listener itself, with a `411` and no `tool-server/1` body.

The server sends no cross-origin headers, so a web page can't read its answers or send it a token.

## Authentication

**Every call is authenticated with a caller token** (M1-04.R2). A token is a long random secret that `quorfee token --name <name>` makes for one named caller and shows once ([command line contract](../cli/README.md)). Quorfee keeps only a hash of it, never the token, in `callers.json` in Quorfee's folder for this account on this machine (see **Where Quorfee keeps its files**), never in a repository. `quorfee token --revoke <name>` withdraws it.

- **Over MCP**, the caller's token is the `QUORFEE_TOKEN` environment variable the client starts `quorfee serve` with. It is read once, when the server starts, and checked on every call.
- **Over HTTP**, each request carries its own, as `Authorization: Bearer <token>`.

A missing or unknown token is refused as `unauthenticated`, and the call does nothing.

## Authorisation

**Every call passes one authorisation hook** before any tool runs. It decides from the caller and the tool. Until roles exist (M3-01), it allows the **owner** only: the caller made when there was no owner on this machine, which is the first caller, or the first made after the owner's token was withdrawn. Withdrawing the owner's token never makes an existing caller the owner. Any other caller is refused as `forbidden`, with the code `not-owner`. M3-01.T5 (Quorfee/Quorfee#240) extends the same hook, so it checks that the caller's role holds the responsibility the tool needs.

## The access log

**Every authenticated or refused call is logged**, allowed or not, as one JSON object per line in `access.log`, beside `callers.json`: when (`time`, UTC), how (`transport`: `mcp` or `http`), who (`caller`, the caller's name, or `null` when unauthenticated), what (`request`: the method, or `tools/call <tool>`, or the HTTP method and path), the hook's `decision` (`allowed`, `unauthenticated` or `forbidden`) and, for a call that ran, the tool's `outcome`. The log never holds a token, a tool's input or anything from the suite. A request refused before its token is read, because it came from another machine or to another `Host`, is logged with `caller` `null` and decision `forbidden`. It grows until the owner clears it.

## Outcomes

| Outcome | Meaning |
|---|---|
| `done` | The tool did what was asked |
| `problems` | `status` found problems, or `log.query` found that the log doesn't verify, each listed |
| `refused` | The tool refused before anything was written, for a reason each problem gives |
| `usage` | The input doesn't meet the tool's schema. Nothing was done |
| `failed` | The tool failed part-way and put things back as they were |
| `not-available` | The tool, or what its input asks for, isn't available in this version |
| `unauthenticated` | No caller token, or one the server doesn't know |
| `forbidden` | The authorisation hook refused the caller |
| `error` | An unexpected failure. The problem says where the log is |

Nothing a result says names the language the server is written in (ADR 0001, rule 4).

## Where Quorfee keeps its files

`callers.json` and `access.log` are in a `quorfee` folder in the account's application data folder: `%APPDATA%\quorfee` on Windows, and `$XDG_CONFIG_HOME/quorfee` or `~/.config/quorfee` elsewhere. The `QUORFEE_HOME` environment variable names another folder. On systems with file permissions, both files can be read and written by their owner only. Neither belongs in a repository, and both are local to this account on this machine.

## Decisions made beyond the requirements

Recorded so the next change reads them rather than re-deciding them ([CONSISTENCY.md](../../CONSISTENCY.md)):

1. **MCP over standard input and output, and a local JSON endpoint over HTTP** (the owner's choices, 15 December 2026). MCP is an open protocol that chat clients already speak; standard input and output need no network port. The HTTP endpoint is for bots and scripts, and later the browser way in (M5-07). It listens on this machine only.
2. **Caller tokens, kept hashed outside every repository** (the owner's choice, 15 December 2026). There is no profile yet to say who the owner is (M2-02), so the caller made when a machine has no owner is the owner. Anyone who can change Quorfee's folder for that account can already act as its owner, so that folder is what protects token management.
3. **One result format for every tool**, like the command line's `cli/1`, so a client reads every answer the same way. Its fields match `cli/1`'s where they mean the same thing.
4. **Every tool works on the server's one repository.** A caller can't name a folder, so the server never reaches outside the suite it was started for.
5. **Tools that aren't available yet are listed.** Their names are fixed by M1-04 now, and they answer `not-available` until the Feature that defines each one's input, as the command line does with exit code 4.
6. **Listing the tools needs a caller too**, over both ways in, so nothing but the handshake answers an unknown caller. The schemas are public in this contract anyway; this keeps the rule simple: every call is authenticated.
7. **Refused callers are JSON-RPC errors over MCP**, not tool results. A refusal is about the caller, not about the tool's work, so a client shows it as a connection problem rather than handing it to a model.
8. **The input checks cover what the schema's inputs use**: an object, its required and known properties, their types, string lengths, patterns and allowed values, and for a list of strings, its least number of items and each item (lists, `required`, `enum` and `pattern` added by M2-06.T2). Anything else in the input is refused. The core has no general JSON Schema validator (core decision 1: no packages), and the conformance tests check the published schemas with a full one.
9. **`change.request` proposes only** (M2-06.T2). Neither way in can yet check that whoever decides holds the gate's responsibility: that needs the profile (M2-02) and the hook's responsibility checks (M3-01.T5). On the command line, a decision is taken in the repository by whoever then commits it; through chat it would be a tool call made on someone's behalf. So deciding through chat waits for the hook, and proposing, which needs no gate, is offered now.
10. **One query tool for the whole log**, rather than one per kind of record, since one chain covers every governance step ([decision contract](../decision/README.md), decision 3).
11. **`project.create` records the suite or app as made by the caller**, as the token names them, since the tool server has no `--by`; and makes an app only inside its own suite, since it works on one folder and never writes outside it (M2-07.T4).
12. **Purging has no tool** (M2-09.T2). What to purge would pass through the caller, and often an AI provider's conversation, which is one more copy that no purge reaches. It is purged on the command line, `quorfee purge`, with the text on standard input; `log.query` shows its `purged` steps.
13. **`profile.set` takes the whole profile** (M2-02.T2), not one field at a time, so the caller sees exactly what will be proposed, the same canonical text the command line proposes, and one call is one Change. Setting up a profile that isn't set up yet needs no Change, as the interview needs none (profile contract, rule 3), so `profile.set` writes it then, recorded as made by the caller.
