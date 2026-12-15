# SPDX-FileCopyrightText: 2026 David Billingham (Quorfee)
#
# SPDX-License-Identifier: MPL-2.0

"""Tests for the instruction pack builder, and M1-03.V2 on the packs generated from this repository.

Run: python -m unittest scripts/packs/test_build_packs.py
"""

from __future__ import annotations

import importlib.util
import io
import json
import re
import shutil
import tempfile
import unittest
from contextlib import redirect_stderr, redirect_stdout
from pathlib import Path

HERE = Path(__file__).resolve().parent
REPO = HERE.parents[1]

_spec = importlib.util.spec_from_file_location("build_packs", HERE / "build_packs.py")
build_packs = importlib.util.module_from_spec(_spec)
_spec.loader.exec_module(build_packs)

SOURCE = REPO / build_packs.SOURCE
ADAPTERS = REPO / build_packs.ADAPTERS
P = build_packs.PLACEHOLDER


def fake_repo(base: Path) -> Path:
    """A repository with the real source and one adapter, `alpha`, whose one template is the placeholder."""
    root = base / "repo"
    (root / build_packs.SOURCE).parent.mkdir(parents=True)
    shutil.copyfile(SOURCE, root / build_packs.SOURCE)
    add_adapter(root, "alpha", {"INSTRUCTIONS.md": f"{P}\n"})
    return root


def add_adapter(root: Path, name: str, templates: dict[str, str | bytes]) -> None:
    pack = root / build_packs.ADAPTERS / name / build_packs.PACK
    pack.mkdir(parents=True, exist_ok=True)
    for rel, content in templates.items():
        (pack / rel).parent.mkdir(parents=True, exist_ok=True)
        data = content if isinstance(content, bytes) else content.encode("utf-8")
        (pack / rel).write_bytes(data)


def files_under(folder: Path) -> dict[str, bytes]:
    return {p.relative_to(folder).as_posix(): p.read_bytes() for p in sorted(folder.rglob("*")) if p.is_file()}


class Base(unittest.TestCase):
    def setUp(self):
        self._tmp = tempfile.TemporaryDirectory()
        self.base = Path(self._tmp.name)
        self.root = fake_repo(self.base)
        self.out = self.base / "out"

    def tearDown(self):
        self._tmp.cleanup()

    def assertRefused(self, *fragments: str):
        with self.assertRaises(build_packs.Refused) as caught:
            build_packs.build(self.root, self.out)
        text = "\n".join(caught.exception.problems)
        for fragment in fragments:
            self.assertIn(fragment, text)
        self.assertFalse(self.out.exists(), "nothing is written when generation is refused")
        return caught.exception.problems


class TestFill(unittest.TestCase):
    def test_placeholder_alone_on_its_line_is_replaced_by_the_source(self):
        self.assertEqual(build_packs.fill(f"{P}\n", "# T\n"), "# T\n")

    def test_front_matter_is_kept_before_the_source(self):
        self.assertEqual(build_packs.fill(f"---\na: 1\n---\n\n{P}\nafter\n", "# T\n"), "---\na: 1\n---\n\n# T\nafter\n")

    def test_placeholder_inside_a_line_takes_the_source_without_its_final_line_break(self):
        self.assertEqual(build_packs.fill(f"{P} end\n", "# T\n"), "# T end\n")


class TestStartsWithRules(unittest.TestCase):
    RULES = "1. **Examples are not specifications.** x\n2. **Requirements stay free of technology.** y\n"

    def test_title_then_rules(self):
        self.assertTrue(build_packs.starts_with_rules("# Title\n\n" + self.RULES))

    def test_front_matter_then_title_then_rules(self):
        self.assertTrue(build_packs.starts_with_rules("---\nname: x\n---\n# Title\n" + self.RULES))

    def test_anything_between_title_and_rules_fails(self):
        self.assertFalse(build_packs.starts_with_rules("# Title\n\nIntro.\n\n" + self.RULES))

    def test_rules_in_the_wrong_order_fail(self):
        swapped = "2. **Requirements stay free of technology.**\n1. **Examples are not specifications.**\n"
        self.assertFalse(build_packs.starts_with_rules("# Title\n" + swapped))

    def test_no_title_fails(self):
        self.assertFalse(build_packs.starts_with_rules(self.RULES))


