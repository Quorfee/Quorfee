# The AI tool capability: instruction packs

- **Status:** Proposed, with the pull request that adds it. Changed only through a Change, like every contract.
- **Feature / Task:** M1-03 / M1-03.T1 (Quorfee/Quorfee#100); the tool server set-up added by M1-03.T2 (Quorfee/Quorfee#251)
- **Implements:** [M1-03.R1](../../../backlog/features/M1-03.md#m1-03r1-one-prompt-configures-a-repository-on-at-least-two-ai-platforms), [M1-03.R2](../../../backlog/features/M1-03.md#m1-03r2-supporting-a-new-ai-platform-needs-only-a-new-adapter), [M1-03.R3](../../../backlog/features/M1-03.md#m1-03r3-every-instruction-pack-starts-with-the-two-rules)
- **Drafted by:** an AI agent session, acting for the application developer role (`build-app`)
- **The single source:** [`instructions.md`](instructions.md)

The **AI tool** is the tool the owner switches Quorfee on from: a chat app, a command-line agent or a bot ([ADR 0007](../../../decisions/0007-ai-provider-abstraction.md)). It is a capability like any other, so each AI development platform is met by an adapter. That adapter is an **instruction pack**: the platform's own instruction files, at the paths where the platform looks for them, telling it to use the Quorfee stack and where the bundle is.

This document is the contract every instruction pack meets: what the packs say, and how a pack for one platform is made from that one source. It is how an AI tool finds Quorfee, not how Quorfee calls a model, which is the AI provider capability ([ADR 0007](../../../decisions/0007-ai-provider-abstraction.md)).

## One source, thin adapters

What every pack says is written once, in [`instructions.md`](instructions.md). It names no AI platform and no technology, only Quorfee's own command line tool ([`cli/1`](../../cli/README.md)), its tool server ([`tool-server/1`](../../tool-server/README.md)) and the installed bundle ([`bundle/1`](../../bundle/README.md)). It covers:

1. **The two rules, first:** examples are not specifications, and requirements stay free of technology (M1-03.R3).
2. **Pulling in the Quorfee stack:** what to do when the person asks, so one prompt configures the repository (M1-03.R1).
3. **Quorfee's tools:** using the tool server's tools where one covers the task, how the caller's token is handled, and what each refusal means.
4. **Working in the repository:** where the suite's own choices are, what never to edit, and the rules every role keeps.

An **instruction pack adapter** adds only what its platform needs: a folder of templates, one per file the platform reads, each at the path the platform reads it from, relative to the repository's root. Each pack has one settings file, in its platform's own format, that starts `quorfee serve` for the repository and passes it `QUORFEE_TOKEN` from the platform's own handling of secrets: a reference such as `${...}`, never a value. Adding a platform is adding an adapter with its templates, and nothing else changes (M1-03.R2).

## A template

- **A template is a UTF-8 text file with `LF` line endings.** No links, and no binary files.
- **The placeholder** `{{quorfee:instructions}}` marks where the source goes. Every pack has at least one template that holds it. A template that holds it holds it once.
- **Nothing comes before the placeholder** except, optionally, front matter: a block that opens with a `---` line on the template's first line and closes with the next `---` line, for platforms that read settings from one. Whitespace between them is allowed. So every instruction file in a pack starts with the two rules.
- **A template without the placeholder** is copied as it is, for a platform that needs a further file, such as a settings file.

## A generated pack

Generating a pack copies every template to the same path, replacing the placeholder with the source. When the placeholder is alone on its line, the line is replaced by the source, which ends with one line break. Otherwise, the placeholder is replaced by the source without its final line break.

A pack is valid when:

1. it has a file for every template of its adapter, and no other file;
2. every file that came from a template holding the placeholder starts, after any front matter, with the source's title and then the two rules, as the source's first two list items;
3. every file is UTF-8 with `LF` line endings.

Generation is all or nothing: if any adapter's templates break a rule, no pack is generated, and every problem is named.

## Using a pack

The owner, or whoever sets up the suite, gives their AI tool one prompt, such as "pull in the Quorfee stack", with where the pack for their platform is. The tool reads the pack's instructions and follows **Pulling in the Quorfee stack**: it checks Quorfee's command line tool is there, runs `quorfee init`, copies the pack's files into the repository without overwriting any, and reports `quorfee status`. It then asks the person to make their own caller token, in their own terminal, and says how the pack's settings pass it to the tool server. From then on, the platform reads the instructions from the repository by itself, and starts the tool server when the person allows it.

The pack's files sit at the fixed paths their platform needs, outside `.quorfee/`, as [ADR 0009](../../../decisions/0009-suite-and-app-repository-layouts.md) allows for "files a tool needs at its own fixed path, placed by their adapters".

**Where the packs come from.** Every release of Quorfee ships the instruction packs beside the bundle, generated from the same source at the same time (M10-03). The starter (M2-08) stays free of adapters, so the packs are offered beside it, never inside it, and the starter says where they are. The owner takes the pack for the AI tool they use.

## Decisions made beyond the requirements

Recorded so the next change reads them rather than re-deciding them ([CONSISTENCY.md](../../../CONSISTENCY.md)):

1. **The single source is a contract.** Each adapter may depend only on itself and on contracts ([ADR 0008](../../../decisions/0008-quorfee-repository-layout.md)), so the text every pack shares lives here, as what the AI tool capability must convey. Because it is under contracts, the bundle carries it too.
2. **No manifest for an instruction pack adapter yet.** The adapter manifest is M4-03's to define ([ADR 0003](../../../decisions/0003-adapter-mechanism.md)). Until then an instruction pack adapter is its folder of templates, found by convention, and its id is its folder's name.
3. **"Starts with the two rules" allows the source's title and front matter before them.** The title names the two rules ("two rules first"), and some platforms read settings from front matter, which must come first. Nothing else may come before the rules.
4. **Pulling in asks before overwriting.** An existing instruction file is the owner's, so the pack never replaces it quietly: the AI tool asks the person, with the three choices.
5. **Pulling in never installs `quorfee` by itself.** If the command line tool is missing, the AI tool stops and says so, rather than installing or substituting something without the person's say ([INFORMED_CHOICE.md](../../../INFORMED_CHOICE.md)).
6. **`init` runs with `--non-interactive`**, because the AI tool, not the person, is at the command line. The profile interview (M2-01) will need its own way to reach the person through the AI tool.
7. **The packs are MIT No Attribution** (the owner's choice, 15 December 2026). The source and every adapter's templates are copied into owners' repositories, so what they make carries no conditions, as with the bundle's templates ([ADR 0012](../../../decisions/0012-licensing-and-embedding.md)). The source is the one file under contracts with a licence other than MPL 2.0, so it has an `instructions.md.license` file beside it that says so, which the bundle carries with it.
8. **The packs ship beside the bundle and the starter, never inside them** (the owner's choice, 15 December 2026). Both hold no adapter (M1-01.R3, M2-08.R1), and an instruction pack is an adapter, so it is offered next to them in each release.
9. **The token never passes through the AI tool.** The person makes it with `quorfee token`, in their own terminal, and gives it to their platform's own secret handling: their environment, or a protected prompt the platform keeps. The AI tool never asks for it, never runs `quorfee token` for them and never writes it into the repository, because whatever passes through a conversation is sent to the AI provider (M1-03.T2).
10. **The settings start the server over standard input and output, for the repository the platform has open.** That's the Model Context Protocol every platform here speaks. The repository is passed with `--repository`, from the platform's own variable for the open folder, because a platform needn't start the server in that folder.
11. **A settings file already in the repository gets Quorfee's entry added**, if the person chooses that, beside the entries already there, so their other servers keep working.
