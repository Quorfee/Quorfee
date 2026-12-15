# M<iteration>-<nn>: <the outcome, in plain words>
- **Milestone:** Iteration <n> – <iteration name>
- **Labels:** <topic labels>
- **Owning role:** <role id>
- **Layer:** <Suite level, Requirements, Adapters, Core, Contracts, Roles, Samples, Generated apps or Quorfee project>
- **Depends on:** <Feature IDs, or none>
- **Context:** <the idea and Vision documents it builds on>

<The outcome, in plain words.>

Tasks are tracked as GitHub issues: sub-issues of this Feature's issue.

## Requirements

<!--
One ### section per Requirement. These are Quorfee's own requirements, so they state goals,
never implementation: no products, vendors, frameworks or file formats unless they are an
open standard named as a goal (ETHOS.md, "Quorfee applied to itself").
The line under the heading is: *Kind · Principle* and, where it has one, · Source: <document>.
  Kind: Functional, Non-functional, Constraint or Compliance.
  Principle: Minimalistic, Adaptive, Open, Governed, Goal focused, Role based or Layered.
-->

### M<iteration>-<nn>.R1: <what must be true>
*Functional · <Principle> · Source: <document>*

**Acceptance criteria**
- [ ] <a criterion that can be checked>

**Tests**

<!--
One bullet per Test, written under the first Requirement it verifies. In brackets:
test level (Unit, Contract, Integration, End-to-end, Demonstration or Inspection); the
Requirements it verifies; and, where they apply, sample domains (both, if any), technology
profiles, "runs in ci: No" for a level that runs in CI by default, and "by <owner>".
Tests are owned by the Tester role, not by whoever builds the Task.
-->

- **M<iteration>-<nn>.V1: <what the test shows>** (<Test level>; verifies M<iteration>-<nn>.R1)

  Given <a starting point>, when <something happens>, then <what is true>.

### M<iteration>-<nn>.R2: <what must be true>
*Non-functional · <Principle>*

**Acceptance criteria**
- [ ] <a criterion that can be checked>

**Tests**

- Also verified by **M<iteration>-<nn>.V1**, written under [M<iteration>-<nn>.R1](#<requirement-heading-anchor>).
