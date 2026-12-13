# Quorfee
## Idea: The Suite Repository

> Approved by the owner on 13 December 2026 as an idea document, through [Change 0001](changes/0001-suite-repository.md), and amended through [Change 0002](changes/0002-starting-points.md). It expresses the owner's intent and is not part of the Vision.

*One place for everything a suite knows.*

The people and AI roles building Quorfee already work together through plain text in a repository. They read the Vision, the ideas and the backlog there, propose changes there and keep their decisions there. Quorfee should give everyone who uses it the same way of working.

### The idea

- Setting Quorfee up starts with a **suite repository**: a shared, versioned store of plain-text files.
- The suite repository holds the suite level: the profile, rules, roles, responsibilities, skills, governance, adapter choices, theme and decision log.
- Each app either lives inside the suite repository or has its own **app repository**, which inherits the suite's files.
- Everything an app's development produces lives with the app: its requirements, its memory ([Consistency and Memory](CONSISTENCY.md)), its issues, change records, tests and code.

Version control, change control, shared knowledge and configuration then all live in one place, and it is a place the work needed anyway. Nothing extra has to be built, bought or kept in step.

### What "repository" means here

To Quorfee, a repository is anything that can:

- store files and keep a full history of every change: what changed, who changed it and why;
- be shared with the team, human and AI, with access the owner controls;
- hold a proposed change apart until it passes its gate;
- be copied in full by its owner at any time, history included.

That is the contract. Which technology provides it is the owner's choice.

### Chosen through an adapter

- The repository is a capability like storage, hosting or identity. The owner chooses a **repository adapter** in their profile ([Adapters](ADAPTERS.md)).
- The reference adapter wraps a distributed version control system (for example git). It is a proof, not a default.
- What hosting services add on top of a repository, such as issue tracking, review, protected branches and permissions, is provided by separate adapters and never assumed. A suite works with none of them.
- **It just works.** If the owner has no preference, setup proposes a free option that runs on the owner's own machine. A hosted or paid option is offered as an [informed choice](INFORMED_CHOICE.md), never assumed.
- Every repository adapter knows its own limits. For example, if a store can only grant access to the whole repository, it can't enforce a gate on one folder. The adapter raises an [informer](INFORMERS.md) with the options instead of quietly weakening the gate.
- The profile that names the repository adapter is kept in the repository it describes. Changing the adapter is a suite-level Change, and it moves the whole history across.

### Plain text that people and machines both read

- The documents are Markdown, so people and AI roles read and write the same files with no special tools.
- Anything a machine must check, such as fields, ids and links, has a declared structure and a schema, so `quorfee check` can validate it. This meets the rule that contracts are plain, open formats with schemas ([No Leaking Between Layers](LAYERS.md)).
- The exact format is a contract, settled in a decision record. This document doesn't fix it.

### Inheritance

- **It flows one way, from the suite to the app.** An app can add to what it inherits, such as rules or roles of its own. It can never quietly override it. If an app needs an override, an informer is raised or a suite-level Change is proposed.
- **An app repository keeps a pinned copy of what it inherits**, stamped with the suite version and an integrity check. It never relies on a live link. If the app repository is cut off from the suite, or handed to another owner, it still makes complete sense. A generated app never needs Quorfee, or the suite, to run or be maintained ([No Leaking Between Layers](LAYERS.md), [Open](ETHOS.md#3-open)).
- **A suite change reaches each app as a Change in that app**, through the app's own gate. An app can deliberately stay on an earlier suite version for a while, and `quorfee status` shows which suite version each app is on.
- An app inside the suite repository follows the same rules, just without the copy.

### Inside the suite, or standalone

- **Inside the suite repository** is the simplest choice: one history and one place to look. It suits individuals and small suites.
- **A standalone app repository** has its own access, releases and history. It suits an app that is handed over, sold, published to a marketplace or worked on by a different team.
- The choice can change later. An app moved out of the suite repository takes its history with it.

### Starting points

Getting from nothing to building apps goes through three starting points, each built on the one before:

- **The Quorfee bundle.** Skills, role definitions, workflows, schemas and templates. It holds no technology, no adapter and no answers. `quorfee init` installs it into a new suite repository.
- **A ready-made starter.** For anyone who would rather copy than run a command, each bundle release is also published as a starter repository: the bundle already installed, stamped with its version so it can be checked and upgraded later. It is the same thing as a fresh `init`, never a second source. One form of it always needs nothing to buy and works offline. On first use it starts the setup interview.
- **Your suite.** Once the owner has answered the interview and the team has added its rules, roles and skills, the suite records the adapters the owner chose, and pins their versions and the libraries they bring. Each new app starts from the suite and inherits those pins. This is where "baked-in" technology belongs: an organisation can keep a suite with its approved technology and start every app from it.

Technology never goes into the Quorfee bundle or the starter. It enters a suite only through the adapters its owner chose. An app built from the suite takes its libraries from the pins, and still builds and runs if Quorfee and the suite are taken away.

### What stays out of the repository

- **Secrets.** They are never stored in a repository. They stay in the owner's secret store, reached through its own adapter.
- **The owner's live data.** It stays in the storage the owner chose ([Data Storage](DATA_STORAGE.md)). The repository holds what the data means, never the data.
- **Large binary assets**, unless the repository adapter can handle them. If it can't, it raises an informer.
- **The repository's own tooling, from the user's point of view.** Nobody has to learn it. Chat and the browser way in keep it out of sight for anyone who doesn't want it.

### What it gives

- One place to look for anything about a suite or an app.
- History, attribution and audit come built in, without being built.
- People and AI roles work from the same source: every session starts by reading the repository, not by asking someone to explain things again.
- The owner can take everything, history included, and leave at any time.
- Quorfee works the way it is built.
