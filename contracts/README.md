# `contracts/`

Every contract: the language-neutral schemas where two layers meet, as JSON Schemas with their documents ([ADR 0004](../decisions/0004-document-formats.md)). Folders are added by the Features that write each contract: `requirements/`, `suite/`, `app/`, `interview/`, `profile/`, `role/`, `responsibilities/`, `skill/`, `workflow/`, `rule/`, `change/`, `decision/`, `memory/`, `bundle/`, `adapter/`, `capabilities/<capability>/`, `cli/` and `tool-server/`.

- **May depend on:** nothing
- **Must never depend on:** anything else. A schema never refers to a type in the core's language ([ADR 0001](../decisions/0001-core-and-cli-language.md), rule 1).

The rule is [ADR 0008](../decisions/0008-quorfee-repository-layout.md)'s, and `scripts/layout/check_layout.py` checks it on every change.
