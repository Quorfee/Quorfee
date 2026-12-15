# SPDX-FileCopyrightText: 2026 David Billingham (Quorfee)
#
# SPDX-License-Identifier: MPL-2.0

"""Tests for the dependency-rule check (M0-03.T1, for M0-03.V1).

Run: python -m unittest scripts/layout/test_check_layout.py   (standard library only)
"""

from __future__ import annotations

import io
import sys
import tempfile
import unittest
from contextlib import redirect_stdout
from pathlib import Path

sys.path.insert(0, str(Path(__file__).resolve().parent))

import check_layout  # noqa: E402

REPO = Path(__file__).resolve().parents[2]
AREAS = [
    "contracts",
    "core",
    "adapters",
    "roles",
    "skills",
    "workflows",
    "templates",
    "samples",
    "conformance",
    "scripts",
    "spikes",
    "docs",
]


class Skeleton(unittest.TestCase):
    """An empty skeleton in a temporary folder, with one file per test."""

    def setUp(self):
        self._tmp = tempfile.TemporaryDirectory()
        self.root = Path(self._tmp.name)
        for area in AREAS:
            self.write(f"{area}/README.md", f"# {area}\n\nMay depend on `contracts/`, never on `core/`.\n")

    def tearDown(self):
        self._tmp.cleanup()

    def write(self, rel: str, text: str = "") -> None:
        path = self.root / rel
        path.parent.mkdir(parents=True, exist_ok=True)
        path.write_text(text, encoding="utf-8")

    def breaches(self):
        return check_layout.check(self.root)

    def assertBreach(self, path: str, *words: str):
        found = [b for b in self.breaches() if b.path == path]
        self.assertTrue(found, f"expected a breach in {path}, got {self.breaches()}")
        text = " ".join(str(b) for b in found)
        for w in words:
            self.assertIn(w, text)

    def assertClean(self):
        self.assertEqual(self.breaches(), [])


class TheRepository(unittest.TestCase):
    def test_this_repository_passes(self):
        # M0-03.V1: given the skeleton, the check passes.
        self.assertEqual(check_layout.check(REPO), [])

    def test_main_exit_codes(self):
        with redirect_stdout(io.StringIO()):
            self.assertEqual(check_layout.main(["--root", str(REPO)]), 0)
            self.assertEqual(check_layout.main(["--root", str(REPO / "no-such-folder")]), 2)


class TheV1Breaches(Skeleton):
    """The two breaches M0-03.V1 names: each fails and is named."""

    def test_empty_skeleton_passes(self):
        self.assertClean()

    def test_core_naming_an_adapter_by_id_fails(self):
        self.write("adapters/storage/sqlite-storage/manifest.json", "{}")
        self.write("core/Engine.cs", 'var a = Load("sqlite-storage");\n')
        self.assertBreach("core/Engine.cs", "sqlite-storage", "capability bindings")

    def test_core_naming_an_adapter_path_fails(self):
        self.write("core/Engine.cs", 'var p = "adapters/storage/x/run";\n')
        self.assertBreach("core/Engine.cs", "`core/` must never depend on `adapters/`")

    def test_adapter_referencing_core_fails(self):
        self.write("adapters/storage/x/run.py", "import sys\nsys.path.append('../../../core/lib')\n")
        self.assertBreach("adapters/storage/x/run.py", "`adapters/` must never depend on `core/`")

    def test_dotnet_adapter_project_reference_to_core_fails(self):
        self.write(
            "adapters/storage/x/X.csproj",
            '<ProjectReference Include="..\\..\\..\\core\\Quorfee.Core.csproj" />\n',
        )
        self.assertBreach("adapters/storage/x/X.csproj", "`core/`")

    def test_main_names_the_breach_and_exits_1(self):
        self.write("adapters/storage/x/run.py", "open('../../../core/x')\n")
        out = io.StringIO()
        with redirect_stdout(out):
            code = check_layout.main(["--root", str(self.root)])
        self.assertEqual(code, 1)
        self.assertIn("BREACH adapters/storage/x/run.py:1", out.getvalue())


