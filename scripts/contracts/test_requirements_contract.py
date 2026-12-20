# SPDX-FileCopyrightText: 2026 David Billingham (Quorfee)
#
# SPDX-License-Identifier: MPL-2.0

"""Tests for the requirements language contract, contracts/requirements/ (M4-01.T1).

Checks that the model's schema is a well-formed JSON Schema document with no technology concept in it
(M4-01.R1), that the worked example's Markdown reads into the worked example's model, as the contract's
README says it is read, and that the model meets the schema and the rules the schema can't express. If the
`jsonschema` package is installed, the example model is validated against the schema, and the schema is shown
to refuse bad models. Without it those tests are skipped, except where QUORFEE_REQUIRE_JSONSCHEMA=1, as in CI.

`read` below follows the README's "Reading the Markdown" closely enough to read the worked example and to show
that the syntax can be read exactly. It is a test helper, not Quorfee's reader, which is the core's
(M4-01.T2), and it refuses only what these tests need it to.

Run: python -m unittest scripts/contracts/test_requirements_contract.py
"""

from __future__ import annotations

import copy
import json
import os
import re
import unittest
from pathlib import Path

ROOT = Path(__file__).resolve().parents[2]
CONTRACT = ROOT / "contracts" / "requirements"
SCHEMA = CONTRACT / "requirements.schema.json"
EXAMPLE_MD = CONTRACT / "examples" / "requirements.md"
EXAMPLE_MODEL = CONTRACT / "examples" / "model.json"
README = CONTRACT / "README.md"
LANGUAGE = "1.1"

SLUG = r"[a-z](?:[a-z0-9]|-(?=[a-z0-9]))*"
HEADING = re.compile(rf"^### (THING|PERSON|SCREEN)-({SLUG}): (\S.*)$")
RULE_BULLET = re.compile(rf"^- \*\*(RULE-{SLUG}):\*\* (\S.*)$")
NEED_BULLET = re.compile(rf"^- \*\*(NEED-{SLUG})(?::\*\*|\*\* \(two people at once\):) (\S.*)$")
FIELD = re.compile(r"^- \*\*(Can be|Change history):\*\* (\S.*)$")
DETAILS_HEADER = "| Id | Detail | Kind | Rules |"

KINDS = {"Text": "text", "Whole number": "whole-number", "Number": "number", "Date": "date"}
KINDS["Date and time"] = "date-and-time"
NUMBER = r"-?(?:0|[1-9][0-9]*)(?:\.[0-9]+)?"
REMOVED = re.compile(
    r"^(\S.*?) is (?:(no longer offered, and ones that have it keep it)|(archived, and ones that have it must be changed soon)"
    r"|deleted: during the upgrade, (\S.*))\.$"
)
EXISTING = re.compile(
    r"^Existing data it refuses is (?:(kept as it is)|(kept, and must be fixed when it is next changed)"
    r"|fixed during the upgrade: (\S.*))\.$"
)


class Refused(Exception):
    pass


def num(text: str):
    return float(text) if "." in text else int(text)


def sentences(cell: str) -> list[str]:
    return [s for s in re.split(r"(?<=\.)\s+", cell.strip()) if s]


def existing_data(sentence: str):
    m = EXISTING.match(sentence)
    if not m:
        return None
    if m.group(1):
        return {"then": "keep"}
    if m.group(2):
        return {"then": "fix-at-next-change"}
    return {"then": "fix-on-upgrade", "how": m.group(3)}


def kind_of(text: str, names: dict[str, str]) -> dict:
    if text in KINDS:
        return {"kind": KINDS[text]}
    if text.startswith("One of: "):
        return {"kind": "one-of", "options": [o.strip() for o in text[len("One of: ") :].split(",")]}
    m = re.fullmatch(r"(Links?) to (\S.*)", text)
    if m and m.group(2) in names:
        return {"kind": "link", "to": names[m.group(2)], "many": m.group(1) == "Links"}
    raise Refused(f"unknown kind: {text}")


