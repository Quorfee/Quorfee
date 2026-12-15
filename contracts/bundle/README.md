# The bundle contract (`bundle/1`)

- **Status:** Proposed, with the pull request that adds it. Changed only through a Change, like every contract.
- **Feature / Task:** M1-01 / M1-01.T1 (Quorfee/Quorfee#96)
- **Implements:** [M1-01.R1](../../backlog/features/M1-01.md#m1-01r1-the-bundle-is-specified-as-a-versioned-language-neutral-contract), [M1-01.R3](../../backlog/features/M1-01.md#m1-01r3-the-bundle-holds-no-sample-domain-content-and-no-adapters)
- **Drafted by:** an AI agent session, acting for the architect role (`guard-contracts`)
- **Schema:** [`bundle.schema.json`](bundle.schema.json) (JSON Schema, draft 2020-12). **Worked example:** [`examples/bundle.json`](examples/bundle.json)

The **bundle** is Quorfee's installable package: the schemas, default roles and responsibilities, skills, workflows and templates that every suite starts from. It holds no technology, no adapter and no profile answer. `quorfee init` installs it into a new suite repository, and `quorfee upgrade` moves a suite to a newer release ([SUITE_REPOSITORY.md](../../SUITE_REPOSITORY.md)). Each release is also published as a ready-made starter (M2-08).

This document is the contract: what a bundle is, how it is identified and checked, and what makes an installation valid. Anyone can build, read or check a bundle from it in any language, with a JSON reader, a SHA-256 function and a JSON Schema validator. None of them needs Quorfee's core.

## A bundle

A bundle is a tree of files with a **manifest**, `bundle.json`, at its root.

| Part | Holds |
|---|---|
| `bundle.json` | The manifest: the bundle's id and version, the format versions of the schemas it carries, every other file with its hash, and one integrity hash over the manifest |
| `contracts` folder | The schemas, so every document in a suite can be checked against the version of its contract that the suite has installed ([ADR 0004](../../decisions/0004-document-formats.md)) |
| `roles` folder | The default roles and the default catalogue of responsibilities ([ADR 0005](../../decisions/0005-roles-and-responsibilities-format.md)) |
| `skills` folder | The default process skills. Technology skills ship with their adapters |
| `workflows` folder | The default workflow patterns |
| `templates` folder | Templates for files a suite makes, such as an empty profile or a Change record |

**Each folder carries its licence.** A folder that holds any file also holds a `LICENSE` file with the full text of its licence: MPL 2.0 for `contracts`, `roles`, `skills` and `workflows`, and MIT No Attribution for `templates` ([ADR 0012](../../decisions/0012-licensing-and-embedding.md)). It is an ordinary file of the bundle, listed in `files` with its hash, so whoever receives a bundle receives its licences. The manifest has no licence field.

Those five folders are the only ones a bundle may hold. They are built from the areas of the same names in Quorfee's own repository, and from nothing else ([ADR 0008](../../decisions/0008-quorfee-repository-layout.md)). How a release is moved about (an archive, a download, a starter repository) is a release concern (M10-03, M2-08). Whatever the form, it unpacks to this tree.

## The manifest

A JSON file ([ADR 0004](../../decisions/0004-document-formats.md), decision 2), checked by [`bundle.schema.json`](bundle.schema.json).

| Field | What it holds |
|---|---|
| `format` | Always `bundle/1` for this version of the contract |
| `id` | The bundle's id, as ADR 0004 shapes shared ids. Quorfee's own bundle is `quorfee`. A fork's bundle takes an id of its own, so the two are never confused ([LICENSING_INTENT.md](../../LICENSING_INTENT.md), point 2) |
| `version` | The release version, in [semantic versioning 2.0.0](https://semver.org/spec/v2.0.0.html) |
| `formats` | For each kind of document whose schema the bundle carries, that schema's major format version, for example `"role": 1` |
| `files` | Every file in the bundle except the manifest, each with its `path` and `sha256` |
| `integrity` | `sha256`: the hash of the manifest itself, as below |

### Rules the schema can't express

1. **Paths** are relative to the bundle's root, use `/`, and start with one of the five folders. No two paths may differ only in letter case, so a bundle installs the same on every operating system.
2. **`files` is sorted** by path, comparing the paths' UTF-8 bytes, and lists every file in the bundle except `bundle.json`. A file that is in the tree but not in `files`, or in `files` but not in the tree, makes the bundle invalid.
3. **File hashes** are SHA-256 over each file's exact bytes, written as 64 lower-case hexadecimal characters. Text files in a bundle are UTF-8 with `LF` line endings, so the same file has the same hash on every operating system.
4. **The integrity hash** is SHA-256 over the manifest with its `integrity` field removed, in canonical JSON ([RFC 8785](https://www.rfc-editor.org/rfc/rfc8785), the JSON Canonicalization Scheme). It covers the id, version and formats as well as the file list, so none of them can change without the hash changing.
5. **A version is released once.** Two bundles with the same id and version must have the same integrity hash. A bundle that breaks this is refused.
6. **Versions mean what semantic versioning says.** A patch fixes. A minor version adds, without breaking any suite. A major version may need a suite to change, so moving to one raises an informer and comes with what to change.
7. **Formats:** a core that doesn't know a format version in `formats` refuses the bundle with an informer, and never guesses ([ADR 0004](../../decisions/0004-document-formats.md), decision 5).
8. **Unknown fields:** a later minor version of this contract may add optional fields. A reader ignores fields it doesn't know, which the integrity hash still covers. A new major version changes `format`.

### What a bundle never holds

- **No adapter.** Adapters, and the technology skills, templates and libraries they bring, are installed separately, as the suite's profile selects and pins them (M2-08). The five folders leave no place for one.
- **No sample-domain content.** The sample domains under Quorfee's `samples` area are test data, never part of what is installed ([ISSUES.md](../../ISSUES.md), "Examples illustrate, never specify"). Building a bundle fails if any term from a sample domain's term list appears in it.
- **No technology, no profile answer, no secret, and no owner's data.**

## An installation

A suite repository holds its installed bundle under `.quorfee/` ([ADR 0009](../../decisions/0009-suite-and-app-repository-layouts.md)). The tree is installed as it is: the manifest at `.quorfee/bundle.json`, and the five folders beside it, at `.quorfee/contracts/`, `.quorfee/roles/` and so on. A standalone app's pinned copy of its suite sits at `.quorfee/inherited/` and is not part of the installation.

**An installation is valid** when:

1. `.quorfee/bundle.json` validates against the schema, and its integrity hash is correct;
2. every file in `files` is present, with its hash;
3. the five folders under `.quorfee/` hold no other file.

Anything else is a **tampered or damaged** installation. `quorfee` refuses to work from it, says which file is wrong, and offers to reinstall the same release. It never repairs it quietly.

### Install, upgrade and roll back

These are what M1-01.R2 asks for. M1-01.T2 builds them in the core, and the results here are what any implementation must give:

- **Install** writes a release into an empty `.quorfee/` and leaves a valid installation.
- **Installing again** the same release, with the same integrity hash, changes nothing: not one byte, not one timestamp the repository records.
- **Upgrade** replaces the installation with a newer release of the same id, and leaves a valid installation of the new release. It goes through the suite's gate as a Change ([SUITE_REPOSITORY.md](../../SUITE_REPOSITORY.md)), which shows what changes in plain words. A replaced bundle default that the suite overrides is reported, so the owner can choose again ([ADR 0009](../../decisions/0009-suite-and-app-repository-layouts.md)).
- **Roll back** restores the installation exactly as it was before an upgrade, with the same integrity hash.
- **Every step stops before it writes** if the release it was given is invalid, and leaves the existing installation as it was. A step that fails part-way leaves the installation as it was before the step, never half of each.
- Moving to a **different id**, or to an earlier version except by rolling back, is refused with an informer.

Bundles are ordinary files in the suite's repository. The repository adapter stores them byte for byte, so their hashes still match when they are read back on another operating system ([ADR 0010](../../decisions/0010-repository-capability.md)).

## What the integrity hash does, and doesn't, protect

The hash shows that an installation is exactly the release its manifest describes: no file added, removed, changed or corrupted, by accident or by hand. It doesn't show **who** made the release, because someone who changes a file can also write a new manifest with new hashes. Proving that a release comes from Quorfee is the job of signed releases, which `quorfee upgrade` verifies (M10-03).

## Worked example

[`examples/bundle.json`](examples/bundle.json) is a small manifest that implementers can check their hashing against. Its two files are illustrative and aren't in the repository: their hashes are of the text `# Bundle` and of `{}`, each followed by one `LF`. Its integrity hash is computed exactly as rule 4 says. Quorfee's CI recomputes it on every change, and checks the example against the rules above.

## Decisions made beyond the requirements

Recorded so the next change reads them rather than re-deciding them ([CONSISTENCY.md](../../CONSISTENCY.md)):

1. **The integrity hash covers the whole manifest**, not only the file list as `inherited.json`'s does ([ADR 0009](../../decisions/0009-suite-and-app-repository-layouts.md)), so a release's version and formats can't be changed without the hash changing.
2. **The installation is the release tree as it is**, under `.quorfee/`, with no folder per version. One installation is current at a time.
3. **Where a rollback restores from** is left to M1-01.T2: a kept copy of the replaced release, or the suite's history read through the repository capability. This contract fixes only the result. M1-01.T2 chose a kept copy, in `.quorfee/previous/`, which is not part of the installation.
4. **A bundle has an `id`**, so a fork's bundle can't be mistaken for Quorfee's, and an upgrade can't cross from one to the other.
5. **No timestamps, author or licence field.** Timestamps would make two builds of the same release differ (M2-08.V1 compares them). Authorship and signing come with M10-03. Each file's licence is set by its area ([ADR 0012](../../decisions/0012-licensing-and-embedding.md)), and travels as each folder's `LICENSE` file (M1-01.T5, the owner's choice of 15 December 2026). A licence field can still be added as an optional field in a minor version.
6. **Unknown fields are ignored, not refused**, within one major version, so a minor version can add a field without breaking older readers. The integrity hash still covers them.
7. **The schema's `$id` is a URN**, `urn:quorfee:contract:bundle/1`, because no web address for Quorfee's contracts has been chosen.
8. **The worked example's files aren't real files.** Listing real files would tie its hashes to their content, and the example would break with every edit to them.