class TheRuleTable(Skeleton):
    def test_contracts_depend_on_nothing(self):
        self.write("contracts/profile/schema.json", '{"$ref": "../../roles/x.md"}')
        self.assertBreach("contracts/profile/schema.json", "`contracts/` must never depend on `roles/`")

    def test_roles_may_name_skills_and_contracts(self):
        self.write("roles/tester.md", "Uses skills/derive-tests.md and contracts/role/schema.json\n")
        self.assertClean()

    def test_skills_may_not_depend_on_roles(self):
        self.write("skills/x.md", "See roles/tester.md\n")
        self.assertBreach("skills/x.md", "`skills/` must never depend on `roles/`")

    def test_nothing_depends_on_support_areas(self):
        self.write("roles/x.md", "See docs/GLOSSARY.md\n")
        self.assertBreach("roles/x.md", "`roles/` must never depend on `docs/`")

    def test_support_areas_may_read_anything(self):
        self.write("scripts/tool.py", "open('core/x'); open('adapters/a/b/c')\n")
        self.write("docs/guide.md", "The core lives in core/ and adapters in adapters/.\n")
        self.assertClean()

    def test_core_tests_may_read_samples(self):
        self.write("core/Quorfee.Core.Tests/Fixtures.cs", 'var f = "../../samples/golf-society/x.md";\n')
        self.assertClean()

    def test_core_may_not_ship_samples(self):
        self.write("core/Quorfee.Core/Fixtures.cs", 'var f = "../../samples/golf-society/x.md";\n')
        self.assertBreach("core/Quorfee.Core/Fixtures.cs", "only from its tests")

    def test_adapter_tests_may_read_samples(self):
        self.write("adapters/storage/x/tests/test_run.py", "open('../../../../samples/business-analysis/a.md')\n")
        self.assertClean()

    def test_adapter_may_not_depend_on_another_adapter(self):
        self.write("adapters/storage/x/run.py", "open('../y/run.py')\n")
        self.assertBreach("adapters/storage/x/run.py", "never on another adapter")

    def test_adapter_may_refer_to_itself(self):
        self.write("adapters/storage/x/run.py", "open('adapters/storage/x/data.json')\n")
        self.assertClean()

    def test_a_local_folder_named_like_an_area_is_not_a_reference(self):
        self.write("adapters/storage/x/core/model.py", "")
        self.write("adapters/storage/x/run.py", "from core/model import thing\n")
        self.assertClean()

    def test_a_nested_path_is_not_a_reference(self):
        self.write("adapters/storage/x/run.py", "open('src/core/model.py')\n")
        self.assertClean()

    def test_conformance_may_not_read_core_source(self):
        self.write("conformance/runner.py", "open('../core/Program.cs')\n")
        self.assertBreach("conformance/runner.py", "`conformance/` must never depend on `core/`")

    def test_conformance_may_read_samples(self):
        self.write("conformance/fixtures/a.json", '{"from": "../../samples/golf-society/x.md"}')
        self.assertClean()

    def test_area_readme_is_documentation(self):
        self.write("core/README.md", "Never depends on adapters/, roles/ or skills/.\n")
        self.assertClean()

    def test_nested_readme_is_checked(self):
        self.write("skills/pack/README.md", "Used by roles/tester.md\n")
        self.assertBreach("skills/pack/README.md", "`roles/`")


class TheIdsAndTerms(Skeleton):
    def test_core_may_say_host(self):
        self.write("adapters/ai-provider/host/manifest.json", "{}")
        self.write("core/Route.cs", 'const string Provider = "host";\n')
        self.assertClean()

    def test_workflows_may_not_name_a_role(self):
        self.write("roles/security-officer.md", "# Security officer\n")
        self.write("workflows/release.md", "Gate: security-officer approves.\n")
        self.assertBreach("workflows/release.md", "role `security-officer`")

    def test_workflows_may_name_a_responsibility(self):
        self.write("roles/security-officer.md", "# Security officer\n")
        self.write("workflows/release.md", "Gate: approve-security.\n")
        self.assertClean()

    def test_core_may_not_name_a_role(self):
        self.write("roles/tester.md", "# Tester\n")
        self.write("core/Gates.cs", 'if (role == "tester") {}\n')
        self.assertBreach("core/Gates.cs", "role `tester`")

    def test_sample_term_in_skills_fails(self):
        self.write("samples/golf-society/terms.txt", "# Golf society terms\nGolfer Age\nhandicap\n")
        self.write("skills/x.md", "Validate the golfer age field.\n")
        self.assertBreach("skills/x.md", "sample-domain term `Golfer Age`")

    def test_sample_term_in_adapter_is_allowed(self):
        self.write("samples/golf-society/terms.txt", "handicap\n")
        self.write("adapters/storage/x/tests/test_a.py", "# reads the handicap fixture\n")
        self.assertClean()

    def test_term_matches_whole_words_only(self):
        self.write("samples/golf-society/terms.txt", "par\n")
        self.write("skills/x.md", "Compare each part of the parser.\n")
        self.assertClean()


class TheDotNetContainment(Skeleton):
    def test_dotnet_in_core_is_allowed(self):
        self.write("core/Quorfee.Core/Quorfee.Core.csproj", "<Project />")
        self.write("core/global.json", "{}")
        self.assertClean()

    def test_dotnet_in_an_adapter_is_allowed(self):
        self.write("adapters/storage/x/X.csproj", "<Project />")
        self.assertClean()

    def test_dotnet_in_roles_fails(self):
        self.write("roles/Role.cs", "class Role {}")
        self.assertBreach("roles/Role.cs", ".NET file outside `core/`")

    def test_dotnet_at_the_root_fails(self):
        self.write("Quorfee.sln", "")
        self.assertBreach("Quorfee.sln", ".NET")

    def test_dotnet_in_spikes_is_allowed(self):
        self.write("spikes/s/App.cs", "")
        self.assertClean()


if __name__ == "__main__":
    unittest.main()
