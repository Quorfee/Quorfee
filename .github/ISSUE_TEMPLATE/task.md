---
name: Task
about: One piece of work that delivers Requirements of a Feature, small enough for one pull request.
title: "M<iteration>-<nn>.T<n>: <what to produce>"
labels: task
---

<!--
A Task is a sub-issue of its Feature (ISSUES.md, "Adding work").
After opening it: make it a sub-issue of its Feature, set the same milestone as the
Feature, and add the role:<id> label for the owning role.
Write it so an agent session can pick it up alone, starting from the Feature's spec.
Don't start it while anything in the Feature's "Depends on" is open.
-->

- **Feature:** #<issue> (<Feature ID>): <Feature title>
- **Implements:** [<ID>.R<n>](https://github.com/Quorfee/Quorfee/blob/main/backlog/features/<ID>.md#<requirement-heading-anchor>)
- **Responsibility:** <responsibility id, for example build-app>
- **Area:** <contracts, core, adapters, roles, skills, samples, docs, changes, scripts, spikes, .github or root>
- **Needs owner approval:** <No, or Yes: the output is raised for the owner and not merged until approved>

<What to produce.>

**Done when:** <what is true when this Task's pull request can merge>

Requirements and their tests: [<Feature ID> spec](https://github.com/Quorfee/Quorfee/blob/main/backlog/features/<ID>.md)
