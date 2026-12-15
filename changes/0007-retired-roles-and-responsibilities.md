# Change 0007: Retired roles and responsibilities, and retiring a bundle default

- **Status:** Approved by the owner on 15 December 2026, in conversation, taking the recommendation in Quorfee/Quorfee#241 (and its earlier form in Quorfee/Quorfee#237). Applied: ADRs 0005 and 0009 note the amendment below. The contracts and the core follow in M3-01.T1 (Quorfee/Quorfee#237) and M3-01.T3 (Quorfee/Quorfee#241).
- **Kind:** Owner decision on two informers, with the amendments to two accepted ADRs that follow from it. No Vision document or idea document changes.
- **Requested by:** owner, in conversation, 15 December 2026
- **Drafted by:** an AI agent session, acting for the architect role (`guard-contracts`)
- **Gate:** owner (accepted ADRs change only with the owner's approval)
- **Builds on:** [ADR 0004](../decisions/0004-document-formats.md) (an id is never reused, even once retired), [ADR 0005](../decisions/0005-roles-and-responsibilities-format.md) ("split or merge: add the new files and retire the old, through a Change") and [ADR 0009](../decisions/0009-suite-and-app-repository-layouts.md) (a suite file replaces the default with the same id)

> This record's format is provisional. The Change format is settled by M2-06.

## What was raised

1. **A retired id has no mark** (Quorfee/Quorfee#237). ADR 0004 says an id is never reused, even once retired, and ADR 0005 says roles are split and merged by retiring the old ones. But neither `role/1` nor `responsibility/1` can mark a document as retired. So a retired id can only be kept reserved by memory or review.
2. **A suite can't remove a default** (Quorfee/Quorfee#241). ADR 0009 lets a suite file replace a bundle default with the same id, but not remove one. So a suite that splits, merges or renames a default role still has the original. M3-01.V2 speaks of "a removed role", and M3-01.R2 of "a role that no longer exists", which nothing could express.

The options for both were:

- **(a) An optional `retired` field** *(recommended)*: a document marked retired stays in its folder, so its id stays taken, and is no longer in use. A suite file with a default's id, marked retired, retires that default for the suite.
- **(b) The profile chooses which roles are in use** (M2-02), and the decision log (M2-06) keeps retired ids. Every check would then need history read, and responsibilities would still have no mark.
- **(c) Leave defaults always present**, and leave retired ids to review. A split would mean narrowing the default.

## The decision

**(a).** Both formats gain an optional field, `retired: true`, in a minor version: `role/1` and `responsibility/1` stay, and every document valid before is valid still.

1. **A retired document stays.** Its file keeps the id taken, so the id is never reused, and keeps its name and the rest for the record. Retiring is a Change, like any other change to a role or responsibility.
2. **A retired document is out of use.** A retired role holds nothing and fills no gate: its responsibilities are not counted as held, and an incompatible pair in it is not checked. A retired responsibility is neither held nor needed: a role still in use that holds it is refused, and no role need hold it.
3. **A suite retires a default** by adding a file with the default's id to its own folder, marked retired (ADR 0009's replacement, unchanged). `quorfee upgrade` reports it like any other replaced default.
4. **Reshaping, with this:** rename a role by changing `name`, as before. Split or merge one by adding the new files and marking the old ones retired. Every check runs on the documents in use, so retiring the only role that holds a responsibility is refused, as M3-01.R2 asks.
5. **A profile naming a retired role is refused** (M3-01.R2 and M3-01.V2), when roles are mapped to the profile's actors (M3-01.T5, Quorfee/Quorfee#240).

## What changes (applied)

- [ADR 0005](../decisions/0005-roles-and-responsibilities-format.md), "Reshaping roles": a note that the old files are marked `retired: true`, linking here.
- [ADR 0009](../decisions/0009-suite-and-app-repository-layouts.md), "Bundle defaults and the suite": a note that a suite file marked retired retires the default for the suite, linking here.

## What follows (in the open pull requests)

- **M3-01.T1** (Quorfee/Quorfee#237): `retired` added to both schemas and contracts, replacing each contract's decision that no field marks a retired document.
- **M3-01.T3** (Quorfee/Quorfee#241): the role registry reads `retired`, checks only the documents in use, and refuses a role in use that holds a retired responsibility.

## Informers for the owner

None.
