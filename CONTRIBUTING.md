# Contributing to Quorfee

How work gets into Quorfee's own repository, for people and AI agent sessions alike. Quorfee is built by a team where any role may be human or AI, and the same rules apply to both. Quorfee is its own first suite, so it follows the process it offers everyone else ([ETHOS.md](ETHOS.md), "Quorfee applied to itself").

Feature M0-03, Task M0-03.T3. Owned by the Release Engineer role (`maintain-pipeline`).

## Read first

1. **[ETHOS.md](ETHOS.md):** the owner-approved Vision and its seven principles. It overrides everything else. Everything in it is settled: build on it, don't reopen it. If a request or an issue conflicts with it, stop and raise an informer for the owner.
2. **[ISSUES.md](ISSUES.md):** the conventions every piece of work follows, and how the backlog is structured.
3. The **Context** documents named in the Feature you are working on. Terms are defined in [docs/GLOSSARY.md](docs/GLOSSARY.md), and [docs/ARCHITECTURE.md](docs/ARCHITECTURE.md) shows how the pieces fit together.
4. The decisions already made where you are working: [decisions/](decisions/README.md), [changes/](changes/), and the "Decisions made beyond the requirements" in the READMEs of the areas you touch ([CONSISTENCY.md](CONSISTENCY.md)).

## Where things live

Each fact has one home, so nothing has to be kept in step ([Change 0004](changes/0004-lightweight-backlog.md)).

| Thing | Home | How it changes |
|---|---|---|
| **Feature** | A GitHub issue labelled `feature`, and its spec file `backlog/features/<ID>.md` | Spec file by pull request; issue from the **Feature** template |
| **Requirement** | A `###` section of its Feature's spec file | Pull request to the spec file |
| **Test** | A bullet under the Requirement it verifies | Pull request to the spec file; results go in the pull request that closes the Task |
| **Task** | A GitHub issue labelled `task`, a sub-issue of its Feature | Issue from the **Task** template |
| **Change** to the Vision, an idea document or Quorfee's own suite | A record in [changes/](changes/) | Pull request, for the owner's approval |
| **Architecture decision** | A record in [decisions/](decisions/README.md) | Pull request, for the owner's approval |

Only Features and Tasks are issues, so the repository offers no blank issue.

### Features and Tasks

- **A new Feature:** a pull request adding `backlog/features/<ID>.md`, starting from [backlog/FEATURE_TEMPLATE.md](backlog/FEATURE_TEMPLATE.md), and its row in [backlog/README.md](backlog/README.md). Once it merges, open its issue from the **Feature** template.
- **A new Task:** open an issue from the **Task** template, make it a sub-issue of its Feature, set the Feature's milestone, and add the `role:<id>` label of the owning role. Name the Requirements it implements.
- **IDs** are never reused. A Feature keeps the ID it was first planned with; its milestone says which iteration it is in now.
- Don't start a Feature, or any of its Tasks, while anything in its "Depends on" is open.

### Requirements and Tests

Requirements and Tests are specification, versioned with the code. To add or change one, open a pull request to its Feature's spec file, through the same gate as any other backlog change. Copy the shape from [backlog/FEATURE_TEMPLATE.md](backlog/FEATURE_TEMPLATE.md):

- **A Requirement** is a `###` section headed with its ID and what must be true, a line with its kind and the principle it mainly upholds, its acceptance criteria, and its Tests. Quorfee's own requirements are goals, never implementation.
- **A Test** is a bullet under the first Requirement it verifies: its ID, what it shows, its level and every Requirement it verifies, then given / when / then or a review checklist. Each other Requirement it verifies says "Also verified by".
- Requirements are owned by the Business Analyst (`capture-requirements`) and accepted by the Product Owner. Tests are owned by the Tester (`derive-tests`, `verify-app`).

## Doing a Task

1. **Pick up the Task** and read its Feature's spec. The Task issue says which Requirements it implements and whether it needs the owner's approval.
2. **Work on a branch.** Never push to `main`. Keep the change small: one Task, one pull request.
3. **Change what was asked for, and keep everything else as it was** ([CONSISTENCY.md](CONSISTENCY.md)). Don't re-decide layout, wording, structure or defaults that nobody asked to change. Write down the decisions you make beyond the requirements, next to the work they belong to, so the next change reads them rather than re-deciding them.
4. **Open a pull request** from the template. Its title starts with the Task's ID, and its body says `Closes #<task issue>`, so the Task closes when it merges. Fill in every section, including "none" where there is nothing to say.
5. **CI runs on every pull request** ([.github/workflows/README.md](.github/workflows/README.md)): the dependency rule, lint, tests, the core's build, and the secret, dependency and static security scans. Fix what it finds; never skip, disable or weaken a check to get it green.
6. **Someone else verifies it.** Whoever builds a Task doesn't also verify it, unless the profile records that as an informed choice (separation of duties, ISSUES.md). Test results are recorded in the pull request.
7. **The owner's gate.** A Task marked "Needs owner approval: Yes", and any change to the Vision, the idea documents, the backlog, the register of exceptions ([SELF_APPLIED.md](SELF_APPLIED.md)) or a decision record, is not merged until the owner approves it.

## The Definition of Done

Every pull request shows, before it merges:

- **Tests:** included, and passing.
- **Docs:** updated where the change affects them.
- **Secrets:** none. Secrets and the owner's live data never go in the repository.
- **No leaks between layers:** each change sits in the layer whose job it is ([LAYERS.md](LAYERS.md)).
- **A security note** for the Security Officer, where security is touched.

The pull request template carries this list, so it is checked on every pull request.

