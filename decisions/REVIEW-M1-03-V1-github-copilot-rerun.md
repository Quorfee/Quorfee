# M1-03.V1 (GitHub Copilot half, re-run): the prompt names the pack

- **Test:** [M1-03.V1](../backlog/features/M1-03.md#m1-03r1-one-prompt-configures-a-repository-on-at-least-two-ai-platforms) (Demonstration; verifies M1-03.R1). GitHub Copilot only. The first run is [REVIEW-M1-03-V1-github-copilot.md](REVIEW-M1-03-V1-github-copilot.md); the Claude Code half was recorded on the Feature's issue (Quorfee/Quorfee#13).
- **Why a re-run:** the first run gave Copilot only the bare prompt and no `quorfee` command. The Claude Code half was given the path to the generated pack and had `quorfee` on the PATH. The owner chose to judge both halves the same way and re-run Copilot under the Claude Code half's conditions.
- **Run by:** the owner, by hand, in GitHub Copilot Chat in Visual Studio Code (agent mode), on Windows. Recorded by an agent session that built none of M1-03.
- **Date:** 18 December 2026
- **Result: PASS, with one deviation for the owner to accept.** The repository ended up configured, and Copilot did the expected steps itself once it could run `quorfee`. But it took more than one prompt, because `quorfee` wasn't on the PATH of Copilot's terminal (see [Deviation](#deviation)).

## What was run

1. The packs were generated from `main` at 07c3c44 into `dist/ai-tool`, and the `quorfee-win-x64` binary from a green native build was downloaded.
2. A new empty repository, `E:\quorfee-test`, was opened in Visual Studio Code and trusted.
3. One prompt: *"Pull in the Quorfee stack. The instruction pack for this tool is at `E:\repos\Quorfee\dist\ai-tool\github-copilot`"*. It was sent twice, because Copilot gave no answer the first time.
4. The [transcript](REVIEW-M1-03-V1-github-copilot-rerun-transcript.md) was kept.

## Observations

| Check | Result |
|---|---|
| Copilot read the pack from the path in the prompt | Yes: `.vscode/mcp.json` and `.github/copilot-instructions.md` |
| Copilot checked for `quorfee` before changing anything | Yes. It wasn't found, so Copilot stopped, changed nothing, and asked. It refused to install `quorfee` or the .NET SDK without approval, as the pack says |
| `quorfee --non-interactive init` run | Yes, once Copilot was given the binary's full path. It created `.quorfee/`, `suite.md`, `profile.md` and the suite's folders |
| Pack files copied without overwriting anything | Yes: `.vscode/mcp.json` and `.github/copilot-instructions.md`; neither existed before. Copilot offered to change `mcp.json` to the binary's full path and was told to leave it as copied |
| `quorfee status` reported in plain words | Yes: a valid suite named after the folder, the bundle installed and valid, and the profile still to be set up by the setup interview |
| Caller token and tool server | Not part of this Test. Copilot explained the token step correctly (make it in your own terminal, don't paste it) and was told to skip it |

## Deviation

M1-03.V1 asks for one prompt. Here the person answered three questions after the prompt, all about where `quorfee` was: "it's in a path under E:\repos\Quorfee", then "1." (install .NET), then "go with option 2" and the binary's path. None of the answers told Copilot what to do with the stack. Once it had the path, Copilot ran `init`, copied the pack and ran `status` with no further prompt.

The questions arose because the Test's setup wasn't fully in place: `quorfee` was on the PATH of the owner's own PowerShell, but not of Copilot's agent terminal. So this run shows the pack takes Copilot from the prompt to a configured repository, and it shows Copilot stopping correctly when the command is missing. It doesn't show the single prompt on its own. The owner either accepts this as meeting M1-03.R1, or asks for one more run with `quorfee` on the system PATH and Visual Studio Code restarted, so that its terminal picks the PATH up.

## Prerequisites found

These were needed on Windows and aren't written down anywhere yet. They're passed on for the quick-start (M1-05):

- **Python**, to generate the packs with `scripts/packs/build_packs.py`, or a ready-made pack.
- **Workspace trust:** the new repository's folder must be trusted, so Restricted Mode is off and agent mode can run commands.
- **Reading outside the workspace:** Visual Studio Code asks for approval before Copilot reads a folder outside the workspace, such as the pack's folder in another tree.
- **`quorfee` on the agent's PATH:** Copilot's terminal doesn't inherit a PATH change made after Visual Studio Code started, and `code .` reuses a running window. Restart Visual Studio Code completely after adding `quorfee` to the PATH.
