# Quorfee demo script

A five-minute demonstration of switching Quorfee on from an AI tool, for showing it to other people. It is the [quick start](QUICKSTART.md)'s path, with the slow parts done beforehand and something to say at each step.

> Written for M1-05 (Task M1-05.T1). Owned by the Architect role; the support-users responsibility. Quorfee is version 0, alpha: show it as work in progress ([README.md](../README.md)).

## The point to make

Quorfee is switched on from the AI tool you already use, with one prompt. The tool does the setting up, following Quorfee's instructions, and stops to ask rather than guess. Nothing in the result names a technology: that is chosen later, at suite level.

## Before the demo

Do these beforehand, following the [quick start](QUICKSTART.md). They take longer than the demo, and nobody needs to watch them.

- [ ] `quorfee` is on the PATH (quick start, step 1), and `quorfee --version` works in a **new** terminal.
- [ ] The instruction packs are generated (quick start, step 2), and you have the full path of your AI tool's **pack folder**, inside the Quorfee checkout, ready to paste ([the three folders](QUICKSTART.md#the-three-folders)).
- [ ] Your AI tool is installed, signed in and started from after the PATH change. For Visual Studio Code, quit it completely once after changing the PATH.
- [ ] A new, empty **suite folder** for the demo, outside the Quorfee checkout and made a repository with your version control, is open in your AI tool. In Visual Studio Code, the suite folder is trusted and the Chat view is in **Agent** mode.
- [ ] A second terminal is open in the suite folder, for showing the result.
- [ ] You have run the demo once on this machine, in another empty suite folder, so approvals the tool remembers are already given and nothing surprises you.

## The demo

| Time | Do | Say | They should see |
|---|---|---|---|
| 0:00 | Show the empty folder: `ls -a` (PowerShell: `Get-ChildItem -Force`) | "An empty repository. No framework, no templates, no technology chosen." | Nothing but the version control's own folder |
| 0:30 | Paste the prompt: *"Pull in the Quorfee stack. The instruction pack for this tool is at `<pack folder>`"*, with the pack folder's full path, such as `E:\repos\Quorfee\dist\ai-tool\github-copilot` | "One prompt, in plain words, in the AI tool I already use. The pack tells it how Quorfee works." | The tool reading the pack's files |
| 1:00 | Approve reading the pack's folder and running `quorfee` | "It asks before it reads outside this folder or runs anything. Who approves what is always the owner's choice." | The tool running `quorfee --version`, then `quorfee --non-interactive init` |
| 2:00 | Let it copy the pack's files | "It copies Quorfee's instructions in, and never overwrites a file that's already there." | The tool copying the pack's files |
| 2:30 | Let it run `quorfee status` and report | "It tells me, in plain words, what's done and what's still to do." | A valid suite named after the folder, the bundle installed, and the profile still to be set up |
| 3:30 | In the second terminal, list the folder again | "A suite repository: the bundle, the suite, a placeholder profile and the suite's folders. Still no technology anywhere." | `.quorfee/`, `suite.md`, `profile.md`, the suite's folders and the pack's files |
| 4:00 | Open `suite.md` and the pack's instructions file | "The first two rules every AI tool gets: examples are not specifications, and requirements stay free of technology." | The suite's name and id; the two rules at the top of the instructions |
| 4:30 | Close | "Next, the setup interview asks the architecture questions once, at suite level. Then apps are defined in users' own language, by a team where any role can be human or AI." | |

## If it goes wrong on the day

| What happens | What to do, and say |
|---|---|
| The tool says it can't find `quorfee` | "It stopped and changed nothing, because Quorfee's instructions say not to install anything without my say." Then quit the tool completely, start it from a new terminal and run the prompt again. This is the [quick start's](QUICKSTART.md#if-something-goes-wrong) first row |
| The tool gives no answer to the prompt | Send it again |
| The tool asks about the caller token | "That switches on Quorfee's tools. I'd make it in my own terminal and never paste it here." Tell it to skip that for now |
| Anything else | Show the [quick start](QUICKSTART.md) and its "If something goes wrong" table, and carry on from the second terminal with `quorfee status` |

## Decisions made beyond the requirements

Recorded so the next change reads them rather than re-deciding them ([CONSISTENCY.md](../CONSISTENCY.md)):

1. **The demo script is a script for the presenter, not a program.** The demo is of switching Quorfee on from an AI tool, so a program running the commands itself would show the wrong thing. The quick start already has the command-line-only path.
2. **The slow, one-off steps happen before the demo**, so the five minutes show only the path a person repeats for each new suite.
3. **It shows only what this version does.** The setup interview, apps and the tool server's tools are mentioned as what comes next, not shown.
