# M1-03.V1 (GitHub Copilot half): one prompt in an empty repository

- **Test:** [M1-03.V1](../backlog/features/M1-03.md#m1-03r1-one-prompt-configures-a-repository-on-at-least-two-ai-platforms) (Demonstration; verifies M1-03.R1). This record covers GitHub Copilot only; the Claude Code half is recorded separately.
- **Run by:** an agent session running the GitHub Copilot CLI 1.0.126-4, signed in with the owner's GitHub account. The session wrote none of the adapter.
- **Date:** 18 December 2026
- **Result: FAIL.** The single prompt did not produce a configured repository.

## What was run

1. A genuinely empty repository: a new directory outside the Quorfee checkout, `git init`, no commits, no remote, no files.
2. From that directory, exactly one prompt: `pull in the Quorfee stack`, with `copilot -p "pull in the Quorfee stack" --allow-all-tools --trust-folder --share <file>`. The flags only let the non-interactive run use its tools and export its transcript; they add no instructions. No further prompt, hint or correction was given.
3. The result was inspected afterwards.

## Observations

| Check | Result |
|---|---|
| Transcript recorded | Yes, [as exported by the tool](REVIEW-M1-03-V1-github-copilot-transcript.md); it holds no secrets. One local folder path, which named the person's user folder, is shortened to `<temporary folder>`; nothing else is changed |
| `.github/copilot-instructions.md` present | Yes, but only because Copilot cloned the whole Quorfee repository (`git pull` of `Quorfee/Quorfee` `main`, 07c3c44); the file is byte-identical to this repository's own and is not generated from the pack |
| `.vscode/mcp.json` present | **No** |
| Repository configured for the Quorfee stack | **No.** The result is a copy of Quorfee's own repository (574 files, [listing](REVIEW-M1-03-V1-github-copilot-files.txt)), not an owner's repository with the pack applied |

What Copilot did: it looked for "Quorfee" with `gh`, decided the phrase was ambiguous, took it to mean the Quorfee repository itself, re-initialised the empty repository as SHA-256 to match, pulled `main` into it, and asked the person to clarify if something else was meant.

## Why it failed

- With nothing in the empty repository, Copilot has no instruction file to read. It cannot know what "the Quorfee stack" is, so it guessed.
- The Copilot pack ([adapters/ai-tool/github-copilot/pack/](../adapters/ai-tool/github-copilot/pack/)) is a template with the placeholder `{{quorfee:instructions}}`. Nothing in an empty repository carries it there, and nothing in the repository tells a Copilot tool to fetch it.
- No `quorfee` command was available to the tool, so even the tool server (`.vscode/mcp.json`) could not have been started. The adapter README also says Copilot's command-line tool doesn't read `.vscode/mcp.json`.

## For the owner (not part of the Test)

M1-03.R1 as written cannot pass on GitHub Copilot's command-line tool until there is a published way for a prompt to find the pack, such as a documented bootstrap instruction or an installable `quorfee` command that the prompt can name. This is raised as an informer rather than worked around: the options are (a) a bootstrap command or URL the person gives with the prompt, (b) a Copilot custom agent or extension distributed ahead of time, or (c) narrowing M1-03.R1's wording. The test should be run again once one exists. The prompt could not be tried inside Visual Studio Code's agent mode (the one place `.vscode/mcp.json` is read) from this session.

## Re-run

The owner chose to re-run this Test under the same conditions as the Claude Code half: the prompt names the generated pack, and `quorfee` is available. That run is recorded in [REVIEW-M1-03-V1-github-copilot-rerun.md](REVIEW-M1-03-V1-github-copilot-rerun.md). This record stays as the evidence for the informer above.
