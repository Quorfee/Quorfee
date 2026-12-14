# Quorfee
## Idea: Consistency and Memory

> Added at the owner's request on 13 December 2026, amended by the owner on 14 December 2026 ([Change 0005](changes/0005-feasibility-spike-decision.md)). This is an idea document: it expresses the owner's intent and is not part of the Vision.

*Change what was asked for. Keep everything else where users left it.*

Every time an app is built or changed, whoever does the work, human or AI, makes many small decisions that nobody asked for: where a button sits, what a label says, the order of fields, the default sort, which screen an action lives on. Requirements and tests rarely cover these, because nobody thought they needed to.

If those decisions are made again from scratch at every change, they come out slightly different each time. Every new answer can be defended, but together they produce constant micro-changes: "where's that button gone in this update?" Users lose trust, training material goes out of date, and automated UI tests break for reasons that have nothing to do with the change. AI makes this more obvious, not less, because it starts each piece of work without remembering what it decided last time.

Quorfee therefore gives every app a **memory** and expects **consistency**.

### Memory

- Decisions made while building an app, beyond what the requirements say, are written down rather than thrown away. They are the app's memory.
- The memory is plain, readable text kept in the owner's app repository, next to the requirements. It belongs to the app's owner, like the rest of the app ([Open](ETHOS.md#3-open)).
- Each decision is kept in the layer whose job it is ([No Leaking Between Layers](LAYERS.md)). What users see and do, such as layout, wording, navigation and defaults, is recorded in technology-free terms, so it survives a change of technology. Technology-specific choices stay with the adapter that made them.
- The next build reads the memory as given. A decision changes only when a change sets out to change it.

### Consistency

Every difference between the released app and a new build is one of three kinds:

1. **Intended**: it is what the change asked for.
2. **Consequential**: a necessary knock-on effect of the change, with the reason given.
3. **Incidental**: an artefact of how this build happened to be made.

Intended and consequential differences go ahead. Incidental differences are not made quietly. They are removed, or, if a role believes one is a real improvement, it is raised as an [informer](INFORMERS.md) for an [informed choice](INFORMED_CHOICE.md): "I'd also move Save to the toolbar, because… Accept, or keep it where it is?"

Consistency is not a freeze. Apps should still improve ([Open Adaptation](OPEN_ADAPTATION.md)). They improve on purpose, through a change, not by accident through rework.

### Kept lightweight

- Nobody has to maintain the memory by hand. Roles record their own decisions as they work, and read them back before the next change.
- The memory records only what isn't already in the requirements, the theme or the adapters. It is never a second copy of them.
- Checking a new build against the released one compares structure and behaviour (screens, actions, navigation, wording), not pixels, so harmless rendering differences don't raise noise.
- For individuals, a proposed incidental change is at most one quick confirmation. For organisations it goes through whatever gate their profile sets.

### What it gives

- Users find things where they left them.
- Release notes are true: what changed is what the changes say changed.
- UI tests and documentation break only when something meant to change did change.
- Regenerating an app with its memory and a conversion of its data, even on a different technology, gives the same app back, not a new interpretation of it.
