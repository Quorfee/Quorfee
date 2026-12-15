# The instruction pack builder

`build_packs.py` generates every AI tool instruction pack from the one source, as the [AI tool capability contract](../../contracts/capabilities/ai-tool/README.md) says. The source is [`contracts/capabilities/ai-tool/instructions.md`](../../contracts/capabilities/ai-tool/instructions.md). Each folder under [`adapters/ai-tool/`](../../adapters/ai-tool/) is one platform's adapter, whose `pack/` folder holds its templates. Feature M1-03, Task M1-03.T1.

```bash
python scripts/packs/build_packs.py --out dist/ai-tool
```

```bash
python -m unittest scripts/packs/test_build_packs.py
```

It writes `<out>/<platform>/`, with each template at its path and the placeholder `{{quorfee:instructions}}` replaced by the source. It refuses to generate anything, and names every problem, when the source doesn't start with its title and then the two rules, an adapter's folder name isn't a valid id, an adapter has no `pack/` folder or no template, a template is a link, isn't UTF-8 or has a CR line ending, no template of an adapter holds the placeholder, one holds it more than once, or anything but front matter and whitespace comes before it. Exit code 0 means generated, 1 refused, 2 the arguments or the output folder aren't usable. Standard library only.

They also check that every pack from this repository sets up `quorfee serve` once, over standard input and output, passing `QUORFEE_TOKEN` as a reference and holding no token (M1-03.T2). The tests include **M1-03.V2**: every pack generated from this repository starts with the two rules, and a dummy third platform, added as a template alone, gets a pack with no other change.

## Decisions made beyond the requirements

Recorded so the next change reads them rather than re-deciding them ([CONSISTENCY.md](../../CONSISTENCY.md)):

1. **The builder is here, not in an adapter.** It reads the contract and every instruction pack adapter, and an adapter may depend only on itself and on contracts ([ADR 0008](../../decisions/0008-quorfee-repository-layout.md)). It is Python, like the bundle builder.
2. **Generated packs aren't committed.** They are made from the source whenever they are needed, so they can't drift from it. Each release ships them beside the bundle and beside the starter, never inside either (the owner's choice, 15 December 2026; M10-03 and M2-08 build it).
3. **The instruction pack adapters have no tests of their own.** They are templates with no program; these tests generate and check every one of them.
4. **The rules are found by their wording.** A pack starts with the two rules when, after any front matter and the title, its first two lines are list items 1 and 2 that start with "**Examples are not specifications.**" and "**Requirements stay free of technology.**". Rewording either rule in the source needs the same change here.
