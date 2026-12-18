# M1-05.V1 (Windows): follow the quick start from a clean machine

- **Test:** [M1-05.V1](../backlog/features/M1-05.md#m1-05r1-anyone-can-get-from-an-empty-repo-to-a-quorfee-enabled-project-in-five-minutes) (Demonstration; verifies M1-05.R1). Windows only. The Linux run is [REVIEW-M1-05-V1-linux.md](REVIEW-M1-05-V1-linux.md), and macOS is timed by M10-03.V3.
- **Run by:** the owner, by hand, on Windows, with GitHub Copilot in Visual Studio Code (agent mode). The owner built none of M1-05.T1. Recorded by an agent session, from the owner's account in conversation.
- **Date:** 18 December 2026
- **Quick start followed:** [docs/QUICKSTART.md](../docs/QUICKSTART.md) as merged in Quorfee/Quorfee#261, with the prerequisites already installed, as the Test allows.
- **Result: PASS, timed, with a caveat** (the owner's judgement). The owner reached a Quorfee-enabled suite repository and judged the timing to meet M1-05.R1. No exact time was recorded. The caveat, in the owner's words: "I made some mistakes and had to look things up."

## What was hard to follow

The owner asked for the guidance to be expanded and clearer, especially placeholders like `<your repo>` when more than one repository and folder is in play. The places that caused trouble:

- **Two folders were in play:** the Quorfee checkout where the packs are built (for example `E:\repos\Quorfee`), and a separate, new, empty suite folder (for example `E:\quorfee-test`). The quick start didn't name them, so a placeholder in the prompt was read as the suite folder when it meant the Quorfee checkout.
- **Where the `quorfee` download goes, and which folder goes on the PATH.**
- **A PATH set only for one PowerShell session** didn't reach Copilot's agent terminal, unless Visual Studio Code was fully restarted from that same shell.
- **Which folder to trust** in Visual Studio Code.

## What changed because of it

The pull request that adds this record also changes the quick start. It names three folders, the **Quorfee checkout**, the **tool folder** and the **suite folder**, each with an example path for Windows and for macOS or Linux, and uses those names in every step and prompt. It also warns against setting the PATH with `$env:Path`, says that the suite folder is the one to trust, adds a check that Copilot's terminal finds `quorfee`, and adds a row to its troubleshooting table for mixing up the folders. The Linux run follows the changed quick start.
