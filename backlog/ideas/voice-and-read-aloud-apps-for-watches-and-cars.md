# Voice-activated, read-aloud apps for watches and cars

- **Raised:** 20 December 2026, by the owner, in conversation

Voice-activated, read-aloud versions of an app for Wear OS, Android Auto and, eventually, Tizen.

The thought is that an app defined once in Quorfee could also reach places where a person can't, or shouldn't, look at a screen or type: a watch on their wrist, or a car they are driving. There, the app is used by speaking to it, and it answers by reading aloud.

## How it relates to what is already there

- **These are targets for the apps Quorfee builds, not for Quorfee itself.** Quorfee's own tooling (its CLI, packs and quick start) doesn't run on Android, and nothing here changes that. Generated apps are different: Android is already a planned target for them ([NATIVE_APPS.md](../../NATIVE_APPS.md), [M6-01](../features/M6-01.md), [M6-04: Android packaging](../features/M6-04.md)). Wear OS and Android Auto would sit beside that as further form factors, and Tizen beyond them.
- **Form factor is the owner's choice** ([FORM_FACTOR.md](../../FORM_FACTOR.md)). A watch or a car is one more form factor an owner could pick, reached through adapters like any other.
- **Requirements must not assume a screen.** The feasibility spike's review already noted that the requirements language may need a way to describe what a person sees and does without assuming a screen, "so voice or command-line apps aren't quietly ruled out" ([spikes/feasibility/REVIEW-V4.md](../../spikes/feasibility/REVIEW-V4.md); [ETHOS.md](../../ETHOS.md), principle 5). This idea is a concrete reason to keep that door open in the requirements language ([M4-01](../features/M4-01.md)).
- **Consistent, but adapted to each form factor** ([USER_INTERFACE.md](../../USER_INTERFACE.md)). A read-aloud version would keep the suite's behaviour while adapting to a voice-first, glance-only setting, much as a phone adapts to rotation.

## Things to think about when it is firmed up

- Which parts of an app make sense by voice alone, and how an app says which of its actions are safe to offer in a car.
- Platform rules for in-car and watch apps can be strict about what may be shown or done while driving. Where a requirement can't be met on such a target, that is an informer for the owner, not a quiet workaround ([INFORMERS.md](../../INFORMERS.md)).
- Read-aloud overlaps with accessibility goals such as WCAG, which requirements may already name.
