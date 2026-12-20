# The requirements language, traced to the sample domains

For M4-01.V2 (the construct justification review) and for M4-07, which writes the two sample sets. Each construct of the [requirements language](../contracts/requirements/README.md) (`requirements/1`) is here because a requirement of one sample domain, or both, needs it ([M4-01.R2](../backlog/features/M4-01.md#m4-01r2-the-language-is-as-small-as-the-sample-domains-need)). The trace is kept here, with the sample domains, because no sample-domain term may appear in `contracts/` ([ADR 0008](../decisions/0008-quorfee-repository-layout.md)).

The sample sets themselves are M4-07's, which depends on M4-01. Until they are written, each need below comes from where the sample domains are already described: [M4-07's spec](../backlog/features/M4-07.md), [EXAMPLES.md](../EXAMPLES.md), [ADR 0002](../decisions/0002-requirements-language.md), and the business analysis slice the feasibility spike was built from ([Change 0005](../changes/0005-feasibility-spike-decision.md)). **M4-07 includes each requirement listed here**, in the sample set named, so that M4-01.V2 can check every construct against a written sample requirement. The owner accepted them as M4-07's inputs on 20 December 2026, including those new to the sample domains ([Change 0018](../changes/0018-requirements-language-contract.md)). The rows marked Change 0019 are proposed with that Change, for the owner to accept as M4-07's inputs with it.

| Construct | Golf society | Business analysis |
|---|---|---|
| Person, and `can` | A committee member can approve or reject a fixture change that a member proposes (M4-07) | Anyone using the app can do everything, and gives their name, which is shown as the author of their comments and changes (spike slice) |
| Thing | Member, fixture, score (M4-07) | Actor, process, requirement, entity, measure, metric (M4-07) |
| `can-be` | | A requirement is never removed; one no longer wanted is set to Rejected. A comment is only added. A change record is only added by the app (spike slice) |
| `history` | | Every item keeps a record of the changes made to it (M4-07) |
| Text, `lines: one` | A member's name; the Nickname added to the golfer setup screen (EXAMPLES.md, example 4) | An actor's name; a requirement's title (spike slice) |
| Text, `lines: several` | | A requirement's statement; a comment in the discussion (M4-07, spike slice) |
| Whole number, `between` | Golfer Age between 1 and 117 (EXAMPLES.md, example 5) | |
| Number, `decimal-places` | A member's handicap, kept to one decimal place (ADR 0002's example of a handicap change) | A metric's target, kept to a set number of decimal places (M4-07, measures and metrics) |
| Date | A fixture's date (M4-07) | |
| Date and time | When a fixture change was proposed (M4-07, the approval workflow) | When a comment was written; when a change was made (spike slice) |
| One-of, and `starts-as` with `people-can-choose` | A fixture change starts as Proposed, which the member can't choose otherwise (M4-07, the approval workflow) | A requirement's priority starts as Should, which people can change; its status starts as Draft, which they can't (spike slice) |
| Link to one | A score belongs to one member and one fixture (M4-07) | A requirement belongs to at most one process (spike slice); a metric measures a process (M4-07) |
| Links to many | | A process involves one or more actors, and an actor any number of processes; a requirement concerns entities (M4-07, spike slice) |
| `when-linked-removed`: refuse | A member can't be removed while any score belongs to them | An actor can't be removed while any process involves it (spike slice) |
| `when-linked-removed`: unlink | | Removing a process removes which actors it involved, and keeps the actors (spike slice) |
| `when-linked-removed`: remove this | Removing a fixture removes its scores | |
| `required`, `at-most-characters` | A member's name is required, with a length limit | An actor's name: required, at most 80 characters (spike slice) |
| `no-two-the-same`, `ignoring-case` | No two members have the same name | No two actors have the same name, ignoring upper and lower case (spike slice) |
| `given-by-app`, as a rule says | | A requirement's reference: `REQ-` and a number counting up from 1, never changed or reused (spike slice) |
| `given-by-app`, who and when | Who proposed a fixture change, and when (M4-07) | A comment's author and when it was written (spike slice) |
| Rule of its own, with `on` | A member has at most one score for each fixture | A process can be removed only if no requirement belongs to it; one save with changes adds one change record (spike slice) |
| `existing-data` | Golfer Age limited to between 1 and 117 over members already kept (EXAMPLES.md, example 5) | A requirement's title limit lowered from 120 to 100 characters over a 103-character title already kept (the spike's change scenario) |
| `existing-data` on a detail, for a change of kind (1.1) | | A process involved any number of actors, and now names one lead actor, over processes already kept that involve several: links to many becoming a link to one (new, [Change 0019](../changes/0019-staged-removal-of-a-choice.md)) |
| `removed-choice`, with its three stages (1.1) | A fixture change's status no longer offers Withdrawn: deactivated first, then archived, then deleted, when withdrawn changes become Rejected (new, Change 0019) | A requirement's priority no longer offers Won't: deactivated first, then archived, then deleted, when those requirements become Could (new, Change 0019) |
| Need, two people at once, `same-thing` | Two committee members can change fixtures at the same time | Two people can change the same thing at once, and the second save never quietly overwrites the first; the same thing is a whole requirement (spike slice) |
| Need, general | Only committee members may edit fixtures, and signing in is OAuth 2.0 compliant (M4-04's description) | Everything is still there after a restart and after an upgrade (spike slice) |
| Screen | The golfer setup screen (EXAMPLES.md, example 4) | The requirements list and the requirement screen (spike slice) |

**Discussion and change history** need no construct of their own: a discussion is a thing (a comment) linked to what it discusses, which is only added, and a change history is `history: kept` (M4-01.R4). **The approval workflows** are a one-of status and rules of their own until M4-05 adds workflow to the language.
