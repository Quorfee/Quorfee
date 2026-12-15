# Quorfee's licences: which licence covers what

> Written for M0-04.T3 (Quorfee/Quorfee#94), from [ADR 0012](../decisions/0012-licensing-and-embedding.md), as the owner decided it on 15 December 2026. ADR 0012 says why. This file says where each licence applies and how that is recorded. **This is not legal advice**, and the licence texts govern.

## Which licence covers what

| What | Licence | Its text |
|---|---|---|
| Everything not listed below: the engine (`core/`, `adapters/`, `conformance/`, `scripts/`, `spikes/`), the bundle's `contracts/`, `roles/`, `skills/` and `workflows/`, and the repository's own configuration | Mozilla Public License 2.0 | [`LICENSE`](../LICENSE) |
| `templates/`, the bundle's templates | MIT No Attribution | [`templates/LICENSE`](../templates/LICENSE) |
| The instruction packs: the adapters' templates, `adapters/ai-tool/<platform>/pack/`, and the one source that fills them, `contracts/capabilities/ai-tool/instructions.md` | MIT No Attribution | [`LICENSES/MIT-0.txt`](../LICENSES/MIT-0.txt) |
| `samples/` | Apache License 2.0 | [`samples/LICENSE`](../samples/LICENSE) |
| Documentation: the documents at the root, `docs/`, `decisions/`, `changes/` and `backlog/` | Creative Commons Attribution 4.0 International | the `LICENSE` file in each of those folders |
| A few files in `spikes/` copied unchanged from the .NET Blazor Web App template | MIT, © .NET Foundation and Contributors | [`LICENSES/MIT.txt`](../LICENSES/MIT.txt) |

A `README.md` inside a code or bundle area takes that area's licence, not the documentation's. Generated app code carries no Quorfee licence ([ADR 0012](../decisions/0012-licensing-and-embedding.md), the embedding model).

## How it's recorded

- **[`REUSE.toml`](../REUSE.toml)** maps every path to its licence and copyright, in the [REUSE](https://reuse.software) format. **`LICENSES/`** holds each licence's full text, as SPDX publishes it.
- **Source files** in `core/`, `scripts/` and `.github/` also start with a two-line header naming their licence by its SPDX identifier. Files that can't hold a comment, such as JSON, are covered by `REUSE.toml`.
- **[`NOTICE`](../NOTICE)** credits Quorfee and the third-party files it contains. Anyone passing Quorfee on keeps it.
- **Each bundle folder carries its licence:** `contracts/`, `roles/`, `skills/` and `workflows/` each hold a copy of the MPL 2.0 text as `LICENSE`, and `templates/` holds MIT No Attribution, so the licences travel with every bundle. One bundle file has a licence other than its folder's: the instruction packs' source, `contracts/capabilities/ai-tool/instructions.md`, is MIT No Attribution, and says so in the `instructions.md.license` file beside it, in the REUSE format. The bundle builder refuses a release when one is missing or wrong ([`scripts/bundle/`](../scripts/bundle/README.md)).
- **CI's Licences job** runs `reuse lint`, so a file with no licence, or a licence with no text in `LICENSES/`, fails the build.

## Adding a file

Nothing to do in most cases: a new file takes its folder's licence from `REUSE.toml`. A new source file in `core/` or `scripts/` gets the same header as its neighbours. Code or text copied from elsewhere keeps its own licence and copyright: add an entry for it to `REUSE.toml`, and its licence text to `LICENSES/` if it isn't there.
