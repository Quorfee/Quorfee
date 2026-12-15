# The bundle builder

`build_bundle.py` builds a bundle release from this repository, as the [bundle contract](../../contracts/bundle/README.md) says: the five areas `contracts/`, `roles/`, `skills/`, `workflows/` and `templates/`, with a manifest that lists every file's hash and one integrity hash over the whole. The core installs what it builds ([`core/`](../../core/README.md), `BundleInstaller`).

```bash
python scripts/bundle/build_bundle.py --version 0.1.0 --out dist/bundle
```

```bash
python -m unittest scripts/bundle/test_build_bundle.py
```

It refuses to build, and names every problem, when a path breaks the contract's path rule or clashes with another in letter case, a text file isn't UTF-8 or has a CR line ending, a file is a link, a term from a sample domain's `terms.txt` appears anywhere, or a schema's `$id` isn't `urn:quorfee:contract:<kind>/<major>`. Exit code 0 means built, 1 refused, 2 the arguments or the output folder aren't usable. Standard library only. Feature M1-01, Task M1-01.T2.

The tests include **M1-01.V2**: the bundle built from this repository meets the contract, validates against its schema (when `jsonschema` is installed), holds no adapter, and holds no sample-domain term.

## Decisions made beyond the requirements

Recorded so the next change reads them rather than re-deciding them ([CONSISTENCY.md](../../CONSISTENCY.md)):

1. **The builder is here, not in the core.** Building reads `roles/`, `skills/`, `workflows/` and `templates/`, which the core must never depend on ([ADR 0008](../../decisions/0008-quorfee-repository-layout.md)). It is Python, like the other scripts, which also shows the contract can be met in a second language: the core checks and installs what this builds.
2. **Each area's top-level `README.md` is left out.** It describes Quorfee's own repository and its dependency rule, not anything an owner uses.
3. **`formats` comes from the schemas' `$id`s**, so it can't drift from the schemas the bundle carries.
4. **Files are copied as they are.** Relative links in a bundled document, such as the bundle contract's links to `decisions/`, don't resolve inside `.quorfee/`. Rewriting them needs a published address for each release, which comes with signed releases (M10-03), so it waits until then.
5. **No timestamps or build details in the manifest**, so the same inputs give the same bytes.
