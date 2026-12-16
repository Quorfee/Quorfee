---
format: decision/1
id: "0002"
title: "Example documents are kept as plain text, in one folder per year"
status: accepted
drafted-by: "example-writer"
decided-by: "Example Owner"
decided-on: "2026-11-04"
gate: "approve-suite-change"
change: "0001"
supersedes: ["0001"]
---

## Context

Decision 0001 put every example document in one folder. With several hundred, people could no longer find last year's.

## Decision

Example documents stay Markdown files in the suite repository, now under `documents/<year>/`. Moving the existing ones is part of the same Change.
