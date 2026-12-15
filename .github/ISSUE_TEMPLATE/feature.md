---
name: Feature
about: An outcome Quorfee delivers, with its spec file of Requirements and Tests. Add the spec file by pull request first.
title: "M<iteration>-<nn>: <the outcome, in plain words>"
labels: feature
---

<!--
A Feature is a GitHub issue plus its spec file, backlog/features/<ID>.md (ISSUES.md, "Issue structure").
Before opening this issue:
  1. Add the spec file by pull request, starting from backlog/FEATURE_TEMPLATE.md,
     and add its row to backlog/README.md. Both go through the owner's gate.
  2. Then open this issue, with the same ID and title as the spec file.
After opening it: set the milestone (the iteration), add the role:<id> label for the
owning role, and add topic labels (for example security, data).
IDs are never reused. Keep the body to the outcome and its links: Requirements and Tests
live only in the spec file, so nothing has to be kept in step.
-->

<The outcome, in plain words, with any context a reader needs.>

- **Spec (requirements and tests):** [backlog/features/<ID>.md](https://github.com/Quorfee/Quorfee/blob/main/backlog/features/<ID>.md)
- **Depends on:** <#issue (ID), or none>
- **Owning role:** <role id>
- **Layer:** <Suite level, Requirements, Adapters, Core, Contracts, Roles, Samples, Generated apps or Quorfee project>
- **Context:** <the idea and Vision documents it builds on>

Tasks are sub-issues of this issue. Close it when they are all closed and every Test in its spec passes. ([Change 0004](https://github.com/Quorfee/Quorfee/blob/main/changes/0004-lightweight-backlog.md))