class TestBuild(Base):
    def test_generates_each_template_at_its_path_with_the_source(self):
        add_adapter(self.root, "beta", {".tool/rules.md": f"{P}\n", "settings.json": "{}\n"})
        packs = build_packs.build(self.root, self.out)
        self.assertEqual(packs, {"alpha": ["INSTRUCTIONS.md"], "beta": [".tool/rules.md", "settings.json"]})
        source = SOURCE.read_bytes()
        self.assertEqual((self.out / "alpha" / "INSTRUCTIONS.md").read_bytes(), source)
        self.assertEqual((self.out / "beta" / ".tool" / "rules.md").read_bytes(), source)
        self.assertEqual((self.out / "beta" / "settings.json").read_bytes(), b"{}\n", "copied as it is")

    def test_same_inputs_give_the_same_bytes(self):
        build_packs.build(self.root, self.out)
        again = self.base / "again"
        build_packs.build(self.root, again)
        self.assertEqual(files_under(self.out), files_under(again))

    def test_refuses_a_source_that_does_not_start_with_the_rules(self):
        (self.root / build_packs.SOURCE).write_text("# Quorfee\n\nSomething else first.\n")
        self.assertRefused("doesn't start with its title and then the two rules")

    def test_refuses_a_source_with_cr_line_endings(self):
        (self.root / build_packs.SOURCE).write_bytes(SOURCE.read_bytes().replace(b"\n", b"\r\n"))
        self.assertRefused("instructions.md has a CR line ending")

    def test_refuses_an_adapter_without_the_placeholder(self):
        add_adapter(self.root, "beta", {"rules.md": "Our own rules first.\n"})
        self.assertRefused("adapters/ai-tool/beta: no template holds the placeholder")

    def test_refuses_the_placeholder_twice(self):
        add_adapter(self.root, "beta", {"rules.md": f"{P}\n{P}\n"})
        self.assertRefused("holds the placeholder 2 times")

    def test_refuses_content_before_the_placeholder(self):
        add_adapter(self.root, "beta", {"rules.md": f"Read this first.\n{P}\n"})
        self.assertRefused("beta/pack/rules.md has something other than front matter before the placeholder")

    def test_refuses_unclosed_front_matter_before_the_placeholder(self):
        add_adapter(self.root, "beta", {"rules.md": f"---\nname: x\n{P}\n"})
        self.assertRefused("something other than front matter before the placeholder")

    def test_refuses_the_placeholder_inside_front_matter(self):
        add_adapter(self.root, "beta", {"rules.md": f"---\nnote: {P}\n---\nbody\n"})
        self.assertRefused("has the placeholder inside its front matter")

    def test_refuses_a_template_that_is_not_utf8(self):
        add_adapter(self.root, "beta", {"rules.md": f"{P}\n", "logo.bin": b"\xff\xfe\x00"})
        self.assertRefused("beta/pack/logo.bin isn't UTF-8")

    def test_refuses_a_template_with_cr_line_endings(self):
        add_adapter(self.root, "beta", {"rules.md": f"{P}\r\n"})
        self.assertRefused("beta/pack/rules.md has a CR line ending")

    def test_refuses_a_link(self):
        add_adapter(self.root, "beta", {"rules.md": f"{P}\n"})
        link = self.root / build_packs.ADAPTERS / "beta" / build_packs.PACK / "other.md"
        try:
            link.symlink_to(self.root / build_packs.SOURCE)
        except OSError:
            self.skipTest("this system can't make links")
        self.assertRefused("beta/pack/other.md is a link")

    def test_refuses_a_bad_id_a_missing_pack_and_an_empty_pack_naming_each(self):
        add_adapter(self.root, "Bad_Name", {"rules.md": f"{P}\n"})
        (self.root / build_packs.ADAPTERS / "no-pack").mkdir()
        (self.root / build_packs.ADAPTERS / "empty" / build_packs.PACK).mkdir(parents=True)
        problems = self.assertRefused(
            "'Bad_Name' isn't a valid id", "no-pack has no pack/ folder", "empty/pack/ has no template"
        )
        self.assertEqual(len(problems), 3, problems)

    def test_refuses_when_there_is_no_adapter(self):
        shutil.rmtree(self.root / build_packs.ADAPTERS / "alpha")
        self.assertRefused("has no adapter")


