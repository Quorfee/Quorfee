# Change 0024: New suite versions offered to apps through their gates

- **Status:** Proposed. Approved and applied when the owner approves the pull request that adds it, the third one for M2-07.T4 (Quorfee/Quorfee#289).
- **Kind:** One contract changed, by optional additions: the command line contract (`cli/1`). The app description contract (`app/1`) gains a recorded decision, which changes no field. Nothing already valid changes meaning. No Vision document changes. No Feature, Requirement, Test or Task is added, removed or reworded.
- **Requested by:** owner, 21 December 2026, asking for the next backlog item after the second pull request for M2-07.T4 merged; under the owner's rule that a contract change is always recorded as a Change ([Change 0015](0015-change-and-log-commands-in-the-cli-and-tool-server-contracts.md))
- **Drafted by:** an AI agent session, acting for the application developer role (`build-app`), working M2-07.T4
- **Gate:** owner (every contract is changed only through a Change, [contracts/README.md](../contracts/README.md) and each contract's status line)
- **Builds on:** [Change 0020](0020-repository-capability-and-inheritance-contracts.md), [Change 0022](0022-repository-adapters-beside-quorfee.md) and [Change 0023](0023-apps-through-the-repository-adapter.md)

> This record's format is provisional, as Change 0018's is.

## What was raised

M2-07.R4 asks that a new suite version reaches an app only as a Change through the app's own gate, and that `quorfee status` shows each app's suite version and what taking a newer one would change, in plain English. Until now `status` showed only the versions, and nothing offered a new version or took one: `suite-version` in `app.md`, and a standalone app's inherited copy, could only be changed by hand.

## What changes

1. **[The command line contract](../contracts/cli/README.md)** (`cli/1`, [schema](../contracts/cli/cli.schema.json)):
   - A new command, `update`. In a suite, `update --offer` proposes in each app on an earlier suite version a Change titled `Take suite version <version> of <suite id>`, through the gate `approve-app-change`, saying in plain words what it would change, and records it through the suite's repository adapter. An app with an offer still open isn't offered again. In an app, `update --apply <id>` takes the version once that Change is approved: it moves `app.md` on and, standalone, replaces the inherited copy and its stamp, recording the files, the Change record and the decision log in one change.
   - `status` gives, for each app on an earlier suite version, what taking the suite's version would change (`update` in each app of `--json`'s `apps`).
   - What `--json` writes gains `offers`, from `update --offer`, and `update` in `command`.
   - `change` and `decision` in an app check the gate against the responsibilities the app inherits: the suite's for an app inside it, the inherited copy's for a standalone app.
2. **Recorded decision:** the app's gate for taking a suite version is `approve-app-change`, and `update --apply` takes a version only once that Change is approved ([app contract](../contracts/app/README.md), decision 12).

## Why this shape

- **The offer is an ordinary Change**, so the app's gate decides it with `quorfee change` like any other, and the decision log records who approved it. Nothing new is needed in the change contract.
- **Offering and taking are two steps**, because the approval sits between them, and the app's owner may keep an app on an earlier version for as long as they choose (app contract, rule 4).
- **An offer is known by its title**, since the change contract has no field for what a Change offers, and a title is what people read anyway.
- **What would change is worked out from history**, through the suite's adapter, so it is the same for an app inside the suite and a standalone one, and nothing is guessed.
