# Change 0030: Profile version 2, the owner-type catalogue and profile migrations

- **Status:** Proposed. Approved and applied when the owner approves the pull request that adds it, for M2-02.T1 (Quorfee/Quorfee#110).
- **Kind:** One contract gains a new major version: the profile, `profile/2`, in [`contracts/profile/v2/`](../contracts/profile/v2/profile.schema.json), with `profile/1` kept for the profiles already written. Two new contracts beside it: the owner-type catalogue, `owner-types/1` ([`owner-types.json`](../contracts/profile/owner-types.json)), and the profile migration, `profile-migration/1`, with the first migration, [`profile-1-to-2.json`](../contracts/profile/migrations/profile-1-to-2.json). No Vision document changes. No Feature, Requirement, Test or Task is added, removed or reworded.
- **Requested by:** owner, 21 December 2026, asking for M2-02 to start ("Both"); under the owner's rule that a contract change is always recorded as a Change ([Change 0015](0015-change-and-log-commands-in-the-cli-and-tool-server-contracts.md))
- **Drafted by:** an AI agent session, acting for the architect role (`guard-contracts`), working M2-02.T1
- **Gate:** owner (every contract is changed only through a Change, [contracts/README.md](../contracts/README.md) and each contract's status line)
- **Builds on:** [Change 0017](0017-setup-interview-profile-and-interview-command.md), which wrote `profile/1` as provisional until M2-02; [M2-02](../backlog/features/M2-02.md)

> This record's format is provisional, as Change 0018's is.

## What changes

1. **`profile/2`** ([profile contract](../contracts/profile/README.md)) keeps every `profile/1` field and adds:
   - `owner`, required once the profile is set up: who owns the suite, as the profile names people;
   - `gates`, optional: who holds a gate's responsibility when it isn't the owner, each holder a person or an AI role;
   - `profile-changes`, optional: whether a change to the profile waits at its gate, and which gate.
   Rules 6 to 10 and decisions 4 to 8 are added; rule 4 now says a major version comes with a migration.
2. **The owner-type catalogue**, `owner-types/1`, version 1.0.0, lists `organisation` and `individual`. A profile's `owner-type` is an id in it, and the default flow offers exactly those not retired. A new owner type is a new version of the catalogue, through a Change, with no change to the core or the profile's schema (M2-02.R3). No game-specific type is shipped.
3. **Profile migrations**, `profile-migration/1`: data, one major version at a time, with four kinds of step (`set`, `rename`, `remove`, `supply`). `profile-1-to-2.json` sets the format and asks who the owner is, for a profile that is set up.

The core still writes `profile/1` until M2-02.T2 (Quorfee/Quorfee#111) moves it to `profile/2`, with storage, validation, migration in the core and the plain-English diff.

## Why this shape

- **`owner` makes it a major version.** Every gate needs a holder from the start, and the owner is the default, so the profile names them. A `profile/1` profile can't say who that is, so the migration asks.
- **Owner types are data with a version**, rather than an enum in the schema, so adding one changes no schema and no core.
- **Migrations are data**, so every reader applies the same steps, and the steps are checked against a schema.