class TestMain(Base):
    def run_main(self, *args: str) -> tuple[int, str]:
        stdout, stderr = io.StringIO(), io.StringIO()
        with redirect_stdout(stdout), redirect_stderr(stderr):
            code = build_packs.main(["--root", str(self.root), *args])
        return code, stdout.getvalue() + stderr.getvalue()

    def test_exit_0_when_generated(self):
        code, text = self.run_main("--out", str(self.out))
        self.assertEqual(code, 0, text)
        self.assertIn("Generated alpha: INSTRUCTIONS.md", text)

    def test_exit_1_when_refused(self):
        add_adapter(self.root, "beta", {"rules.md": "no placeholder\n"})
        code, text = self.run_main("--out", str(self.out))
        self.assertEqual(code, 1, text)
        self.assertIn("Nothing was generated", text)

    def test_exit_2_when_the_output_folder_is_not_empty(self):
        self.out.mkdir()
        (self.out / "x").write_text("x")
        code, text = self.run_main("--out", str(self.out))
        self.assertEqual(code, 2, text)


class TestV2(unittest.TestCase):
    """M1-03.V2: generated packs start with the two rules, and a third platform needs only a template.

    Generate every pack from this repository and assert the first rules. Then add a dummy platform's template
    and confirm a pack is generated for it with no other change."""

    def setUp(self):
        self._tmp = tempfile.TemporaryDirectory()
        self.base = Path(self._tmp.name)

    def tearDown(self):
        self._tmp.cleanup()

    def test_every_pack_from_this_repository_starts_with_the_two_rules(self):
        out = self.base / "out"
        packs = build_packs.build(REPO, out)
        self.assertGreaterEqual(len(packs), 2, "at least two AI platforms (M1-03.R1)")
        for name, paths in packs.items():
            instruction_files = [
                rel
                for rel in paths
                if build_packs.PLACEHOLDER in (ADAPTERS / name / build_packs.PACK / rel).read_text(encoding="utf-8")
            ]
            self.assertTrue(instruction_files, f"{name} has an instruction file")
            for rel in instruction_files:
                text = (out / name / rel).read_text(encoding="utf-8")
                self.assertTrue(build_packs.starts_with_rules(text), f"{name}/{rel} starts with the two rules")
                self.assertNotIn(build_packs.PLACEHOLDER, text)

    def test_every_pack_sets_up_the_tool_server_without_a_token(self):
        """M1-03.T2: each pack starts `quorfee serve` from its platform's own settings, and the token comes from
        the platform's secret handling, never from a file in the pack."""
        out = self.base / "out"
        packs = build_packs.build(REPO, out)
        token = re.compile(r"qft_[A-Za-z0-9_-]{20,}")
        for name, paths in packs.items():
            servers = []
            for rel in paths:
                text = (out / name / rel).read_text(encoding="utf-8")
                self.assertIsNone(token.search(text), f"{name}/{rel} holds no caller token")
                if not rel.endswith(".json"):
                    continue
                settings = json.loads(text)
                for group in settings.values():
                    if isinstance(group, dict):
                        servers += [
                            (rel, s) for s in group.values() if isinstance(s, dict) and s.get("command") == "quorfee"
                        ]
            self.assertEqual(len(servers), 1, f"{name} sets up Quorfee's tool server once")
            rel, server = servers[0]
            self.assertEqual(server["args"][0], "serve", f"{name}/{rel} runs quorfee serve")
            self.assertNotIn("--http", server["args"], f"{name}/{rel} uses standard input and output")
            self.assertRegex(
                server.get("env", {}).get("QUORFEE_TOKEN", ""),
                r"^\$\{[^}]+\}$",
                f"{name}/{rel} passes QUORFEE_TOKEN from the platform, never as a value",
            )

        source = SOURCE.read_text(encoding="utf-8")
        for needed in ("quorfee serve", "QUORFEE_TOKEN", "quorfee token --name"):
            self.assertIn(needed, source)

    def test_a_third_platform_needs_only_a_template(self):
        root = self.base / "repo"
        root.mkdir()
        for part in ("contracts", "adapters"):
            shutil.copytree(REPO / part, root / part)
        before = build_packs.build(root, self.base / "before")

        add_adapter(root, "dummy-platform", {".dummy/rules.md": f"---\nscope: all\n---\n{P}\n"})
        after_out = self.base / "after"
        after = build_packs.build(root, after_out)

        self.assertEqual(set(after) - set(before), {"dummy-platform"})
        for name in before:
            self.assertEqual(
                files_under(self.base / "before" / name), files_under(after_out / name), f"{name} is unchanged"
            )
        generated = (after_out / "dummy-platform" / ".dummy" / "rules.md").read_text(encoding="utf-8")
        self.assertTrue(generated.startswith("---\nscope: all\n---\n"))
        self.assertTrue(build_packs.starts_with_rules(generated))


if __name__ == "__main__":
    unittest.main()
