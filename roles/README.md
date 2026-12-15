# `roles/`

The default role manifests ([ADR 0005](../decisions/0005-roles-and-responsibilities-format.md)), written in M3-01.

- **May depend on:** `contracts/`, and `skills/` by id.
- **Must never depend on:** `core/`, `adapters/` or `samples/`.

The rule is [ADR 0008](../decisions/0008-quorfee-repository-layout.md)'s, and `scripts/layout/check_layout.py` checks it on every change.

## The default roles

Sixteen roles, one manifest each, named `<id>.md`, in the [role contract](../contracts/role/README.md)'s format: the set M3-01 lists, in its three groups (M3-01.T4). Between them they hold every responsibility in the [default catalogue](../contracts/responsibilities/README.md), and none holds an incompatible pair. The profile decides who fills each, human or AI; a suite can replace any of them, or add its own, through a Change.

| Group | Roles |
|---|---|
| Managerial | Product Owner, Project Manager, Architect, Change Controller |
| Supportive | Business Analyst, Security Officer, Privacy and Compliance Officer, Tester, Support Technician |
| Operational | UX Designer, Database Developer, ORM Developer, Application Developer, Database Administrator, Data Analyst, Release Engineer |

Each role holds the responsibilities the backlog gives it: the role label and "Responsibility" field of each Task, and the specs' own words, such as "the Product Owner's responsibilities, `own-app-goals` and `accept-app`".

## Decisions made beyond the requirements

Recorded so the next change reads them rather than re-deciding them ([CONSISTENCY.md](../CONSISTENCY.md)):

1. **Markdown manifests, `roles/<id>.md`, not `roles/<id>/role.yaml`** as the M3-01.T4 issue says. The issue was written before [ADR 0005](../decisions/0005-roles-and-responsibilities-format.md), which the owner accepted: one Markdown file per role, with front matter.
2. **The Change Controller holds the three gates the backlog gives no role**: `approve-app-change`, `approve-suite-change` and `approve-release`. Change control is managerial work ([MANAGERIAL.md](../MANAGERIAL.md)), and none of the three may sit with the Release Engineer, who deploys (M5-06). Quorfee's own specs have the owner hold `approve-suite-change`; in a suite, the profile can assign the Change Controller role to the owner.
3. **The ORM Developer holds `build-data-access`**, which the backlog gives no role: "data modelling and object relational model development" is the ORM Developer's work ([OPERATIONAL.md](../OPERATIONAL.md)), and it would otherwise hold nothing.
4. **Every role holds `author-change`**, since anyone in the team may propose a Change. Approving one's own Change is refused per Change, not per role (M7-01.R3).
5. **No skills are listed yet.** The process skills are written in M3-02, which adds their ids to these manifests. The field is optional, so the manifests are valid without it.
6. **The descriptions say what each role is for, and which separations it keeps**, in plain words, for the people and the AI roles that read them. They name no technology: the ORM Developer's name is the role's name in the idea documents, not a choice of technology.
