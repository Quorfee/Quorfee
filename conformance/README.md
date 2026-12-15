# `conformance/`

Black-box tests of the CLI and tool server, driven only through their contracts, so a rewrite of the core is proved by passing them untouched ([ADR 0001](../decisions/0001-core-and-cli-language.md), rule 5). Language-neutral fixtures, with a runner outside `core/`. Grown with M1-02 and M1-04.

- **May depend on:** `contracts/`, `samples/` as test input, and the built CLI as a black box.
- **Must never depend on:** `core/`'s source, or `adapters/`.

The rule is [ADR 0008](../decisions/0008-quorfee-repository-layout.md)'s, and `scripts/layout/check_layout.py` checks it on every change.

## Running

`cli/test_cli.py` drives the built `quorfee` tool through the [command line contract](../contracts/cli/README.md) (M1-02). Point `QUORFEE_CLI` at the program, then run:

```bash
QUORFEE_CLI=/path/to/quorfee python -m unittest conformance/cli/test_cli.py
```

Without `QUORFEE_CLI` the tests are skipped; CI sets `QUORFEE_REQUIRE_CLI=1` so they always run there. The `--json` output is validated against the contract's schema with `jsonschema`. The tests make their own bundle releases from the bundle contract, so they need nothing but the contracts and the program.

CI runs them against the tool its core job builds, and against the native binary for each of the six targets, on a runner of that target's kind with .NET removed ([`.github/workflows/`](../.github/workflows/README.md), M1-02.T2).
