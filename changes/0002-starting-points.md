# Change 0002: Starting points, the starter repository and pinned technology

- **Status:** Approved by the owner on 13 December 2026, with both informers decided as recommended. Edits applied.
- **Kind:** Suite-level change to Quorfee's own suite (ideas and backlog). No Vision document changes.
- **Requested by:** owner, in conversation, 13 December 2026
- **Drafted by:** an AI agent session, acting for the architect role
- **Gate:** owner (Quorfee's own profile: ideas and backlog changes need owner approval)
- **Builds on:** [Change 0001](0001-suite-repository.md), the suite repository

> This record's format is provisional. The Change format is settled by M2-06. Until then, this file holds the change record. The owner approved the change on 13 December 2026, and the edits in sections 1 to 6 have been applied exactly as written below, with one correction: the new Test in section 4 is M5-02.V4, added after M5-02.V3, because M5-02.V3 already existed and IDs are never reused.

## What

Say how a team gets from nothing to building apps, and where pre-made content and libraries are allowed to come from:

1. **Three starting points, in one chain.** The **Quorfee bundle** holds no technology. **The owner's suite** adds the adapters the owner chose, with their versions pinned. **Each app** inherits a pinned copy of its suite (M2-07).
2. **A ready-made starter repository.** At each bundle release, Quorfee publishes a starter repository. It holds the bundle exactly as `quorfee init` would install it with no answers given yet. It is a convenience, not a second source. It carries the bundle's version and integrity hash, so `quorfee status` and `quorfee upgrade` work on it just as on a fresh `init`. It holds no adapters, technology libraries, profile answers or sample-domain content. On first use it starts the profile interview.
3. **Published through repository adapters, never assumed.** A hosting service's "template repository" feature is one way to offer the starter, through that service's adapter. At least one way needs nothing to buy and works offline, such as a downloadable archive or folder.
4. **Technology and libraries are pinned in the suite.** The profile records each adapter the owner selects, with its version and integrity hash. It also records each library that adapter brings into an app, with its version and licence. Apps inherit these pins. An app may add an adapter. Changing an inherited pin is an override: it raises an informer or goes through a suite-level Change.
5. **Generated apps build from the pins and never need Quorfee.** An app's build takes its libraries from the pins, not from the bundle. With Quorfee and the suite removed, the app still builds and runs. How any Quorfee runtime code may enter an app is left to the embedding model in M0-04.
6. **The owner's suite is the place for "baked-in" technology.** An organisation can keep a configured suite with its approved adapters and libraries, and start every app from it. That is a choice in the owner's own profile, never a Quorfee default.

The idea text is in section 1. The backlog edits are in sections 2 to 6.

## Why

- The owner described the intended way of working: clone a ready-made Quorfee repository, have the team's roles configure it through pull requests, then build apps the same repository-centred way, with libraries baked in.
- Most of it is already in the backlog: the bundle (M1-01), `quorfee init` (M1-02), the profile interview (M2-01) and suite-to-app inheritance (M2-07). Three things are missing:
  - A clone of a plain template repository has no upgrade path. It drifts from the bundle, and nothing records which version it came from. The starter needs to *be* the bundle, stamped with its version.
  - The backlog doesn't say where "baked-in" libraries are allowed to live. Putting technology in the Quorfee starter would break the Minimalistic and Layered principles, and M1-01.R3 already forbids adapters in the bundle. The owner's suite is the right place, and the backlog should say so.
  - Nothing pins the versions of the adapters and libraries a suite chose, so two apps in the same suite could quietly build against different versions.

## Vision check

| Principle or rule | How the change meets it |
|---|---|
| Minimalistic | The Quorfee starter holds no technology. It is generated from the bundle, not maintained beside it, so nothing new needs keeping in step. |
| Adaptive | Pins are recorded, so they can be changed deliberately. A pin change is a Change, offered to each app through its own gate (M2-07.R4). |
| Open | One form of the starter needs nothing to buy and works offline. Apps build without Quorfee or the suite. Each pinned library's licence is recorded, so licence consequences can be raised as informers (M4-03). |
| Governed | Pins and overrides go through Changes and gates. The starter carries an integrity hash and, after M10-03, a signature. |
| Goal focused | Requirements are untouched. Technology appears only in adapters and their pins. |
| Role based | No change to roles. Roles configure the suite through Changes, as before. |
| Layered | Bundle, suite and app stay separate layers. Technology enters only at the suite, through adapters. The starter is checked for adapters and sample-domain content. |
| Quorfee applied to itself | Quorfee's own suite may publish its starter through a hosting service's template feature. That is a product named inside an adapter, covered by exception E4, and a choice in Quorfee's own profile. **No new exception is needed.** |

Conclusion: no conflict with the Vision. One reading of the owner's request would conflict: putting technology libraries in the *Quorfee* starter. This change rules that out and gives those libraries a place in the owner's suite instead.

## Proposed edits

### 1. `SUITE_REPOSITORY.md`

Add this section after "### Inside the suite, or standalone":

```markdown
### Starting points

Getting from nothing to building apps goes through three starting points, each built on the one before:

- **The Quorfee bundle.** Skills, role definitions, workflows, schemas and templates. It holds no technology, no adapter and no answers. `quorfee init` installs it into a new suite repository.
- **A ready-made starter.** For anyone who would rather copy than run a command, each bundle release is also published as a starter repository: the bundle already installed, stamped with its version so it can be checked and upgraded later. It is the same thing as a fresh `init`, never a second source. One form of it always needs nothing to buy and works offline. On first use it starts the setup interview.
- **Your suite.** Once the owner has answered the interview and the team has added its rules, roles and skills, the suite records the adapters the owner chose, and pins their versions and the libraries they bring. Each new app starts from the suite and inherits those pins. This is where "baked-in" technology belongs: an organisation can keep a suite with its approved technology and start every app from it.

Technology never goes into the Quorfee bundle or the starter. It enters a suite only through the adapters its owner chose. An app built from the suite takes its libraries from the pins, and still builds and runs if Quorfee and the suite are taken away.
```

### 2. `ISSUES.md`: conventions for agents

Add this sentence to the end of the "Suite repository" bullet:

```markdown
A suite starts from the Quorfee bundle, either through `quorfee init` or from the ready-made starter generated from it (M2-08). Neither holds an adapter, technology library or profile answer. Technology enters a suite only through the adapters its profile selects, pinned with their libraries, and apps inherit the pins.
```

### 3. `ISSUES.md`: new Feature M2-08

Add after M2-07, before the `---` that ends Iteration 2:

```markdown
## M2-08: Starting points: the starter repository and pinned technology
- **Type:** Feature
- **Milestone:** Iteration 2 – Profiles, adapters, rules and change records
- **Labels:** platform, suite
- **Owning role:** architect
- **Layer:** Suite level
- **Depends on:** M1-01, M1-02, M2-02, M2-07
- **Context:** SUITE_REPOSITORY.md, ADAPTERS.md, LAYERS.md, LICENSING_INTENT.md

A team can start from a ready-made starter repository instead of running `quorfee init`, with the same result. Once the owner has chosen adapters, the suite pins them and the libraries they bring, and every app inherits the pins.

### M2-08.R1: The starter repository is the bundle, already installed, never a second source
- **Type:** Requirement
- **Kind:** Constraint
- **Principle:** Minimalistic
- **Source:** SUITE_REPOSITORY.md

**Acceptance criteria**
- [ ] A starter is generated from each bundle release by the same steps as a non-interactive `quorfee init` with no answers given.
- [ ] It carries the bundle version and integrity hash, and `quorfee status` and `quorfee upgrade` work on it as on a fresh `init`.
- [ ] It holds no adapter, technology library, profile answer or sample-domain content.
- [ ] On first use it starts the profile interview (M2-01).

### M2-08.R2: The starter can be had with nothing to buy, and no hosting service is assumed
- **Type:** Requirement
- **Kind:** Functional
- **Principle:** Open
- **Source:** SUITE_REPOSITORY.md, INFORMED_CHOICE.md

**Acceptance criteria**
- [ ] Each repository adapter declares whether, and in what form, it can offer the starter.
- [ ] At least one form needs nothing to buy and works offline.
- [ ] A hosting service's template feature, where used, is offered through that service's adapter and is never the only way.

### M2-08.R3: A suite pins its adapters and their libraries, and its apps inherit the pins
- **Type:** Requirement
- **Kind:** Functional
- **Principle:** Governed
- **Source:** SUITE_REPOSITORY.md, ADAPTERS.md

**Acceptance criteria**
- [ ] The profile records each selected adapter with its version and integrity hash, and each library that adapter brings into an app with its version and licence.
- [ ] An app inherits the pins through its pinned copy of the suite (M2-07.R3).
- [ ] An app may add an adapter. Changing an inherited pin fails `quorfee check` and raises an informer, unless it comes through a suite-level Change.
- [ ] `quorfee status` lists the pins and shows which apps are behind the suite's pins.

### M2-08.T1: Write the starter specification and the pin schema
- **Type:** Task
- **Owning role:** architect
- **Responsibility:** guard-contracts
- **Area:** contracts
- **Needs owner approval:** Yes
- **Implements:** M2-08.R1, M2-08.R3

Includes the owner's choice on where an app's libraries come from at build time (see the informer in Change 0002).

### M2-08.T2: Generate and publish the starter with each bundle release
- **Type:** Task
- **Owning role:** release-engineer
- **Responsibility:** maintain-pipeline
- **Area:** .github
- **Implements:** M2-08.R1, M2-08.R2

### M2-08.T3: Implement pin recording, inheritance and status in the core
- **Type:** Task
- **Owning role:** application-developer
- **Responsibility:** build-app
- **Area:** core
- **Implements:** M2-08.R3

### M2-08.T4: Declare starter forms in the reference repository adapter
- **Type:** Task
- **Owning role:** application-developer
- **Responsibility:** build-app
- **Area:** adapters
- **Implements:** M2-08.R2

Offers at least the offline form. A hosting service's template feature, if offered, is an addition.

### M2-08.V1: The starter and a fresh `init` give the same suite
- **Type:** Test
- **Verifies:** M2-08.R1, M2-08.R2
- **Test level:** Integration

Run a non-interactive `quorfee init` in an empty folder. Separately, unpack the offline starter for the same bundle release. Apart from ids and timestamps, `.quorfee/` is the same in both. `quorfee status` and `quorfee upgrade` succeed on both, and a tampered starter is refused.

### M2-08.V2: The starter holds no technology
- **Type:** Test
- **Verifies:** M2-08.R1
- **Test level:** Contract

The starter validates against its schema, contains no adapter and no technology library, has an empty profile, and a scan finds no sample-domain term from `samples/`.

### M2-08.V3: Apps inherit the pins, and an override is refused
- **Type:** Test
- **Verifies:** M2-08.R3
- **Test level:** Integration
- **Sample domains:** Both

In a suite with one adapter pinned, create one app inside the suite and one standalone. Both show the pin in `quorfee status`. Adding a second adapter in one app is accepted. Changing the inherited pin in an app fails `quorfee check` and raises an informer. A new pin made through a suite-level Change is offered to both apps through their gates, and `status` shows each app behind until it accepts.
```

### 4. `ISSUES.md`: M5-02 (plan-and-build orchestration)

Change "**Depends on:** M5-01, M4-01, M4-06, M4-07" to "**Depends on:** M5-01, M4-01, M4-06, M4-07, M2-08".

Add a new Requirement after M5-02.R3:

```markdown
### M5-02.R4: Generated apps build from the suite's pins and never need Quorfee
- **Type:** Requirement
- **Kind:** Constraint
- **Principle:** Layered
- **Source:** LAYERS.md, SUITE_REPOSITORY.md

**Acceptance criteria**
- [ ] A generated app's build takes its libraries only from its suite's pins (M2-08.R3), never from the bundle.
- [ ] With Quorfee and the suite removed, the app still builds and runs.
```

In M5-02.T1, change "**Implements:** M5-02.R1, M5-02.R2, M5-02.R3" to "**Implements:** M5-02.R1, M5-02.R2, M5-02.R3, M5-02.R4".

Add a new Test after M5-02.V3:

```markdown
### M5-02.V4: A generated app builds from its pins and without Quorfee
- **Type:** Test
- **Verifies:** M5-02.R4
- **Test level:** End-to-end
- **Sample domains:** Both
- **Technology profiles:** A (.NET)

Generate each sample app, then copy the app repository to a machine with neither Quorfee nor the suite present. It builds and starts. Every library it uses matches a pin, and none comes from the bundle.
```

### 5. `ISSUES.md`: M9-07 (upgrade deployed apps)

Replace the Feature description with:

```markdown
When a new Quorfee bundle, library or adapter version is released, assess each deployed app and raise an upgrade change. A library or adapter upgrade first changes the suite's pins (M2-08), which then reach each app through its own gate (M2-07.R4). Apply library and data migrations, and redeploy through the normal gates. How Quorfee runtime code, if any, is upgraded depends on the embedding model chosen in M0-04.
```

### 6. `ISSUES.md`: M1-01 (bundle format)

No change to the requirements. Add this sentence to the end of the Feature description:

```markdown
Each release is also published as a ready-made starter repository (M2-08).
```

## Not changed, but worth noting

- **M1-01.R3** already says the bundle holds no adapters. This change keeps that rule and applies it to the starter too.
- **M0-04** (licence and embedding model) still decides whether Quorfee ships runtime code into generated apps, and under which licence. This change only says that any such code arrives pinned like every other library, and never makes the app depend on Quorfee.
- **M10-03** (signed releases) will cover the starter as well, since the starter is generated from a release. No edit is proposed.

## Informer 1: where an app's libraries come from at build time

**Limit hit:** an app must build without Quorfee or the suite (M5-02.R4), but its libraries have to come from somewhere. Storing them in the repository conflicts with keeping large binary assets out of it ([SUITE_REPOSITORY.md](../SUITE_REPOSITORY.md)). Fetching them depends on a package source still being there.

**Options:**

1. **Fetch by pin.** The app records each library's version and integrity hash, and its build fetches them from the package source the adapter names. *Consequences:* small repositories and normal tooling; a build fails, loudly, if the source withdraws a version.
2. **Keep a copy in the app repository.** *Consequences:* builds offline and forever; large repositories, and the repository adapter may raise an informer about binary size.
3. **Fetch by default, and offer a copy as an informed choice** through the adapter, for owners who need long-term or offline builds. *Consequences:* the right default for most owners; adapters must support both.

**Recommendation:** option 3, settled in M2-08.T1 with the owner's approval.

**Decided by:** owner, 13 December 2026: option 3. Libraries are fetched by pin by default, and a copy in the app repository is offered through the adapter as an informed choice. M2-08.T1 writes this into the starter specification and pin schema.

## Informer 2: starting a new suite from an existing suite

**Limit hit:** an organisation may want a "golden" suite that other suites (for other departments, say) start from. M2-07 defines inheritance from a suite to an app, not from one suite to another.

**Options:**

1. **Copy only.** A new suite starts as a full copy of an existing one (export is already required by M2-07.R2), then goes its own way, with no link back. *Consequences:* nothing new to build; later improvements to the original don't reach the copy unless someone copies them by hand.
2. **Layered suites.** A suite can inherit from a parent suite, the same one-way, pinned way an app inherits from its suite. *Consequences:* improvements flow down through gates; it adds a level to inheritance, checks and `status`, which the backlog doesn't plan yet.
3. **Copy now, layered suites later**, raised as a separate Change when an organisation owner needs it. *Consequences:* keeps this change small and leaves the door open.

**Recommendation:** option 3. No backlog edit is proposed for it in this change.

**Decided by:** owner, 13 December 2026: option 3. A new suite may start as a full copy of an existing one. Layered suites are left for a separate Change, raised when an organisation owner needs them.

## Approval

- [x] Owner approves the idea text in section 1 (13 December 2026). Applied.
- [x] Owner approves the backlog edits in sections 2 to 6 (13 December 2026). Applied.
- [x] Informer 1, where an app's libraries come from: option 3, as recommended.
- [x] Informer 2, starting a suite from a suite: option 3, as recommended.