def detail_rules(detail_id: str, detail: dict, cell: str, names: dict[str, str]) -> list[dict]:
    rules: list[dict] = []
    parts = sentences(cell)
    i = 0
    choice = 0
    while i < len(parts):
        s = parts[i]
        i += 1
        rule: dict
        if s == "Required.":
            rule, choice = {"rule": "required"}, choice + 1
        elif s == "Optional.":
            choice += 1
            continue
        elif s in ("One line.", "Can run over several lines."):
            rule = {"rule": "lines", "lines": "one" if s == "One line." else "several"}
        elif m := re.fullmatch(r"At most ([1-9][0-9]*) characters\.", s):
            rule = {"rule": "at-most-characters", "characters": int(m.group(1))}
        elif m := re.fullmatch(rf"Between ({NUMBER}) and ({NUMBER})\.", s):
            rule = {"rule": "between", "from": num(m.group(1)), "to": num(m.group(2))}
        elif m := re.fullmatch(r"Up to ([1-9][0-9]*) decimal places?\.", s):
            rule = {"rule": "decimal-places", "places": int(m.group(1))}
        elif s in ("No two the same.", "No two the same, ignoring upper and lower case."):
            rule = {"rule": "no-two-the-same", "ignoring-case": s != "No two the same."}
        elif m := re.fullmatch(r"Starts as (\S.*)\.", s):
            follow = parts[i] if i < len(parts) else ""
            if follow not in ("People can choose otherwise.", "People can't choose otherwise."):
                raise Refused(f"{detail_id}: a starting value must say whether people can choose otherwise")
            i += 1
            value = num(m.group(1)) if detail["kind"] in ("whole-number", "number") else m.group(1)
            rule = {"rule": "starts-as", "value": value, "people-can-choose": follow.startswith("People can ")}
        elif m := re.fullmatch(rf"Given by the app(?:: (who added it|when it was added)|, as (RULE-{SLUG}) says)\.", s):
            choice += 1
            if m.group(2):
                rule = {"rule": "given-by-app", "gives": "as-rule-says", "see": m.group(2)}
            else:
                rule = {"rule": "given-by-app", "gives": m.group(1).replace(" ", "-")}
        elif m := re.fullmatch(r"A linked (\S.*) can't be removed\.", s):
            rule = {"rule": "when-linked-removed", "then": "refuse"}
        elif m := re.fullmatch(r"Removing a linked (\S.*) removes (the link|this too)\.", s):
            rule = {"rule": "when-linked-removed", "then": "unlink" if m.group(2) == "the link" else "remove-this"}
        elif (data := existing_data(s)) is not None and i == 1:
            detail["existing-data"] = data
            continue
        elif (m := REMOVED.match(s)) and detail["kind"] == "one-of":
            stage = "deactivated" if m.group(2) else "archived" if m.group(3) else "deleted"
            slug = re.sub(r"[^a-z0-9]+", "-", m.group(1).lower()).strip("-")
            rule = {"rule": "removed-choice", "choice": m.group(1), "stage": stage}
            if m.group(4):
                rule["how"] = m.group(4)
            rules.append({"id": f"{detail_id}/removed-choice-{slug}", **rule})
            continue
        elif (data := existing_data(s)) is not None:
            if not rules or rules[-1]["rule"] in ("starts-as", "given-by-app", "when-linked-removed"):
                raise Refused(f"{detail_id}: an existing-data sentence must follow the rule it is about")
            rules[-1]["existing-data"] = data
            continue
        else:
            raise Refused(f"{detail_id}: not a rule this language knows: {s}")
        rules.append({"id": f"{detail_id}/{rule['rule']}", **rule})
    if choice != 1:
        raise Refused(f"{detail_id}: say exactly one of Required, Optional or Given by the app")
    return rules


def cells(line: str) -> list[str]:
    return [c.strip() for c in line.strip().strip("|").split("|")]


def paragraphs(lines: list[str]) -> str | None:
    text = "\n\n".join(" ".join(p.split()) for p in "\n".join(lines).split("\n\n") if p.strip())
    return text or None


