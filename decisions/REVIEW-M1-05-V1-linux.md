# M1-05.V1 (Linux): follow the quick start from a clean machine

- **Test:** [M1-05.V1](../backlog/features/M1-05.md#m1-05r1-anyone-can-get-from-an-empty-repo-to-a-quorfee-enabled-project-in-five-minutes) (Demonstration; verifies M1-05.R1). Linux only. The Windows run is [REVIEW-M1-05-V1-windows.md](REVIEW-M1-05-V1-windows.md), and macOS is timed by M10-03.V3.
- **Run by:** the owner, by hand, on Linux under Crostini (ChromeOS's Linux environment) on a Chromebook. The owner built none of M1-05.T1. Recorded by an agent session, from the owner's account in conversation. The AI tool was Claude Code.
- **Date:** 18 December 2026
- **Quick start followed:** [docs/QUICKSTART.md](../docs/QUICKSTART.md) as merged in Quorfee/Quorfee#263, with the three named folders, and the prerequisites already installed, as the Test allows.
- **Result: PASS, signed off by the owner.** The run took about ten minutes, which is longer than M1-05.R1's five. The owner put that down to the machine, a slow Chromebook running Linux under Crostini, and signed the run off as meeting R1 (18 December 2026). A caveat, from the owner: some folders had to be copied by hand to get round the limits of Crostini and the Chromebook.

## What this leaves open

- **Timing on ordinary hardware.** This run doesn't show five minutes on Linux. The owner asked for a full timing run on every operating system at the end of the plan, from a signed release, so M10-03.V3 now covers Windows, macOS and Linux.
- **The AI tools covered.** M1-05.V1 asks that, between them, the runs use each AI tool the quick start covers. The Windows run used GitHub Copilot and this run used Claude Code, so both are covered.
- **Crostini's limits.** The quick start doesn't cover Linux running inside ChromeOS, where the folders some steps use (such as Downloads) may have to be copied into the Linux environment first. M10-03.V3 times Linux on an ordinary machine.
