<!--
Start the title with the Task's ID, for example "M0-03.T3: Add contribution rules and templates".
A pull request that isn't a Task (a Change record, a backlog change) starts with what it is,
for example "Change 0007: ..." or "M0-03 spec: ...".
-->

<Task ID> (Quorfee/Quorfee#<task issue>), part of Feature <Feature ID> (Quorfee/Quorfee#<feature issue>). Implements <Requirement IDs>.

Closes #<task issue>

## Changes

- <what changed, and where>

## Test results

<!--
Each Test in the spec that this pull request can run: its ID, how it was run and the result.
Say plainly which Tests weren't run, and why. A Test is verified by someone other than whoever
built the Task, unless the profile records that as an informed choice.
-->

- **<Test ID>:** <how it was run>: <pass or fail, with the evidence>

## Decisions made beyond the requirements

<!-- Recorded so the next change reads them rather than re-deciding them (CONSISTENCY.md). Say where each is written down. -->

- <decision, and where it is recorded, or "none">

## Informers and challenges

<!--
A limit hit, a choice to make, or an improvement nobody asked for: set out the options, the
consequences of each and a recommendation, and say who decides (INFORMERS.md). Never work
around a limit quietly, and never default to a paid option. Write "none" if there are none.
-->

- <informer or challenge, or "none">

## Security note for the Security Officer

<!-- Where security is touched: what changed and why it is safe. Otherwise say it touches no security. -->

- <note>

## Definition of Done

- [ ] **Tests:** included, and passing.
- [ ] **Docs:** updated where the change affects them.
- [ ] **Secrets:** none. No secret or owner's live data is in the change.
- [ ] **No leaks between layers:** each change sits in the layer whose job it is ([LAYERS.md](https://github.com/Quorfee/Quorfee/blob/main/LAYERS.md)), and any leak that seemed necessary is raised above as a challenge or an informer.
- [ ] **Security note:** written above, where security is touched.
- [ ] **Contributor Licence Agreement:** I accept the [Quorfee Contributor Licence Agreement](https://github.com/Quorfee/Quorfee/blob/main/CLA.md) for this contribution and any later ones. *(Not needed for the maintainer's own work, or for agent sessions working for the maintainer: tick it or delete it.)*