def read(text: str) -> dict:
    """Reads one requirements document into the model, as contracts/requirements/README.md says."""
    lines = text.split("\n")
    if lines[0] != "---" or "format: requirements/1" not in lines[1 : lines.index("---", 1)]:
        raise Refused("the front matter must say format: requirements/1")
    body = lines[lines.index("---", 1) + 1 :]
    names = {m.group(3): f"THING-{m.group(2)}" for m in map(HEADING.match, body) if m and m.group(1) == "THING"}
    model: dict = {"language": LANGUAGE, "app": {}, "people": [], "things": [], "rules": [], "needs": [], "screens": []}
    current: dict | None = None
    prose: list[str] = []
    rows: list[str] = []

    def finish():
        nonlocal current, prose, rows
        target = current if current is not None else (model["app"] if model["app"] else None)
        if target is not None and paragraphs(prose) and target.get("description") is None:
            target["description"] = paragraphs(prose)
        if current is not None and current.get("_kind") == "THING":
            if not rows or rows[0] != DETAILS_HEADER:
                raise Refused(f"{current['id']}: no details, under the heading {DETAILS_HEADER}")
            for row in rows[2:]:
                did, name, kind, rule_cell = cells(row)
                detail = {"id": did, "name": name, **kind_of(kind, names)}
                detail["rules"] = detail_rules(did, detail, rule_cell, names)
                current["details"].append(detail)
        prose, rows = [], []

    for line in body:
        if line.startswith("#"):
            finish()
            if current is not None:
                current.pop("_kind")
            current = None
            if line.startswith("# ") and not model["app"]:
                model["app"] = {"name": line[2:].strip(), "description": None}
            elif m := HEADING.match(line):
                kind, slug, name = m.groups()
                current = {"_kind": kind, "id": f"{kind}-{slug}", "name": name, "description": None}
                if kind == "THING":
                    current.update({"can-be": ["added", "changed", "removed"], "history": False, "details": []})
                    model["things"].append(current)
                elif kind == "PERSON":
                    model["people"].append(current)
                else:
                    current["statements"] = []
                    model["screens"].append(current)
            else:
                prose = []
            continue
        if m := RULE_BULLET.match(line):
            rule = {"id": m.group(1), "statement": m.group(2)}
            if current is not None and current["_kind"] == "THING":
                rule["on"] = current["id"]
            if (data := existing_data(sentences(m.group(2))[-1])) is not None:
                rule["existing-data"] = data
            model["rules"].append(rule)
        elif m := NEED_BULLET.match(line):
            need = {"id": m.group(1), "kind": "general", "statement": m.group(2)}
            if "(two people at once)" in line:
                need["kind"] = "two-people-at-once"
                need["same-thing"] = [
                    {"thing": names[t], "is": "whole" if w == "a whole" else "one-detail"}
                    for w, t in re.findall(r"The same thing is (a whole|one detail of a) ([^.]+)\.", m.group(2))
                ]
            model["needs"].append(need)
        elif current is not None and current["_kind"] == "THING" and (m := FIELD.match(line)):
            if m.group(1) == "Can be":
                value = m.group(2)
                current["can-be"] = [] if value == "only added by the app" else [v.strip() for v in value.split(",")]
            else:
                current["history"] = m.group(2) == "kept"
        elif current is not None and current["_kind"] != "THING" and line.startswith("- "):
            current.setdefault("can" if current["_kind"] == "PERSON" else "statements", []).append(line[2:].strip())
        elif line.startswith("|") and current is not None:
            rows.append(line.strip())
        elif current is not None or model["app"]:
            prose.append(line)
    finish()
    if current is not None:
        current.pop("_kind")
    for item in [model["app"], *model["people"], *model["things"], *model["screens"]]:
        if item.get("description") is None:
            item.pop("description", None)
    return {k: v for k, v in model.items() if v != []}


def load(path: Path):
    return json.loads(path.read_text(encoding="utf-8"))


