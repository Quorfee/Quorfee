# Quorfee
## Vision and Ethos

> **Approved by the owner on 13 December 2026 (Vision v1.0), amended by the owner on 13 December 2026 (Vision v1.1) and on 13 December 2026 (Vision v1.2).** This is Quorfee's line in the sand: the reference every plan, issue, role and decision is checked against. It changes only through a Change approved by the owner. Agents may propose changes but must never edit it on their own.
>
> Vision v1.2 is this document together with [Informed Choice](INFORMED_CHOICE.md), [Adapters](ADAPTERS.md), [Informers](INFORMERS.md), [Open Adaptation](OPEN_ADAPTATION.md), [Licensing Intent](LICENSING_INTENT.md) and [No Leaking Between Layers](LAYERS.md).
>
> Changes: v1.1 added principle 7, Layered ([changes/VISION-1.1.md](changes/VISION-1.1.md)). v1.2 added "Quorfee applied to itself" ([changes/VISION-1.2.md](changes/VISION-1.2.md)).

### The vision

Quorfee is a framework for AI and humans to work together on apps and games. It is not an app, and it is not tied to any technology.

Switch Quorfee on from the AI tool of your choice (chat, command line or bot) and develop apps that are governed, secure, flexible and targeted to what users actually need, without spending your time on technical implementation and without getting tied to a specific vendor or platform.

The everyday path:

1. Start an AI conversation by chat, command line or another tool.
2. Tell it to use the Quorfee framework, and where the core repository is.
3. Answer the architecture questions once, at suite level.
4. Establish your process or vision, and your requirements.
5. Develop apps together, in a team where any role may be human or AI.
6. Publish the apps to the form factors you want.
7. Evolve them, through informed feedback or manual changes.

Quorfee keeps two things apart:

- **Suite level:** defined up front and slowly changing. Your profile, rules, roles, governance and technology adapters.
- **App level:** fast changing, and where the value is. Requirements in your users' own language.

The technology and technical decisions that are the legacy of the IT world are deliberately kept away from the needs that deliver real value.

The approach is always **"it just works"** or **"informed choice"**. It is never "get the wallet out".

**We absorb the legacy so you don't have to.**

### The seven principles

#### 1. Minimalistic
Quorfee deliberately avoids building in specific technologies, providers or abstraction layers. It never says "at its core is" a particular platform, or "designed to bolt into" a particular stack. This avoids lock-in, and it avoids bottlenecks.

- Quorfee wraps existing technology. It does not reinvent it.
- Quorfee's own layers stay as thin as possible. They never become a funnel everything must pass through, and they never shrink every technology down to what all of them can do. Adapters may use a technology's special strengths. Where that would tie an app to the technology, it is raised as an informed choice.

#### 2. Adaptive
Quorfee deliberately accepts informed choice and future improvement.

- [Adapters](ADAPTERS.md) bridge the gap between needs and technology, so the user doesn't have to, and doesn't need to know there is a gap.
- [Informers](INFORMERS.md): any role specialist, human or AI, tells the team when a technological or logical limit is hit and a choice must be made. They set out the options and their consequences (see [Informed Choice](INFORMED_CHOICE.md)).
- IT still thinks with 1970s, 1990s and 2010s learning, while AI is creating the 2030s in the 2020s. Quorfee bakes in the good governance learnt from experience, but never freezes it. The best tool for the job at the time can always be used (see [Open Adaptation](OPEN_ADAPTATION.md)).

#### 3. Open
The owner of an app stack sets their own terms.

- Owners decide the terms for their apps, their data and their users. Data storage is the owner's sovereign right, not the vendor's. Code generated for an app belongs entirely to the app's owner.
- Quorfee itself is open: free to fork, with credit to its heritage always kept and its original intent protected (see [Licensing Intent](LICENSING_INTENT.md)).
- The terms of every third party, technology or AI provider, are respected. No adapter gets around them.

#### 4. Governed
The owner of the apps chooses how to govern, then enables the team to lean in to that governance with trust.

