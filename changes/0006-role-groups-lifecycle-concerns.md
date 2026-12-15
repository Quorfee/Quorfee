# Change 0006: Role groups, Inception and concerns in the idea documents

- **Status:** Approved by the owner on 14 December 2026, in conversation. Applied: the idea documents below are edited. Of the two informers at the end, the first was decided on 15 December 2026; the second waits for the owner.
- **Kind:** Owner decision on six suggestions raised by the M0-01.V1 review of the glossary and architecture. Six idea documents change, and two backlog specs follow decision 6. No Vision document changes.
- **Requested by:** owner, in conversation, 14 December 2026
- **Drafted by:** an AI agent session, acting for the architect role (`guard-contracts`)
- **Gate:** owner (idea documents change only with the owner's approval, [ISSUES.md](../ISSUES.md))
- **Builds on:** M0-01.R3 ("any suggested changes to them are raised for owner approval, not made directly") and the suggestions in [docs/ARCHITECTURE.md](../docs/ARCHITECTURE.md)

> This record's format is provisional. The Change format is settled by M2-06.

## The decisions

| # | Raised | The owner's decision | Applied in |
|---|---|---|---|
| 1 | Requirements capture is listed as operational, but the Business Analyst, who holds `capture-requirements`, is supportive. | Move requirements capture to Supportive. | [OPERATIONAL.md](../OPERATIONAL.md), [SUPPORTIVE.md](../SUPPORTIVE.md) |
| 2 | Security implementation has no default role. | It is part of the security role. | [OPERATIONAL.md](../OPERATIONAL.md), [SUPPORTIVE.md](../SUPPORTIVE.md) |
| 3 | OPERATIONAL.md names activities, not roles. | List the operational roles, as an educated best guess for now. | [OPERATIONAL.md](../OPERATIONAL.md) (the roles of M3-01's default set) |
| 4 | LIFECYCLE.md doesn't say when Inception happens. | Inception happens once per suite. A major re-inception is a new suite, migrated from the original. | [LIFECYCLE.md](../LIFECYCLE.md) |
| 5 | MANAGERIAL.md lists security approval or denial, but the Security Officer holds `approve-security`. | Move it out of Managerial: security approval sits with the Security Officer. | [MANAGERIAL.md](../MANAGERIAL.md), [SUPPORTIVE.md](../SUPPORTIVE.md) |
| 6 | DATA_STORAGE.md and DATA_MANAGEMENT.md call the concerns "layers", which principle 7 uses for the parts of Quorfee. | "Concern" is better than "layer". | [DATA_STORAGE.md](../DATA_STORAGE.md), [DATA_MANAGEMENT.md](../DATA_MANAGEMENT.md); and in the backlog, the titles of [M4-04](../backlog/features/M4-04.md) and the wording of [M8-04](../backlog/features/M8-04.md) |

Each edited document notes the amendment and links here. [docs/GLOSSARY.md](../docs/GLOSSARY.md) and [docs/ARCHITECTURE.md](../docs/ARCHITECTURE.md) are updated to match.

## Informers for the owner

1. **Implementing and reviewing security in one role (decision 2).** Separation of duties treats building something and verifying it as an incompatible pair: one role or one actor must not hold both ([ISSUES.md](../ISSUES.md), M3-01.R2). With decision 2, the Security Officer implements security and also reviews (`review-security`) and approves (`approve-security`) it. The options:
   - **(a) Two security roles** *(recommended)*: a security engineer, or the building roles, implements under the Security Officer's direction, and the Security Officer reviews and approves. The security role keeps ownership of security; the pair stays apart.
   - **(b) One role, two actors:** the Security Officer role holds both, and M3-01 records the pair as incompatible per actor, so the same person or agent never reviews their own security work. M3-01.R2 currently rejects the pair in one role, so this needs an informed choice recorded in the profile.
   - **(c) One role, one actor**, recorded as an informed choice. Simplest for individuals, where most gates collapse anyway; weakest for organisations.

   Until decided, SUPPORTIVE.md says what the owner decided, and M3-01 (Iteration 3) is where the default catalogue settles it.

   **Decided by the owner on 15 December 2026: option (a).** Building roles implement security under the Security Officer's direction, and the Security Officer reviews and approves it. The default responsibility catalogue keeps the building responsibilities apart from `review-security` and `approve-security`, and has no responsibility for implementing security (M3-01.T2, [contracts/responsibilities/](../contracts/responsibilities/README.md)). SUPPORTIVE.md's wording follows, for the owner's approval in the same pull request.
2. **A future Feature: re-inception as a new suite (decision 4).** A major re-inception starts a new suite and migrates the original into it: its apps, their requirements and memory, its rules and its data. Nothing in the backlog covers this yet. *Recommended:* add a Feature in a later iteration, after M2-07 (suite repository and inheritance) and M9-09 (live data operations), drafted when the owner asks.