def rule_problems(model: dict) -> list[str]:
    """The rules the schema can't express, from the contract's README."""
    problems = []
    seen: set[str] = set()
    things = {t["id"]: t for t in model["things"]}
    rule_ids = {r["id"] for r in model.get("rules", [])}
    everything = (
        model.get("people", [])
        + model["things"]
        + model.get("rules", [])
        + model.get("needs", [])
        + model.get("screens", [])
        + [d for t in model["things"] for d in t["details"]]
    )
    for item in everything:
        if item["id"] in seen:
            problems.append(f"{item['id']} is used twice")
        seen.add(item["id"])
    names = [t["name"] for t in model["things"]]
    for name in sorted({n for n in names if names.count(n) > 1}):
        problems.append(f"two things are called {name}")
    for thing in model["things"]:
        prefix = thing["id"].removeprefix("THING-") + "."
        for detail in thing["details"]:
            did, kind = detail["id"], detail["kind"]
            rules = {r["rule"]: r for r in detail["rules"] if r["rule"] != "removed-choice"}
            removed = [r for r in detail["rules"] if r["rule"] == "removed-choice"]
            if not did.startswith(prefix):
                problems.append(f"{did} doesn't start with {prefix}")
            if len(rules) + len(removed) != len(detail["rules"]):
                problems.append(f"{did} has a rule twice")
            if kind == "text" and "given-by-app" not in rules and "lines" not in rules:
                problems.append(f"{did} doesn't say whether it is one line or several")
            allowed = {
                "text": {"required", "lines", "at-most-characters", "no-two-the-same", "starts-as", "given-by-app"},
                "whole-number": {"required", "between", "no-two-the-same", "starts-as", "given-by-app"},
                "number": {"required", "between", "decimal-places", "no-two-the-same", "starts-as"},
                "date": {"required", "no-two-the-same", "given-by-app"},
                "date-and-time": {"required", "given-by-app"},
                "one-of": {"required", "starts-as"},  # and removed-choice, checked below
                "link": {"required", "no-two-the-same", "when-linked-removed"},
            }[kind]
            for name in sorted(set(rules) - allowed):
                problems.append(f"{did}: a {kind} detail can't have the rule {name}")
            if removed and kind != "one-of":
                problems.append(f"{did}: only a one-of has removed choices")
            for r in removed:
                if r["choice"] in detail.get("options", []):
                    problems.append(f"{did}: {r['choice']} is removed, so it isn't one of its choices")
            if kind == "number" and "decimal-places" not in rules:
                problems.append(f"{did}: a number must say its decimal places")
            if "given-by-app" in rules and set(rules) & {"required", "starts-as"}:
                problems.append(f"{did}: a detail the app gives is never required or started by people")
            given = rules.get("given-by-app", {})
            if given.get("gives") == "who-added-it" and kind != "text":
                problems.append(f"{did}: who added it is a text")
            if given.get("gives") == "when-it-was-added" and kind not in ("date", "date-and-time"):
                problems.append(f"{did}: when it was added is a date, or a date and time")
            if given.get("gives") == "as-rule-says" and kind not in ("text", "whole-number", "date"):
                problems.append(f"{did}: a rule can give a text, a whole number or a date")
            if rules.get("no-two-the-same", {}).get("ignoring-case") and kind != "text":
                problems.append(f"{did}: only a text has upper and lower case")
            if given.get("see") and given["see"] not in rule_ids:
                problems.append(f"{did}: {given['see']} isn't a rule")
            start = rules.get("starts-as")
            if start and kind == "one-of" and start["value"] not in detail["options"]:
                problems.append(f"{did}: starts as {start['value']}, which isn't one of its options")
            if kind == "link":
                if detail["to"] not in things:
                    problems.append(f"{did}: links to {detail['to']}, which isn't a thing")
                elif "removed" in things[detail["to"]]["can-be"] and "when-linked-removed" not in rules:
                    problems.append(f"{did}: doesn't say what happens when a linked {detail['to']} is removed")
                removal = rules.get("when-linked-removed", {}).get("then")
                if removal == "unlink" and "required" in rules and not detail["many"]:
                    problems.append(f"{did}: a required link to one thing can't just lose its link")
    for rule in model.get("rules", []):
        if rule.get("on") and rule["on"] not in things:
            problems.append(f"{rule['id']}: on {rule['on']}, which isn't a thing")
    for need in model.get("needs", []):
        for same in need.get("same-thing", []):
            if same["thing"] not in things:
                problems.append(f"{need['id']}: {same['thing']} isn't a thing")
    return problems


# Technology concepts the model's schema must have no construct or word for (ADR 0002, section 3; M4-01.R1).
TECHNOLOGY = (
    "table",
    "column",
    "row",
    "key",
    "index",
    "orm",
    "sql",
    "query",
    "database",
    "file",
    "endpoint",
    "api",
    "http",
    "framework",
    "product",
    "vendor",
    "host",
    "provider",
    "sync",
    "async",
    "thread",
    "queue",
    "cache",
    "varchar",
    "boolean",
    "integer",
    "float",
    "string",
    "foreign",
    "primary",
    "null",
)
SCHEMA_KEYWORDS = {"type", "$schema", "$id", "$ref", "$defs", "enum", "const", "pattern", "format"}


