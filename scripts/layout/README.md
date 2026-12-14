# The dependency-rule check

`check_layout.py` checks Quorfee's own repository against its layout's dependency rule ([ADR 0008](../../decisions/0008-quorfee-repository-layout.md)) and the containment rules of [ADR 0001](../../decisions/0001-core-and-cli-language.md). It fails, and names each breach with its file and line, when:

- a file in an area references a path in an area it may not depend on, such as `core/` naming `adapters/…`, or an adapter naming `core/`;
- an adapter references another adapter's folder;
- `core/` names an adapter id, or `core/` or `workflows/` names a role id (`host` is allowed: it is a route in the core, not an adapter, as [ADR 0007](../../decisions/0007-ai-provider-abstraction.md) says);
- a sample-domain term appears in `core/`, `contracts/`, `roles/`, `skills/`, `workflows/` or `templates/`;
- a .NET project, source or package file sits outside `core/`, an adapter's own folder, or the support areas (`scripts/`, `spikes/`, `docs/`).

```bash
python scripts/layout/check_layout.py
```

```bash
python -m unittest scripts/layout/test_check_layout.py
```

Exit code 0 means no breach, 1 means one or more breaches, and 2 means the root folder isn't usable. Standard library only. Feature M0-03, Task M0-03.T1; CI runs it from M0-03.T2.

## Decisions made beyond the requirements

Recorded so the next change reads them rather than re-deciding them ([CONSISTENCY.md](../../CONSISTENCY.md)):

1. **Python, standard library only**, like the backlog scripts. It is tooling for Quorfee's own repository, which may be written in anything ([ADR 0008](../../decisions/0008-quorfee-repository-layout.md), `scripts/`), and it needs no build step to run in CI.
2. **References are found by text**, not by parsing each language: any path that names an area (`core/…`, `../../core/…`, or with `\` separators) counts, and a relative path is resolved from the file's folder. A bare `core/…` inside a folder that has its own `core/` subfolder refers to that subfolder, not to the root area. This works for any language an adapter is written in, at the cost of also catching an area path named in prose.
3. **Each area's top-level `README.md` is not checked.** It is documentation for people and describes the rule, so it has to name the areas it may not depend on. Every other file, nested READMEs included, is checked.
4. **A test is** a file under a folder named `test` or `tests`, or ending in `.Test` or `.Tests`, or a file whose name starts with `test_` or ends with `_test`, `.test` or `Tests`. Only tests in `core/` and `adapters/` may read `samples/`.
5. **Ids come from the tree.** Adapter ids are the folder names under `adapters/<capability>/`. Role ids are the file names of the manifests in `roles/`. Sample-domain terms are the lines of `samples/<domain>/terms.txt`. Until those exist (M3-01, M4-03, M4-07), there is nothing to match, and those checks pass.
6. **Nothing may depend on the support areas**, as ADR 0008's table says. So a role or skill that links to `docs/` is a breach, even though it is only a link.
