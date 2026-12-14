# Quorfee
## Idea: Lifecycle

> Draft, pending owner approval.
>
> Amended by the owner on 14 December 2026 ([Change 0006](changes/0006-role-groups-lifecycle-concerns.md)). Inception happens once per suite.

Every application built with Quorfee follows one lifecycle, from first idea to retirement. The same lifecycle also applies to the things that govern applications: profiles, organisational rules, processes, roles and skills. All of them are change-controlled in the same way.

The stages are:

- **Inception**: the owner's profile and rules (storage, security, branding, methods) are captured, once per suite. Each app in the suite confirms them rather than repeating Inception. A major re-inception is a new suite, migrated from the original.
- **Definition**: requirements are gathered by conversation, from documents or from an example.
- **Build**: the roles plan the work and produce the data model, data layer, screens, workflows and security.
- **Verification**: the app is security-reviewed and tested against its requirements.
- **Release**: the app is deployed to the owner's chosen hosting, packaged for its target platforms or published to a marketplace, if owner policy allows.
- **Operation**: the app is supported, monitored and kept secure while in use.
- **Improvement**: change requests, usage telemetry and monitoring results feed back into Definition as new changes.
- **Upgrade**: when the app or the Quorfee framework changes version, data is migrated safely and deployed apps are brought forward.
- **Retirement**: the app is decommissioned. The owner's data is exported or kept according to the owner's retention rules, never held by the platform.

Moving between stages passes a gate. Who satisfies each gate (an AI role, a human or both) is set by the owner's profile, not assumed. For individuals most gates can collapse into a single quick confirmation, and the same will apply to creatives when the games stream starts. For organisations they can be as formal as their rules require.

Every requirement should be traceable through code, tests, releases and the feedback that later changes it.

Each release is the starting point for the next. Decisions made during Build are kept as the app's memory, so a later change alters only what it sets out to alter (see [Consistency and Memory](CONSISTENCY.md)).