def words_of_schema(node, out: list[str]) -> list[str]:
    """Every property name, description, title, enum value and constant the schema defines, not its keywords."""
    if isinstance(node, dict):
        for key, value in node.items():
            if key in ("properties", "$defs"):
                out.extend(value.keys())
            if key in ("description", "title") and isinstance(value, str):
                out.append(value)
            elif key == "enum":
                out.extend(str(v) for v in value)
            elif key == "const" and isinstance(value, str):
                out.append(value)
            if key not in ("type", "$schema"):
                words_of_schema(value, out)
    elif isinstance(node, list):
        for item in node:
            words_of_schema(item, out)
    return out


class TheSchema(unittest.TestCase):
    def test_is_draft_2020_12_with_its_id(self):
        schema = load(SCHEMA)
        self.assertEqual(schema["$schema"], "https://json-schema.org/draft/2020-12/schema")
        self.assertEqual(schema["$id"], "urn:quorfee:contract:requirements/1")
        self.assertTrue(re.fullmatch(schema["properties"]["language"]["pattern"], LANGUAGE))

    def test_every_pattern_compiles(self):
        for pattern in re.findall(r'"pattern":\s*("(?:[^"\\]|\\.)*")', SCHEMA.read_text(encoding="utf-8")):
            re.compile(json.loads(pattern))

    def test_has_no_technology_concept(self):
        text = " ".join(words_of_schema(load(SCHEMA), [])).lower()
        found = [w for w in TECHNOLOGY if re.search(rf"(?<![a-z]){w}s?(?![a-z])", text)]
        self.assertEqual(found, [], "the requirements model's schema names a technology concept")

    def test_every_detail_rule_and_kind_is_in_the_readme(self):
        schema, readme = load(SCHEMA), README.read_text(encoding="utf-8")
        for rule in schema["$defs"]["detail-rule"]["properties"]["rule"]["enum"]:
            self.assertIn(f"`{rule}`", readme)
        for kind in schema["$defs"]["detail"]["properties"]["kind"]["enum"]:
            self.assertIn(f"`{kind}`", readme)


class TheExample(unittest.TestCase):
    def test_the_markdown_reads_into_the_model(self):
        self.assertEqual(read(EXAMPLE_MD.read_text(encoding="utf-8")), load(EXAMPLE_MODEL))

    def test_meets_the_rules(self):
        self.assertEqual(rule_problems(load(EXAMPLE_MODEL)), [])

    def test_uses_every_kind_and_every_detail_rule(self):
        schema, model = load(SCHEMA), load(EXAMPLE_MODEL)
        details = [d for t in model["things"] for d in t["details"]]
        self.assertEqual({d["kind"] for d in details}, set(schema["$defs"]["detail"]["properties"]["kind"]["enum"]))
        self.assertEqual(
            {r["rule"] for d in details for r in d["rules"]},
            set(schema["$defs"]["detail-rule"]["properties"]["rule"]["enum"]),
        )

    def test_an_open_standard_goal_is_written_without_a_product(self):
        statements = [n["statement"] for n in load(EXAMPLE_MODEL)["needs"]]
        self.assertIn("Signing in is OAuth 2.0 compliant.", statements)

    def test_the_rules_catch_what_they_should(self):
        model = load(EXAMPLE_MODEL)
        cases = [
            (lambda m: m["rules"].append(dict(m["rules"][0])), "RULE-tool-reference is used twice"),
            (lambda m: m["things"][1]["details"][1].__setitem__("id", "loan.name"), "doesn't start with tool."),
            (lambda m: m["things"][1]["details"][1]["rules"].pop(1), "one line or several"),
            (lambda m: m["things"][1]["details"][5]["rules"].pop(0), "must say its decimal places"),
            (lambda m: m["things"][1]["details"][6]["rules"].clear(), "doesn't say what happens"),
            (lambda m: m["things"][1]["details"][3]["rules"][1].__setitem__("value", "Lost"), "isn't one of"),
            (lambda m: m["things"][2]["details"][3]["rules"][0].__setitem__("gives", "when-it-was-added"), "a date"),
            (lambda m: m["things"][1]["details"][0]["rules"][0].__setitem__("see", "RULE-none"), "isn't a rule"),
            (lambda m: m["things"][2]["details"][4]["rules"].append({"id": "x/between", "rule": "between"}), "can't"),
            (lambda m: m["things"][1]["details"][3]["rules"][2].__setitem__("choice", "Worn"), "is removed"),
        ]
        for change, expected in cases:
            bad = copy.deepcopy(model)
            change(bad)
            with self.subTest(expected=expected):
                self.assertTrue(any(expected in p for p in rule_problems(bad)), rule_problems(bad))


