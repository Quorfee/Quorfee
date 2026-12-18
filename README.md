# Quorfee

> [!IMPORTANT]
> **Work in progress: version 0, alpha.** Quorfee is being built in the open, public since 16 December 2026, and isn't ready to use yet. There is no release: the version is 0.0.0-dev, and every 0.x version is alpha. Until version 1.0, anything may change without notice, including the commands, the file formats and contracts, these documents and the licences.
>
> **Licensing may change before 1.0.** The intent behind Quorfee's licensing is settled ([Licensing Intent](LICENSING_INTENT.md)). The licences that deliver it ([ADR 0012](decisions/0012-licensing-and-embedding.md), [`LICENSES/`](LICENSES/) and [`REUSE.toml`](REUSE.toml)) may still change before version 1.0. Every released version stays available under the licence it was released under ([Contributor Licence Agreement](CLA.md), point 7). Nothing here is legal advice.

## Concept

Application development shouldn't be complicated. It shouldn't be expensive. It shouldn't be time consuming. But it should be flexible, it should be secure and it should absolutely respect your choices of privacy.

It also needs to balance creative power with guarded governance, especially in the modern business landscape. It needs a clear ethos, guardrails and control processes, without the burden of costly red tape.

The key concept of Quorfee is that any role of the application development process, from business process definition to user interface design to architecture approval, could be done by artificial intelligence or human intelligence if guided correctly.

Quorfee will provide all the tools, from AI frameworks to visual components, that organisations and individuals need to build any application, when they need it, with wide choice, safe guardrails and very low cost.

Quorfee is:

- **Minimalistic:** no built-in technologies, providers or abstraction layers, so no lock-in and no bottlenecks.
- **Adaptive:** it accepts informed choice and future improvement.
- **Open:** the owner of an app stack sets their own terms.
- **Governed:** owners choose how to govern, and the team leans in to that governance with trust.
- **Goal focused:** goals such as "must be OAuth 2.0 compliant" drive the design. Discussions and preferences don't limit it.
- **Role based:** it empowers subject matter experts, human or AI, within a team.
- **Layered:** each layer owns its own concerns and nothing leaks between them, so no single technology, Quorfee's own included, becomes a funnel.

Quorfee is a framework, not an app. It splits the slowly changing, suite-level architecture, defined up front, from the day-to-day work of building apps. Crucially, it isolates technology and technical decisions (which database, which ORM, which UI framework, which host) from the user requirements that deliver real value. Requirements are written in the users' language and never name products or vendors (open standards, as goals, are fine). Technology choices are suite-level adapters the owner can swap without changing a single requirement.

The approach is always "it just works" (the grunt work is handled by the framework) or "[informed choice](INFORMED_CHOICE.md)" regarding current IT technical limitations, never "get the wallet out" you can do it, but it's behind a paywall. [Adapters](ADAPTERS.md) bridge the gap between needs and technology, so the user doesn't need to know there is a gap. [Informers](INFORMERS.md) tell the team, human or AI, when a technological or logical limit is hit and a choice must be made. And nothing leaks between layers: each layer and role owns its own concerns, and they meet only through declared contracts ([No Leaking Between Layers](LAYERS.md)).

Quorfee is governed by the same principles it helps others follow. Where its own design seems to break them, that is a deliberate, recorded exception, held in the layer whose job it is ([Quorfee Applied to Itself](SELF_APPLIED.md)).

The examples in these documents (a golf society app, SQL Server, .NET and so on) illustrate the vision. They are not specifications, and none of them is meant to be built literally.

The [Vision and Ethos](ETHOS.md) document provides further guidance.

- [Ideas](IDEAS.md)
- [Examples](EXAMPLES.md)
- [Glossary](docs/GLOSSARY.md): one agreed definition for each term
- [Architecture overview](docs/ARCHITECTURE.md)
- [Quick start](docs/QUICKSTART.md): from an empty folder to a Quorfee-enabled project

Financial contributions to Quorfee's creator and its community are encouraged, and never a condition of using Quorfee. Use the Sponsor button, which [`.github/FUNDING.yml`](.github/FUNDING.yml) sets up.