## Changes, informers and challenges

- **The Vision documents** ([ETHOS.md](ETHOS.md) and the documents it lists) change only through a Change the owner approves. Propose; never edit them on your own.
- **The idea documents** ([README.md](README.md), [IDEAS.md](IDEAS.md), [EXAMPLES.md](EXAMPLES.md) and each idea file) express the owner's intent. Propose changes to them, marked for the owner's approval, and never treat them as acceptance criteria to fill in on your own.
- **Raise an informer** when a technological or logical limit is hit and a choice must be made, or when you think something nobody asked for would be an improvement. Set out the options, their consequences and a recommendation, and let whoever the profile names decide ([INFORMERS.md](INFORMERS.md), [INFORMED_CHOICE.md](INFORMED_CHOICE.md)). Never fail silently, quietly work around a limit, or default to a paid option.
- **Challenge** another role, the owner included, when someone oversteps. A leak between layers that seems necessary is always raised as a challenge or an informer, never made quietly.
- In a pull request, informers and challenges go in their own section of the template, so the reviewer sees them.

## The rules that most often matter

The full list is in [ISSUES.md](ISSUES.md), "Conventions for agents". In short:

- **Examples illustrate, never specify.** Sample domains (the golf society and business analysis) are test data under `samples/` only, never concepts in Quorfee's core, contracts, roles, skills or code.
- **Requirements are goal focused and technology-free.** Technology belongs only in adapters.
- **Gates bind to responsibilities, never to role names.** Who satisfies a gate, human or AI, comes from the profile; never hard-code it.
- **The layout's dependency rule** ([ADR 0008](decisions/0008-quorfee-repository-layout.md)) is checked by CI: `python scripts/layout/check_layout.py`.
- **Quorfee's core language never leaks out of `core/`** ([ADR 0001](decisions/0001-core-and-cli-language.md)).

## Running the checks locally

```bash
python scripts/layout/check_layout.py
```

```bash
find scripts -name 'test_*.py' | sort | xargs python -m unittest
```

```bash
ruff check . && ruff format --check .
```

The versions CI uses are pinned in [.github/workflows/ci.yml](.github/workflows/ci.yml).

## Security

Never commit a secret, a credential or the owner's live data. If you find a vulnerability in Quorfee, don't open a public issue or pull request that describes it: tell the owner privately, and the Security Officer role (`approve-security`) handles it.

If something that should never have been written is in the repository or its issues, such as a credential, someone's personal details or confidential news, don't quote it anywhere, and don't remove it with a commit of your own: tell the owner privately, and the owner follows [the purge procedure](docs/PURGE.md).

## Licence and contribution terms

Quorfee's licences and contribution terms are decided ([ADR 0012](decisions/0012-licensing-and-embedding.md)): MPL 2.0 by default, other licences for some areas, and a Contributor Licence Agreement.

- **Which licence covers what:** [docs/LICENSING.md](docs/LICENSING.md), with what to do when adding a file or copying one in.
- **Contributing:** you accept the [Contributor Licence Agreement](CLA.md) by ticking its box in your pull request. You keep ownership of your work. The maintainer's own work, and that of agent sessions working for the maintainer, needs no acceptance.
- **The name:** a fork takes its own name and credits Quorfee ([NOTICE](NOTICE), [TRADEMARKS.md](TRADEMARKS.md)). A version that uses the name keeps [Quorfee's charter](CHARTER.md).
- **Money:** financial contributions to Quorfee's creator and community are encouraged, and never required ([.github/FUNDING.yml](.github/FUNDING.yml)).

Quorfee is public, and outside contributions are welcome ([Change 0013](changes/0013-outside-contributions-and-lawyer-review.md)). They follow the same process as everyone's: a pull request from the template, with the Contributor Licence Agreement's box ticked, checked by CI, reviewed by the roles, and merged only with the owner's approval where the gate asks for it ([Doing a Task](#doing-a-task)). Quorfee is at version 0 and alpha, so anything may still change before version 1.0 ([README.md](README.md)).

## Decisions made beyond the requirements

Recorded so the next change reads them rather than re-deciding them ([CONSISTENCY.md](CONSISTENCY.md)):

1. **Issue templates only for the issues there are.** Since [Change 0004](changes/0004-lightweight-backlog.md), Requirements and Tests are sections of spec files, not issues. So there are issue templates for Features and Tasks ([.github/ISSUE_TEMPLATE/](.github/ISSUE_TEMPLATE/)), and the Requirement and Test shapes are in [backlog/FEATURE_TEMPLATE.md](backlog/FEATURE_TEMPLATE.md), where they are written. M0-03.R3 and M0-03.V2, which asked for four issue templates, were reworded to match in the same pull request, at the owner's request.
2. **No blank issues.** Only Features and Tasks are issues, so the issue chooser offers those two templates, and links for changing a Requirement, a Test or the Vision instead of a blank issue.
3. **Markdown issue templates, not forms**, so a new issue's body has the same shape as the issues already loaded by the backlog loader.
4. **Agent instructions have one source.** [AGENTS.md](AGENTS.md) holds the instructions for any agent session. [CLAUDE.md](CLAUDE.md) and [.github/copilot-instructions.md](.github/copilot-instructions.md) are where two AI tools look for them; each points to [ETHOS.md](ETHOS.md) first, then to AGENTS.md. These files are for working on Quorfee's own repository. The instruction packs Quorfee gives owners for their own AI tools are adapters, under `adapters/ai-tool/` (M1-03), not these files.
5. **Links in the templates are absolute**, because a relative link doesn't resolve in an issue or pull request body.