class TheReader(unittest.TestCase):
    """The syntax refuses what the contract says it refuses, rather than guessing."""

    def table(self, rules: str, kind: str = "Text") -> str:
        return (
            "---\nformat: requirements/1\n---\n# App\n\n### THING-item: Item\n\n"
            f"{DETAILS_HEADER}\n|---|---|---|---|\n| item.name | Name | {kind} | {rules} |\n"
        )

    def test_reads_a_small_document(self):
        model = read(self.table("Required. One line. At most 10 characters."))
        self.assertEqual(
            model["things"][0]["details"][0]["rules"][1], {"id": "item.name/lines", "rule": "lines", "lines": "one"}
        )

    def test_refuses_what_it_should(self):
        for rules, kind in (
            ("One line.", "Text"),
            ("Required. Optional. One line.", "Text"),
            ("Required. One line. Stored as varchar(80).", "Text"),
            ("Required. Starts as Good.", "One of: Good, Worn"),
            ("Optional. Existing data it refuses is kept as it is. One line.", "Text"),
            ("Required. One line. Small is no longer offered, and ones that have it keep it.", "Text"),
            ("Required.", "Money"),
        ):
            with self.subTest(rules=rules, kind=kind), self.assertRaises(Refused):
                read(self.table(rules, kind))


def _validator():
    try:
        import jsonschema
    except ImportError:
        if os.environ.get("QUORFEE_REQUIRE_JSONSCHEMA") == "1":
            raise
        return None
    return jsonschema


@unittest.skipUnless(_validator() or os.environ.get("QUORFEE_REQUIRE_JSONSCHEMA") == "1", "jsonschema isn't installed")
class AgainstTheSchema(unittest.TestCase):
    def setUp(self):
        jsonschema = _validator()
        jsonschema.Draft202012Validator.check_schema(load(SCHEMA))
        self.validator = jsonschema.Draft202012Validator(load(SCHEMA))

    def test_the_example_validates(self):
        self.validator.validate(load(EXAMPLE_MODEL))

    def test_bad_models_are_refused(self):
        for change in (
            lambda m: m.__setitem__("language", "2.0"),
            lambda m: m.pop("things"),
            lambda m: m["things"][0].__setitem__("table", "categories"),
            lambda m: m["things"][0].__setitem__("id", "category"),
            lambda m: m["things"][0]["details"][0].__setitem__("kind", "varchar"),
            lambda m: m["things"][0]["details"][0].__setitem__("options", ["a", "b"]),
            lambda m: m["things"][1]["details"][3].pop("options"),
            lambda m: m["things"][1]["details"][6].pop("many"),
            lambda m: m["things"][1]["details"][1]["rules"][0].__setitem__("index", True),
            lambda m: m["things"][1]["details"][1]["rules"][2].pop("characters"),
            lambda m: m["things"][1]["details"][3]["rules"][1].pop("people-can-choose"),
            lambda m: m["things"][1]["details"][0]["rules"][0].pop("see"),
            lambda m: m["rules"][2]["existing-data"].pop("how"),
            lambda m: m["needs"][0].pop("same-thing"),
            lambda m: m["needs"][1].__setitem__("same-thing", [{"thing": "THING-tool", "is": "whole"}]),
            lambda m: m["screens"][0].__setitem__("statements", []),
            lambda m: m["things"][1]["details"][3]["rules"][3].pop("how"),
            lambda m: m["things"][1]["details"][3]["rules"][2].__setitem__("stage", "hidden"),
        ):
            model = copy.deepcopy(load(EXAMPLE_MODEL))
            change(model)
            with self.subTest(model=model):
                self.assertFalse(self.validator.is_valid(model))


if __name__ == "__main__":
    unittest.main()
