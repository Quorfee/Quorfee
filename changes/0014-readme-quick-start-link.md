# Change 0014: The README links to the quick start

- **Status:** Proposed. Approved by the owner on 18 December 2026, in conversation, from the informer in the pull request that adds the quick start (Quorfee/Quorfee#261). Applied when the owner approves that pull request.
- **Kind:** A link added to an idea document ([README.md](../README.md)). No Vision document changes, and no Feature, Requirement, Test or Task is added, removed or reworded.
- **Requested by:** owner, in conversation, 18 December 2026
- **Drafted by:** an AI agent session, acting for the architect role, working M1-05.T1
- **Gate:** owner (idea documents only with the owner's approval, [CONTRIBUTING.md](../CONTRIBUTING.md))
- **Builds on:** M1-05 ([spec](../backlog/features/M1-05.md)), [docs/QUICKSTART.md](../docs/QUICKSTART.md)

> This record's format is provisional. The Change format is settled by M2-06 (Quorfee/Quorfee#105).

## What was raised

M1-05.T1 adds a quick start, [docs/QUICKSTART.md](../docs/QUICKSTART.md), but nothing in the README, the first page anyone sees, pointed to it. The README is an idea document, so the pull request raised adding a link as an informer, and the owner approved it.

## What changes

[README.md](../README.md) gains one line in its list of links, after the architecture overview:

> - [Quick start](docs/QUICKSTART.md): from an empty folder to a Quorfee-enabled project

## Why this shape

- **The same list, the same form.** The README already links to the glossary and the architecture overview, each with a few words on what it is. The quick start joins them at the end, so nothing else in the README moves ([CONSISTENCY.md](../CONSISTENCY.md)).
- **In the same pull request as the quick start**, so the link never points at a file that isn't there.
