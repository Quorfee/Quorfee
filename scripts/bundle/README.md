# The bundle builder

`build_bundle.py` builds a bundle release from this repository, as the [bundle contract](../../contracts/bundle/README.md) says: the five areas `contracts/`, `roles/`, `skills/`, `workflows/` and `templates/`, with a manifest that lists every file's hash and one integrity hash over the whole. The core installs what it builds ([`core/`](../../core/README.md), `BundleInstaller`).

```bash
python scripts/bundle/build_bundle.py --version 0.1.0 --out dist/bundle
```

```bash
python -m unittest scripts/bundle/test_build_bundle.py
```

It refuses to build, and names every problem, when the version or the id breaks the contract's pattern or length limit, a path breaks the contract's path rule or length limit or clashes with another in letter case, a text file isn't UTF-8 or has a CR line ending, a file is a link, a term from a sample domain's `terms.txt` appears in any file or path, a schema's `$id` isn't `urn:quorfee:contract:<kind>/<major>`, or a folder the release holds files in has no `LICENSE`, or one whose text isn't the licence `REUSE.toml` gives that folder. A term is found in any letter case, as a plural, and inside a hyphenated or underscored word. Exit code 0 means built, 1 refused, 2 the arguments or the output folder aren't usable. Standard library only. Feature M1-01, Task M1-01.T2.

The tests include **M1-01.V2**: the bundle built from this repository meets the contract, its `bundle.json` as written validates against the schema (when `jsonschema` is installed), it holds no adapter, and it holds no sample-domain term. The builder's canonical JSON is checked against RFC 8785's own examples and the contract's worked example.

## Decisions made beyond the requirements

Recorded so the next change reads them rather than re-deciding them ([CONSISTENCY.md](../../CONSISTENCY.md)):

1. **The builder is here, not in the core.** Building reads `roles/`, `skills/`, `workflows/` and `templates/`, which the core must never depend on ([ADR 0008](../../decisions/0008-quorfee-repository-layout.md)). It is Python, like the other scripts, which also shows the contract can be met in a second language: the core checks and installs what this builds.
2. **Each area's top-level `README.md` is left out.** It describes Quorfee's own repository and its dependency rule, not anything an owner uses.
3. **`formats` comes from the schemas' `$id`s**, so it can't drift from the schemas the bundle carries.
4. **Files are copied as they are.** Relative links in a bundled document, such as the bundle contract's links to `decisions/`, don't resolve inside `.quorfee/`. Rewriting them needs a published address for each release, which comes with signed releases (M10-03), so it waits until then.
5. **No timestamps or build details in the manifest**, so the same inputs give the same bytes.
6. **Every limit comes from the schema** (M1-01.T4). The pattern and `maxLength` of the version, the id and a path are read from `bundle.schema.json`, as the core reads them, so the builder can't make a release the schema or the core refuses. A contract's kind, which becomes a key of `formats`, is held to the id's limit too.
7. **How a term is matched** (M1-01.T4). A word boundary is anything but a letter or a digit, so `widget-list` and `widget_list.md` hold `widget`. A plural adds `s` or `es`, or turns a final consonant-and-`y` into `ies`. The words of a term of several words may be joined by spaces, hyphens or underscores. Other endings, such as `widgetry`, don't match, to keep false alarms down.
8. **V2 scans for the golf society's terms named in `EXAMPLES.md`** as well as every `samples/<domain>/terms.txt`, so it checks something before the sample domains list their terms (M4-07). They are test input in the test file, never shipped, and the test fails if the scan has no terms at all.
9. **The RFC 8785 examples are used without their numbers.** A manifest holds no floating-point numbers, so the builder doesn't encode them.
10. **A folder's licence is the one `REUSE.toml` gives its `LICENSE` file** (M1-01.T5), read as REUSE reads it: the last annotation whose path matches wins, `**` matches across folders and `*` within one. The file must be that licence's text in `LICENSES/<id>.txt`, byte for byte, except that a placeholder such as `<YEAR>` or `<COPYRIGHT HOLDER>` may be filled in on its line, as `templates/LICENSE` fills in MIT No Attribution's copyright line. A folder that ships no file needs no licence. The check doesn't look at a single file whose own licence differs from its folder's. One has: the instruction packs' source, `contracts/capabilities/ai-tool/instructions.md`, is MIT No Attribution (M1-03.T1, the owner's choice of 15 December 2026), labelled by the `instructions.md.license` file beside it, which ships with it.