- Who satisfies each gate, human or AI, is set by the owner's profile, never assumed. Humans are not automatically at the top.
- Everything is change-controlled: apps, profiles, adapters, rules, processes, roles, skills and this ethos itself.
- Guardrails without red tape. Individuals and creatives are not forced into corporate processes.
- **Security is the bedrock.** It is never guaranteed, but good governance and informed choice ensure it is never ignored (see [Security Management](SECURITY_MANAGEMENT.md)).

#### 5. Goal focused
Goals drive the app design. Discussions and preferences do not, and they never quietly narrow the platforms an app can reach.

- Requirements state goals in users' language. They may name open standards and compliance goals, such as "must be OAuth 2.0 compliant", WCAG accessibility or GDPR.
- Requirements never name products, vendors or implementations. How a goal is met is the adapters' job, and changing technology changes no requirement.
- Examples illustrate the vision. They are never specifications (see [Examples](EXAMPLES.md)).

#### 6. Role based
Quorfee empowers the subject matter experts, whether human or AI, within a team.

- Roles are distinct and carry skills, not long lists of prohibitions (see [Role Based](AI_ROLE_BASED.md), [Skill Based](AI_SKILL_BASED.md), [Responsibility Based](HI_RESPONSIBILITY_BASED.md)).
- Work goes to whoever is best suited to it. Any role can be filled by a human or an AI.
- Roles can challenge each other when someone oversteps, and inform each other when a choice is needed.

#### 7. Layered
Each layer owns its own concerns, and nothing leaks between layers.

- Suite level, requirements, adapters, Quorfee's core, roles, samples and generated apps each own their own concerns (see [No Leaking Between Layers](LAYERS.md)). They meet only through declared, change-controlled contracts.
- Quorfee's own implementation choices never leak out of its core. Its contracts are open, language-neutral formats, anyone can write an adapter in any language, and the core stays thin enough to be replaced.
- A leak that seems necessary is never made quietly. It is challenged, or an informer raises it as an informed choice.

### Quorfee applied to itself

*Violating the rules so you don't have to.*

Quorfee is governed by the same seven principles it helps others follow. There is no second rulebook.

Quorfee is its own first suite. Its owner sets its profile, its governance and its gates, and every change to it goes through the same Change process it offers everyone else.

Quorfee exists to take on the technology, vendor quirks and legacy compromises of the IT world, so the people building with it don't have to. That mess doesn't disappear. Quorfee holds it in the layers whose job it is: its core and its adapters. Some of Quorfee's own design therefore looks, at first sight, like a break from its principles. Each such case is a deliberate exception, and it is legitimate only if it passes all three parts of this test:

1. **It sits in the layer whose job it is.** For example, technology in an adapter, or the implementation language in the core (see [No Leaking Between Layers](LAYERS.md)).
2. **It is declared.** It is recorded as an [informed choice](INFORMED_CHOICE.md), approved by the owner, in the register of exceptions ([Quorfee Applied to Itself](SELF_APPLIED.md)). Nobody should discover it later.
3. **It is contained.** It never reaches the layers that belong to Quorfee's users. No requirement, profile, rule or generated app inherits it.

If any part fails, it is not an exception. It is a leak, and it is challenged or raised by an informer like any other.

For Quorfee itself, the principles read like this:

- **Minimalistic:** Quorfee is the one abstraction layer it permits. It stays as thin as possible, wraps rather than reinvents, and is challenged whenever it grows.
- **Adaptive:** Quorfee's own choices, such as its core language and its formats, are informed choices that can be revisited. Quorfee uses the best tool at the time to build itself, too.
- **Open:** Quorfee's owner sets Quorfee's terms ([Licensing Intent](LICENSING_INTENT.md)). The terms of every tool and provider used to build Quorfee are respected.
- **Governed:** Quorfee's own gates are set by its owner's profile, like anyone else's. Security covers Quorfee's own code and supply chain, not just the apps it helps build.
- **Goal focused:** Quorfee's own requirements are goals, such as "an adapter can be written in any language". Its implementation choices are recorded as decisions, never written into its goals.
- **Role based:** Quorfee is built by a team of human and AI roles, who may challenge each other and the owner.
- **Layered:** Quorfee's core is a layer like any other. Its language and its choices never leak out of it.
