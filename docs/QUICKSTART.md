# Quorfee quick start

From an empty folder to a Quorfee-enabled project: a suite repository with the Quorfee bundle installed and your AI tool's instruction pack in place. Once the things in [Before you start](#before-you-start) are on your machine, it takes about five minutes.

> Written for M1-05 (Task M1-05.T1). Owned by the Architect role; the support-users responsibility. Implements [M1-05.R1](../backlog/features/M1-05.md#m1-05r1-anyone-can-get-from-an-empty-repo-to-a-quorfee-enabled-project-in-five-minutes). The [demo script](DEMO.md) is the same path, run in front of other people.

> [!IMPORTANT]
> **Quorfee is version 0, alpha, and has no release yet** ([README.md](../README.md)). Until it does, the `quorfee` tool comes from a test build and the instruction packs are generated from a copy of this repository. Both steps get simpler when releases ship them ready-made (M10-03). Anything here may change before version 1.0.

The quick start has three parts, and each has its own section for your platform:

1. [Put `quorfee` on your PATH](#1-put-quorfee-on-your-path): Windows, macOS or Linux.
2. [Generate the instruction packs](#2-generate-the-instruction-packs): the same on every platform.
3. [Pull in the stack from your AI tool](#3-pull-in-the-stack-from-your-ai-tool): Claude Code, or GitHub Copilot in Visual Studio Code. Or [without an AI tool](#without-an-ai-tool), from the command line.

## Before you start

You need:

- **A GitHub account**, to download the `quorfee` test build. It's free.
- **Python 3**, any version still supported, to generate the instruction packs. Quorfee's CI uses 3.13. On Windows, install it from [python.org](https://www.python.org/downloads/) and use the `py` command it adds; the `python` command may open the Microsoft Store instead.
- **A copy of this repository**: `git clone https://github.com/Quorfee/Quorfee`, or **Code → Download ZIP** on GitHub, unpacked.
- **An AI tool**, already installed and signed in: [Claude Code](https://code.claude.com/docs), or [Visual Studio Code](https://code.visualstudio.com/) with GitHub Copilot. Each tool's own terms and plans apply; Quorfee needs nothing paid of its own.

You don't need .NET, or anything else Quorfee is built with. The `quorfee` tool is one self-contained program.

## 1. Put `quorfee` on your PATH

The test builds are made by the [Native builds](https://github.com/Quorfee/Quorfee/actions/workflows/native.yml) workflow, for six targets:

| Your machine | Download |
|---|---|
| Windows on Intel or AMD | `quorfee-win-x64` |
| Windows on Arm | `quorfee-win-arm64` |
| Mac with Apple silicon (M1 or later) | `quorfee-osx-arm64` |
| Mac with an Intel processor | `quorfee-osx-x64` |
| Linux on Intel or AMD, glibc 2.34 or later | `quorfee-linux-x64` |
| Linux on Arm, glibc 2.34 or later | `quorfee-linux-arm64` |

1. Open the workflow's page, signed in to GitHub, and click the latest run on `main` with a green tick.
2. Under **Artifacts**, download the one for your machine. It's a zip of about 2 to 4 MB.

A test build is kept for 14 days. If the latest green run on `main` has no artifacts left, anyone with write access can start a new run with **Run workflow**.

The zip holds one folder, `quorfee-<target>`, with the `quorfee` program and a `bundle` folder beside it. **Keep them together**: `quorfee init` installs the bundle it finds beside the program. So put the whole folder on your PATH, not the program alone.

### Windows

In PowerShell, with `win-x64` changed to your target if it differs:

```powershell
Expand-Archive "$HOME\Downloads\quorfee-win-x64.zip" "$HOME\quorfee"
$folder = "$HOME\quorfee\quorfee-win-x64"
$path = [Environment]::GetEnvironmentVariable("Path", "User")
[Environment]::SetEnvironmentVariable("Path", "$path;$folder", "User")
```

Then **close every terminal and every Visual Studio Code window, and open them again.** A program started before the PATH changed keeps the old one, and so does every terminal it opens. `code .` reuses a window that's already running, so it doesn't pick the change up either. Check in a new terminal:

```powershell
quorfee --version
```

It writes `quorfee 0.0.0-dev`.

### macOS

These steps haven't yet been followed on a real Mac. They will be, with a signed release that should make the `xattr` step unnecessary (M10-03.V3).

In Terminal, with `osx-arm64` changed to `osx-x64` on an Intel Mac:

```bash
mkdir -p ~/quorfee && unzip ~/Downloads/quorfee-osx-arm64.zip -d ~/quorfee
chmod +x ~/quorfee/quorfee-osx-arm64/quorfee
xattr -dr com.apple.quarantine ~/quorfee/quorfee-osx-arm64
echo 'export PATH="$HOME/quorfee/quorfee-osx-arm64:$PATH"' >> ~/.zshrc
```

If Safari has already unzipped the download, move its `quorfee-osx-arm64` folder into `~/quorfee` instead of the first line. The zip doesn't keep the program's permission to run, so `chmod` gives it back. The test build isn't signed (releases will be, M10-03), and `xattr` stops macOS refusing to open a program downloaded from the web that isn't. Open a new Terminal window, and check:

```bash
quorfee --version
```

It writes `quorfee 0.0.0-dev`.

### Linux

With `linux-x64` changed to `linux-arm64` on Arm:

```bash
mkdir -p ~/quorfee && unzip ~/Downloads/quorfee-linux-x64.zip -d ~/quorfee
chmod +x ~/quorfee/quorfee-linux-x64/quorfee
echo 'export PATH="$HOME/quorfee/quorfee-linux-x64:$PATH"' >> ~/.bashrc
```

Use `~/.zshrc` instead if your shell is zsh. The zip doesn't keep the program's permission to run, so `chmod` gives it back. Open a new terminal, and check:

```bash
quorfee --version
```

It writes `quorfee 0.0.0-dev`. Linux systems without glibc, such as Alpine, aren't covered yet.

## 2. Generate the instruction packs

An instruction pack is the set of files that tells one AI tool how to work with Quorfee ([AI tool capability](../contracts/capabilities/ai-tool/README.md)). From the folder of your copy of this repository:

```bash
python scripts/packs/build_packs.py --out dist/ai-tool
```

On Windows, use `py` in place of `python`. It writes one folder per AI tool:

| AI tool | Pack folder | Files in it |
|---|---|---|
| Claude Code | `dist/ai-tool/claude-code` | `CLAUDE.md`, `.mcp.json` |
| GitHub Copilot | `dist/ai-tool/github-copilot` | `.github/copilot-instructions.md`, `.vscode/mcp.json` |

Note the full path of your tool's pack folder: you give it to your AI tool in the next step.

## 3. Pull in the stack from your AI tool

Make a new, empty folder for your suite, and make it a repository with the version control you use, for example `git init`. Then follow the section for your AI tool.

Either way, the tool reads the pack, checks for `quorfee`, runs `quorfee --non-interactive init`, copies the pack's files in without overwriting anything, and tells you what `quorfee status` reports. If it says it can't find `quorfee`, it stops and changes nothing: see [If something goes wrong](#if-something-goes-wrong).

### Claude Code

1. Open a **new** terminal, so it has the PATH from step 1, and go to your suite's folder.
2. Start Claude Code: `claude`.
3. Give it one prompt, with your pack folder's full path:

   > Pull in the Quorfee stack. The instruction pack for this tool is at `<full path>/dist/ai-tool/claude-code`

4. Approve what it asks to do: reading the pack's folder, which is outside your suite's folder, and running `quorfee`.

### GitHub Copilot in Visual Studio Code

1. If you changed the PATH in step 1, **quit Visual Studio Code completely** (every window), then start it again.
2. **File → Open Folder**, and open your suite's folder.
3. When asked whether you trust the authors of the files in this folder, choose **Yes, I trust the authors**. In Restricted Mode, agent mode can't run commands.
4. Open the Chat view, and choose **Agent** mode.
5. Give it one prompt, with your pack folder's full path:

   > Pull in the Quorfee stack. The instruction pack for this tool is at `<full path>\dist\ai-tool\github-copilot`

6. Approve what it asks to do: reading the pack's folder, which is outside the workspace, and running `quorfee` in its terminal.

If Copilot gives no answer to the first prompt, send it again.

### Without an AI tool

From your suite's folder:

```bash
quorfee init
```

It asks for the suite's name; press Enter to name it after the folder. Then copy your AI tool's pack files into the folder, each at the same path it has in the pack, and run `quorfee status`.

## What you have now

Your folder is a suite repository:

| Path | What it is |
|---|---|
| `.quorfee/` | The installed Quorfee bundle: contracts, default roles and responsibilities, skills, workflows and templates. Never edit it; `quorfee upgrade` changes it |
| `suite.md` | Which suite this is: its name (by default the folder's) and id |
| `profile.md` | A placeholder, until the setup interview arrives (M2-01). `quorfee status` reports the profile as not set up yet |
| `rules/`, `roles/`, `responsibilities/`, `skills/`, `workflows/`, `theme/`, `changes/`, `decisions/`, `apps/` | The suite's own folders, empty for now |
| The pack's files | Your AI tool's instructions, and the settings that start Quorfee's tool server |

Nothing is committed: commit it with your version control when you're ready.

## Optional: switch on Quorfee's tools

The pack also sets up `quorfee serve`, Quorfee's tool server, so your AI tool can call Quorfee's tools directly. Every call needs a caller token, which only you make and keep. In your **own** terminal, not in the AI tool's chat:

```bash
quorfee token --name "<your name>"
```

It shows the token once. The first token made on a machine is the owner's. Never paste it into a chat or a file in the repository.

- **Claude Code** reads it from `QUORFEE_TOKEN` in the shell it starts from. Set it without it showing, then start `claude` from the same shell, and approve the `quorfee` server when asked. In bash or zsh: `read -rs QUORFEE_TOKEN && export QUORFEE_TOKEN`. In PowerShell 7: `$env:QUORFEE_TOKEN = Read-Host -MaskInput "Token"`.
- **Visual Studio Code** asks for it, in a password box, when you start the `quorfee` server from `.vscode/mcp.json`, and keeps it in its own secret storage.

## If something goes wrong

| What you see | What to do |
|---|---|
| The AI tool says `quorfee` isn't found, but it works in your own terminal | The tool's terminal has an older PATH. Quit the tool completely, every window, and start it again from a new terminal. On Windows, check the PATH change was made for your user, as in step 1 |
| The AI tool asks to install `quorfee`, .NET or anything else | Say no. The pack tells it not to install anything without your say, and nothing needs installing: put the test build on your PATH (step 1) |
| Visual Studio Code says it's in Restricted Mode | **Manage Workspace Trust**, and trust the folder |
| `quorfee init` says the bundle is missing or invalid | The `bundle` folder must stay beside the program. Unzip the download again and keep the folder whole |
| macOS says the program can't be opened because the developer can't be verified | Run the `xattr` line from the macOS steps |
| `permission denied` on macOS or Linux | Run the `chmod` line from your platform's steps |
| `quorfee init` refuses because a bundle or `suite.md` is already there | The folder is already a suite. Run `quorfee status` instead |

The steps for Windows and GitHub Copilot come from the run recorded in [REVIEW-M1-03-V1-github-copilot-rerun.md](../decisions/REVIEW-M1-03-V1-github-copilot-rerun.md).

## Decisions made beyond the requirements

Recorded so the next change reads them rather than re-deciding them ([CONSISTENCY.md](../CONSISTENCY.md)):

1. **"Each supported platform" means each operating system the native builds target, and each AI tool with an instruction pack.** So there are steps for Windows, macOS and Linux, and for Claude Code and GitHub Copilot in Visual Studio Code, with the parts that are the same everywhere written once.
2. **The five minutes start once the prerequisites are installed.** Installing Python, an AI tool or an editor, and signing in to them, takes longer than that on its own, and isn't Quorfee's to shorten. The owner confirmed this on 18 December 2026, from the informer in the pull request that adds this file.
3. **The `quorfee` tool comes from the Native builds workflow's artifacts until there is a release.** They are the only ready-made binaries there are ([.github/workflows/README.md](../.github/workflows/README.md), decision 12). Building from source would need the .NET SDK, which this quick start promises isn't needed.
4. **The whole folder goes on the PATH**, not the program alone, because `init` installs the bundle from beside the program ([command line contract](../contracts/cli/README.md), decision 1).
5. **The prompt is the one M1-03.V1 used**, naming the pack's folder, so the quick start follows the path both AI tools were shown to take.
6. **The caller token is optional here.** Pulling in the stack doesn't need it; the tools do. Its steps follow the pack's own instructions: the person makes it in their own terminal and never pastes it into a chat.
7. **The commands are examples, not requirements.** Folder names such as `~/quorfee` and the version control command are suggestions; any folder on the PATH, and any version control, works.
