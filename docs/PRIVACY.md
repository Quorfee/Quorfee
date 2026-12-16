# Quorfee's privacy statement

- **Status:** Proposed. It takes effect when the owner approves the pull request that adds it (needs owner approval: yes).
- **Feature / Task:** M0-04 / M0-04.T4 (Quorfee/Quorfee#95)
- **Implements:** [M0-04.R5](../backlog/features/M0-04.md#m0-04r5-owners-control-storage-ai-provider-and-telemetry)
- **Drafted by:** an AI agent session, acting for the privacy and compliance officer role (`assess-privacy`)
- **Related:** [DATA_STORAGE.md](../DATA_STORAGE.md), [ETHOS.md](../ETHOS.md) principle 3 (Open), [SUITE_REPOSITORY.md](../SUITE_REPOSITORY.md), [ADR 0007](../decisions/0007-ai-provider-abstraction.md) (AI providers), [ADR 0012](../decisions/0012-licensing-and-embedding.md) (what of Quorfee ends up in an app)

> **This is not legal advice**, and it is not a privacy policy for any app. It says what Quorfee, the framework, does and doesn't do with data, so an owner can choose knowingly. An app built with Quorfee is its owner's, and so is its privacy policy. A review by a lawyer is recommended before version 1.0 ([Change 0013](../changes/0013-outside-contributions-and-lawyer-review.md)).

## In plain English

- **You choose where your data is stored.** Quorfee stores nothing of yours anywhere you didn't choose.
- **You choose which AI provider sees your work.** By default it is the AI tool you are already using. Quorfee never sends a prompt or data to a provider your profile doesn't name.
- **You choose whether there is any telemetry.** In the apps you build it is off until you switch it on, it collects only what its list says, and it goes only where you choose.
- **Quorfee itself collects nothing.** It is a framework you run, not a service. It has no account to sign up for and no server that receives your data, and it doesn't report usage back to anyone.

## What Quorfee is, for privacy

Quorfee is a framework: a command line tool, a tool server, a bundle of files installed into your own repositories, and adapters to technology you choose. You run all of it yourself, on your own machines or a host you choose. The Quorfee project runs no service that your data passes through.

So the data in your suite and apps is held by you and the technology providers you choose, on their terms. Quorfee's job is to make sure it goes only where you said.

## 1. You control storage

| What | Where it is kept | Source |
|---|---|---|
| Your suite and apps: profile, rules, roles, requirements, Changes, decisions, memory | Your own repositories, with the repository technology you choose through an adapter | [SUITE_REPOSITORY.md](../SUITE_REPOSITORY.md), [ADR 0010](../decisions/0010-repository-capability.md) |
| Your apps' live data | The storage you choose, through a storage adapter. The repository holds what the data means, never the data | [DATA_STORAGE.md](../DATA_STORAGE.md), [SUITE_REPOSITORY.md](../SUITE_REPOSITORY.md) |
| The tool server's callers and its access log | `callers.json` and `access.log`, in Quorfee's own folder for your account on your machine, readable by you only. Never in a repository, and never sent anywhere. `callers.json` holds each caller's name and only a hash of their token. `access.log` records when each call came, from which caller, what was asked, whether it was allowed and how it ended: never a token, a tool's input or anything from your suite. It grows until you clear it | [Tool server contract](../contracts/tool-server/README.md) (M1-04) |
| Secrets, such as keys and passwords | Your own secret store, through its own adapter. Never in a repository, a log or a Change | [SUITE_REPOSITORY.md](../SUITE_REPOSITORY.md), [ADR 0007](../decisions/0007-ai-provider-abstraction.md) |

- **It just works, or informed choice.** If you have no preference, setup proposes a free option that runs on your own machine. A hosted or paid option is offered as an informed choice, never assumed.
- **No lock-in.** An app built with Quorfee doesn't need Quorfee, or its suite, to run ([SUITE_REPOSITORY.md](../SUITE_REPOSITORY.md); [ADR 0012](../decisions/0012-licensing-and-embedding.md), the embedding model). Its data stays where you put it.
- **Your data stays out of tests and previews.** Previews are kept apart from production and your data (M5-07.R2).

## 2. You control the AI provider

- **The default provider is your own AI tool**, the one you switched Quorfee on from. With it, your work goes nowhere your tool doesn't already send it ([ADR 0007](../decisions/0007-ai-provider-abstraction.md)).
- **You can put any role on another provider, including a model running on your own machine**, in your profile.
- **Only providers your profile names are ever called.** Each provider adapter declares the hosts it talks to, and nothing else is allowed (M3-04.R2).
- **Keys come only from your secret store** and are handed to a provider adapter only while it runs (M3-04.R2).
- **Providers' terms are respected.** Each provider adapter links its provider's terms. A planned use that may conflict with them, such as sending a kind of data the provider doesn't accept, raises an informer before the first call (M3-04.R3). What you send a provider is covered by that provider's own terms and privacy policy ([LICENSING_INTENT.md](../LICENSING_INTENT.md), point 4).
- **Cost is shown, not hidden.** Every use reports what it cost, where the provider says (M3-08).

## 3. You control telemetry

**In the apps you build:**

- **Usage telemetry is off by default**, behind a switch you control. The data it collects is written in a list, and it is stored only where you choose (M9-02.R1).
- **Error and performance monitoring** has the same controls, and **personal data is removed before anything is stored** (M9-03.R1).
- What either finds feeds back into your own development process, as change issues that go through your own gates (M9-04).

**In Quorfee itself:**

- **Quorfee collects no telemetry.** The command line tool, the tool server and the adapters don't report usage, errors or anything else to the Quorfee project or to anyone else.
- If that is ever proposed, it would be a Change for the owner's approval, and it would follow the same rules as an app's: off by default, a written list of what it collects, and nothing sent without the person running Quorfee switching it on.

## Personal data in the apps you build

You own your apps, so you decide what personal data they hold and why, and you are responsible for it under the law that applies to you. Quorfee helps you do that knowingly:

- **Compliance goals are requirements.** A requirement may name a goal such as GDPR, and it is checked like any other ([ETHOS.md](../ETHOS.md) principle 5).
- **Every app gets an inventory of the personal data it handles**: its purpose, how long it is kept and where it is stored. Personal data with no stated purpose is flagged (M5-11.R1).
- **Data handling is checked** against your rules and the compliance goals you named. Data leaving the boundaries you chose raises an informer (M5-11.R2).
- **No app is released until its data processing is approved** (`approve-data-processing`), by whoever your profile gives that responsibility (M5-11.R3). Quorfee gives no legal advice: findings that need legal judgement say so.
- **Retirement** happens only through a Change you approve. Your data is returned in an open format, and nothing is left behind except what your retention rules keep (M9-08.R1).

## Quorfee's own repository

Quorfee's own repository holds no one's personal data other than what version control records about each change: the name and email address the contributor's tool attaches to it. Once the repository is public, that record is public too. A contributor can use an address their hosting service provides, to keep their own address private.

## What delivers each promise

The promises above become true as their Features are built. Until then, this statement says what Quorfee is being built to do.

| Promise | Delivered by | Status |
|---|---|---|
| Storage is the owner's choice | [ADR 0009](../decisions/0009-suite-and-app-repository-layouts.md), [ADR 0010](../decisions/0010-repository-capability.md); M4-03 (storage adapters) | Decided; storage adapters in Iteration 5 |
| Secrets stay in the owner's secret store | [SUITE_REPOSITORY.md](../SUITE_REPOSITORY.md), [ADR 0007](../decisions/0007-ai-provider-abstraction.md); M3-04 | Decided; built in Iteration 3 |
| Only named AI providers are called | [ADR 0007](../decisions/0007-ai-provider-abstraction.md); M3-04 | Decided; built in Iteration 3 |
| App telemetry and monitoring off by default | M9-02, M9-03 | Planned; Iteration 10 |
| Personal data inventory, checks and approval before release | M5-11 | Planned; Iteration 6 |
| Retirement returns the owner's data | M9-08 | Planned; Iteration 10 |
| Quorfee itself collects nothing | This statement | Committed: the owner's decision, 15 December 2026 |

## Decisions made beyond the requirements

Recorded so the next change reads them rather than re-deciding them ([CONSISTENCY.md](../CONSISTENCY.md)):

1. **It is a statement about the framework, not a policy for apps.** Each owner writes their own app's privacy policy; Quorfee gives them the inventory and review to write it from (M5-11).
2. **New commitments are marked.** Everything above comes from an accepted decision or a planned Feature, which is named, except "Quorfee itself collects nothing", which this statement adds. The owner chose to keep it on 15 December 2026, from the informer raised in the session that drafted this file.
3. **It lives in `docs/`**, as guidance for people, and links to the decisions rather than repeating them.
