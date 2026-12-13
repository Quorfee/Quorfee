# Quorfee
## Idea: No Leaking Between Layers

> **Approved by the owner on 13 December 2026 (Vision v1.1).** Part of Quorfee's line in the sand, alongside [ETHOS.md](ETHOS.md), where it is principle 7, Layered. It changes only through a Change approved by the owner.

### The rule

**Each layer owns its own concerns. Nothing leaks across a layer boundary, in either direction.**

Layers meet only through a declared contract: a plain, open format or interface that is written down, versioned and change-controlled. Anything that needs to cross a boundary any other way is a leak.

When a leak looks necessary, it is never made quietly:

- If it shouldn't happen, the role that spots it raises a [challenge](AI_ROLE_BASED.md).
- If it seems unavoidable, because a technological or logical limit has been hit, the role raises an [informer](INFORMERS.md) and the choice is made and recorded like any other ([Informed Choice](INFORMED_CHOICE.md)).

### The layers

| Layer | Owns | Must never contain | Guarded by |
|---|---|---|---|
| **Suite level** | Profile, rules, roles, governance and technology adapters. Slowly changing. | Anything specific to one app. | Architect, Change Controller |
| **App level: requirements** | Goals and needs in the users' own language. Open standards and compliance goals are allowed. | Products, vendors, frameworks, tables, column types, or *how* something is done (for example sync or async, threads or queues). | Business Analyst |
| **Adapters** | How one technology choice meets the requirements, including that technology's limits and strengths. | Requirements, business rules or sample-domain concepts. Changes to what the requirements mean. | Architect |
| **Quorfee core** | The framework's own engine: CLI, checks, the role and workflow engine. | Its own implementation language in any contract. Any app technology. Any sample-domain concept. | Architect |
| **Roles** | Each role's own responsibilities and skills. | Another role's decisions. A role may inform or challenge another role, but doesn't do its job for it. | Every role, through challenge |
| **Samples** | Test data such as the golf society and business analysis. | Anything wired into Quorfee's core or Quorfee's own requirements and change records. | Tester, Architect |
| **Generated apps** | The owner's code and data. | A dependency on Quorfee being present to run or be maintained. | Architect, Security Officer |

### The core language never leaks

Quorfee's own core is written in .NET (an owner decision in the [Project Plan](PROJECT_PLAN.md)). That choice must stay internal, so it never becomes a bottleneck:

1. **Contracts are language-neutral.** The requirements language, profile, rules, role definitions and adapter interface are plain open formats with schemas (for example YAML or JSON with JSON Schema). They are never defined as types in the core's language.
2. **Adapters can be written in any language.** An adapter is data, templates and skills, plus, where it needs to run code, a program the core talks to through a language-neutral protocol, never an in-process plugin. Nobody has to know .NET to write an adapter.
3. **The core stays rewritable.** The core should stay thin enough to be rewritten in another language in weeks, not months, without touching a single requirement, profile or adapter. If that stops being true, an informer is raised.

### How it is enforced

- `quorfee check` finds leaks it can detect: technology in requirements, sample-domain concepts in the core, and core-language types in contracts.
- Roles challenge leaks they spot in each other's work, and every challenge is recorded.
- The definition of done includes "no leaks between layers".
- Swap tests prove it: changing an adapter changes no requirement, and the same requirements run on both reference technology profiles.
