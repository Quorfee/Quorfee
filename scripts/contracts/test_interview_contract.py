# SPDX-FileCopyrightText: 2026 David Billingham (Quorfee)
#
# SPDX-License-Identifier: MPL-2.0

"""Tests for the interview flow contract, contracts/interview/, and the default setup flow (M2-01.T1).

Checks that the schema is a well-formed JSON Schema document, that the default flow and the worked example meet
the schema and the rules the schema can't express, and that those rules, as written here, catch what they are
meant to catch. If the `jsonschema` package is installed, the flows are also validated against the schema, and
the schema is shown to refuse bad flows. Without it those tests are skipped, except where
QUORFEE_REQUIRE_JSONSCHEMA=1, as in CI, which installs a pinned jsonschema so they always run there.

`questions_asked` is a minimal reading of "How a flow is run" in the contract, enough to show which questions
the default flow reaches for each owner type. It is a test of the flow's data, not Quorfee's interview engine,
which is M2-01.T2; the Feature's own Tests (M2-01.V1 to V3) run against that engine.

Run: python -m unittest scripts/contracts/test_interview_contract.py
"""

from __future__ import annotations

import copy
import json
import os
import re
import unittest
from pathlib import Path

ROOT = Path(__file__).resolve().parents[2]
INTERVIEW = ROOT / "contracts" / "interview"
SCHEMA = INTERVIEW / "interview.schema.json"
SETUP = INTERVIEW / "setup.json"
ID = re.compile(r"^[a-z](?:[a-z0-9]|-(?=[a-z0-9]))*$")

# The questions EXAMPLES.md, Example 1, asks an individual, in its order.
EXAMPLE_1 = [
    "owner-type",
    "app-repository",
    "form-factors",
    "data-location",
    "data-format",
    "authentication",
    "framework",
    "look-and-feel",
    "project-method",
    "change-method",
]

# The technologies Example 1's owner names, and others like them. None is a default, so none is in a flow.
TECHNOLOGIES = ["azure", "sql server", "oauth", ".net", "github", "itil", "react", "aws", "google", "microsoft"]


def load(path: Path):
    return json.loads(path.read_text(encoding="utf-8"))


def flows() -> dict[str, dict]:
    return {"setup": load(SETUP), **{p.stem: load(p) for p in sorted((INTERVIEW / "examples").glob("*.json"))}}


def named_in(condition: dict) -> list[tuple[str, dict]]:
    """Every (form, body) in a condition, nested ones included."""
    ((form, body),) = condition.items()
    found = [(form, body)]
    if form in ("all", "any"):
        for inner in body:
            found += named_in(inner)
    elif form == "not":
        found += named_in(body)
    return found


def rule_problems(flow: dict) -> list[str]:
    """The rules the schema can't express (the contract's README.md, rules 1 to 5), for one flow."""
    problems = []
    questions = flow["questions"]
    seen: dict[str, dict] = {}
    for q in questions:
        if q["id"] in seen:
            problems.append(f"question {q['id']} is listed twice")
        answer = q["answer"]
        if answer["kind"] == "choice":
            option_ids = [o["id"] for o in answer["options"]]
            if len(set(option_ids)) != len(option_ids):
                problems.append(f"{q['id']} lists an option twice")
        seen.setdefault(q["id"], q)

    owner = questions[0]
    if owner["id"] != flow["owner-type"]:
        problems.append(f"the owner-type question {flow['owner-type']} isn't the first question")
    elif (
        owner["answer"]["kind"] != "choice"
        or owner["answer"].get("multiple")
        or any(k in owner for k in ("for", "when", "default"))
    ):
        problems.append("the owner-type question must be a single choice with no for, when or default")
    owner_types = {o["id"] for o in owner["answer"].get("options", [])}

    earlier: dict[str, dict] = {}
    for q in questions:
        qid = q["id"]
        for t in q.get("for", []):
            if t not in owner_types:
                problems.append(f"{qid} is for {t}, which isn't an owner type")
        for form, body in named_in(q["when"]) if "when" in q else []:
            if form in ("all", "any", "not"):
                continue
            name = body if form == "answered" else body["question"]
            if name not in earlier:
                problems.append(f"{qid} names {name}, which isn't an earlier question")
                continue
            other = earlier[name]["answer"]
            if form in ("chose", "chose-at-least") and other["kind"] != "choice":
                problems.append(f"{qid} uses {form} on {name}, which isn't a choice")
                continue
            if form == "chose" and body["option"] not in {o["id"] for o in other["options"]}:
                problems.append(f"{qid} names option {body['option']}, which {name} doesn't offer")
            if form == "chose-at-least" and (not other.get("multiple") or body["count"] > len(other["options"])):
                problems.append(f"{qid} counts the options of {name}, which can't have {body['count']} chosen")
        for name in q["answer"].get("compatible-with", []):
            if name not in earlier:
                problems.append(f"{qid} is compatible with {name}, which isn't an earlier question")
            elif earlier[name]["answer"]["kind"] not in ("adapter", "choice"):
                problems.append(f"{qid} is compatible with {name}, which is neither an adapter nor a choice")
        default = q.get("default", {})
        if q["answer"]["kind"] == "choice":
            offered = {o["id"] for o in q["answer"]["options"]}
            multiple = q["answer"].get("multiple", False)
            if "option" in default and (multiple or default["option"] not in offered):
                problems.append(f"{qid}'s default must be one of its options, as `option`, for a single choice")
            if "options" in default and (not multiple or not set(default["options"]) <= offered):
                problems.append(f"{qid}'s default must be some of its options, as `options`, for a multiple choice")
        advice = q["answer"].get("advise-one")
        if advice is not None:
            if q["answer"]["kind"] != "choice" or not q["answer"].get("multiple"):
                problems.append(f"{qid} gives advice on choosing several, but isn't a multiple choice")
            for t in advice.get("short-for", []):
                if t not in owner_types:
                    problems.append(f"{qid}'s advice is short for {t}, which isn't an owner type")
        earlier.setdefault(qid, q)
    return problems


def holds(condition: dict, answers: dict) -> bool:
    ((form, body),) = condition.items()
    if form == "answered":
        return body in answers
    if form == "chose":
        given = answers.get(body["question"])
        return body["option"] in (given if isinstance(given, list) else [given])
    if form == "chose-at-least":
        given = answers.get(body["question"])
        return isinstance(given, list) and len(given) >= body["count"]
    if form == "all":
        return all(holds(c, answers) for c in body)
    if form == "any":
        return any(holds(c, answers) for c in body)
    return not holds(body, answers)


def questions_asked(flow: dict, answers: dict) -> list[str]:
    """The questions asked, in order, given the answers the owner would give. A question missing from `answers`
    is one the owner skips to ask later, so it doesn't count as answered."""
    owner_type = answers[flow["owner-type"]]
    asked = []
    for q in flow["questions"]:
        if owner_type not in q.get("for", [owner_type]):
            continue
        if "when" in q and not holds(q["when"], answers):
            continue
        asked.append(q["id"])
    return asked


class TheSchema(unittest.TestCase):
    def test_is_draft_2020_12_with_its_id_and_format(self):
        schema = load(SCHEMA)
        self.assertEqual(schema["$schema"], "https://json-schema.org/draft/2020-12/schema")
        self.assertEqual(schema["$id"], "urn:quorfee:contract:interview/1")
        self.assertEqual(schema["properties"]["format"]["const"], "interview/1")

    def test_ids_follow_adr_0004(self):
        id_rule = load(SCHEMA)["$defs"]["id"]
        self.assertEqual(id_rule["pattern"], ID.pattern)
        self.assertEqual(id_rule["maxLength"], 64)

    def test_every_pattern_compiles(self):
        for pattern in re.findall(r'"pattern":\s*("(?:[^"\\]|\\.)*")', SCHEMA.read_text(encoding="utf-8")):
            re.compile(json.loads(pattern))

    def test_the_answer_kinds_are_the_four(self):
        kinds = load(SCHEMA)["$defs"]["answer"]["properties"]["kind"]["enum"]
        self.assertEqual(kinds, ["choice", "text", "adapter", "workflow"])


class TheFlows(unittest.TestCase):
    def test_meet_every_rule(self):
        for name, flow in flows().items():
            with self.subTest(flow=name):
                self.assertEqual(rule_problems(flow), [])

    def test_never_name_a_technology(self):
        for name in ["setup.json", *(f"examples/{p.name}" for p in (INTERVIEW / "examples").glob("*.json"))]:
            text = (INTERVIEW / name).read_text(encoding="utf-8").lower()
            for technology in TECHNOLOGIES:
                with self.subTest(flow=name, technology=technology):
                    self.assertNotRegex(text, r"(?<![\w.])" + re.escape(technology) + r"(?!\w)")

    def test_never_use_a_sample_domain_term(self):
        for name, flow in flows().items():
            text = json.dumps(flow).lower()
            for term in ("golf", "golfer", "nickname", "society"):
                with self.subTest(flow=name, term=term):
                    self.assertNotIn(term, text)


class TheSetupFlow(unittest.TestCase):
    def setUp(self):
        self.flow = load(SETUP)
        self.by_id = {q["id"]: q for q in self.flow["questions"]}

    def test_is_the_setup_interview(self):
        self.assertEqual(self.flow["id"], "setup")
        self.assertEqual(self.flow["owner-type"], "owner-type")

    def test_offers_organisation_and_individual(self):
        options = [o["id"] for o in self.by_id["owner-type"]["answer"]["options"]]
        self.assertEqual(options, ["organisation", "individual"])

    def test_an_individual_is_asked_example_1s_questions_and_no_other(self):
        self.assertEqual(questions_asked(self.flow, {"owner-type": "individual"}), EXAMPLE_1)

    def test_an_individual_is_never_asked_a_corporate_only_question(self):
        corporate = {q["id"] for q in self.flow["questions"] if q.get("for") == ["organisation"]}
        self.assertEqual(corporate, {"directory", "brand", "operating-rules", "process-modelling"})
        self.assertFalse(corporate & set(questions_asked(self.flow, {"owner-type": "individual"})))

    def test_an_organisation_is_asked_every_question(self):
        asked = questions_asked(self.flow, {"owner-type": "organisation"})
        self.assertEqual(asked, [q["id"] for q in self.flow["questions"]])

    def test_technology_comes_only_from_installed_adapters(self):
        for q in self.flow["questions"]:
            if q["answer"]["kind"] == "choice":
                with self.subTest(question=q["id"]):
                    self.assertIn(q["id"], ("owner-type", "form-factors"))

    def test_every_question_but_the_owner_type_can_be_skipped(self):
        for q in self.flow["questions"][1:]:
            with self.subTest(question=q["id"]):
                self.assertIn("default", q)

    def test_no_default_names_a_technology_or_picks_a_platform(self):
        for q in self.flow["questions"]:
            default = q.get("default", {})
            with self.subTest(question=q["id"]):
                self.assertFalse({"option", "options"} & set(default))

    def test_advises_starting_with_one_platform_and_keeps_it_short_for_individuals(self):
        advice = self.by_id["form-factors"]["answer"]["advise-one"]
        self.assertIn("building, testing, signing, releasing and supporting", advice["adds"])
        self.assertEqual(advice["suggest"], "after the first release")
        self.assertEqual(advice["short-for"], ["individual"])

    def test_adapter_choices_adapt_to_earlier_answers(self):
        self.assertEqual(self.by_id["data-format"]["answer"]["compatible-with"], ["data-location"])
        self.assertEqual(self.by_id["authentication"]["answer"]["compatible-with"], ["directory"])
        self.assertEqual(self.by_id["framework"]["answer"]["compatible-with"], ["form-factors"])


class TheExample(unittest.TestCase):
    def setUp(self):
        self.flow = load(INTERVIEW / "examples" / "short.json")

    def test_asks_more_when_several_options_are_chosen(self):
        one = {"owner-type": "individual", "reminder-times": ["morning"]}
        two = {"owner-type": "individual", "reminder-times": ["morning", "evening"]}
        self.assertNotIn("combine-reminders", questions_asked(self.flow, one))
        self.assertIn("combine-reminders", questions_asked(self.flow, two))

    def test_asks_organisations_more_only_given_earlier_answers(self):
        base = {"owner-type": "organisation", "reminder-times": ["morning", "evening"]}
        worded = {**base, "reminder-wording": "Short"}
        self.assertNotIn("wording-approval", questions_asked(self.flow, base))
        self.assertIn("wording-approval", questions_asked(self.flow, worded))
        self.assertNotIn("wording-approval", questions_asked(self.flow, {**worded, "combine-reminders": "yes"}))
        self.assertNotIn("wording-approval", questions_asked(self.flow, {**worded, "owner-type": "individual"}))


class TheRules(unittest.TestCase):
    """Each rule, as written here, catches what it is meant to catch."""

    def assertCaught(self, change, expected: str):
        flow = copy.deepcopy(load(SETUP))
        change(flow)
        problems = rule_problems(flow)
        self.assertTrue(any(expected in p for p in problems), problems)

    def q(self, flow, qid):
        return next(q for q in flow["questions"] if q["id"] == qid)

    def test_a_question_listed_twice(self):
        self.assertCaught(lambda f: f["questions"].append(copy.deepcopy(f["questions"][-1])), "listed twice")

    def test_an_option_listed_twice(self):
        self.assertCaught(
            lambda f: self.q(f, "form-factors")["answer"]["options"].append({"id": "web", "label": "Web again"}),
            "option twice",
        )

    def test_an_owner_type_question_that_isnt_first(self):
        self.assertCaught(lambda f: f["questions"].append(f["questions"].pop(0)), "isn't the first question")

    def test_an_owner_type_question_that_can_be_skipped(self):
        self.assertCaught(lambda f: f["questions"][0].__setitem__("default", {"option": "individual"}), "no for")

    def test_an_unknown_owner_type(self):
        self.assertCaught(lambda f: self.q(f, "brand").__setitem__("for", ["creative"]), "isn't an owner type")

    def test_a_condition_on_a_later_question(self):
        self.assertCaught(
            lambda f: self.q(f, "app-repository").__setitem__("when", {"answered": "change-method"}),
            "isn't an earlier question",
        )

    def test_a_condition_on_an_option_not_offered(self):
        self.assertCaught(
            lambda f: self.q(f, "framework").__setitem__(
                "when", {"not": {"chose": {"question": "form-factors", "option": "watch"}}}
            ),
            "doesn't offer",
        )

    def test_a_count_on_a_single_choice(self):
        self.assertCaught(
            lambda f: self.q(f, "framework").__setitem__(
                "when", {"chose-at-least": {"question": "owner-type", "count": 2}}
            ),
            "can't have 2 chosen",
        )

    def test_a_compatibility_with_a_later_question(self):
        self.assertCaught(
            lambda f: self.q(f, "data-format")["answer"].__setitem__("compatible-with", ["framework"]),
            "isn't an earlier question",
        )

    def test_a_compatibility_with_free_text(self):
        def change(f):
            self.q(f, "change-method")["answer"] = {"kind": "adapter", "capability": "x", "compatible-with": ["brand"]}

        self.assertCaught(change, "neither an adapter nor a choice")

    def test_advice_on_a_single_choice(self):
        self.assertCaught(
            lambda f: f["questions"][0]["answer"].__setitem__("advise-one", {"adds": "x", "suggest": "y"}),
            "isn't a multiple choice",
        )

    def test_advice_short_for_an_unknown_owner_type(self):
        self.assertCaught(
            lambda f: self.q(f, "form-factors")["answer"]["advise-one"].__setitem__("short-for", ["creative"]),
            "isn't an owner type",
        )

    def test_a_default_that_isnt_an_option(self):
        self.assertCaught(lambda f: self.q(f, "form-factors").__setitem__("default", {"options": ["watch"]}), "some")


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

    def test_the_flows_validate(self):
        for name, flow in flows().items():
            with self.subTest(flow=name):
                self.validator.validate(flow)

    def test_bad_flows_are_refused(self):
        def q(flow, qid):
            return next(q for q in flow["questions"] if q["id"] == qid)

        for change in (
            lambda f: f.__setitem__("format", "interview/2"),
            lambda f: f.pop("owner-type"),
            lambda f: f.__setitem__("questions", []),
            lambda f: f.__setitem__("id", "Setup"),
            lambda f: q(f, "brand").__setitem__("ask", "two\nlines"),
            lambda f: q(f, "brand").pop("answer"),
            lambda f: q(f, "brand").__setitem__("for", []),
            # Technology is never a default: an adapter or workflow question can't default to a named one.
            lambda f: q(f, "data-format").__setitem__("default", {"option": "some-adapter"}),
            lambda f: q(f, "data-format").__setitem__("default", {"options": ["some-adapter"]}),
            lambda f: q(f, "change-method").__setitem__("default", {"option": "some-pattern"}),
            # Only adapter and workflow questions propose by traits.
            lambda f: q(f, "look-and-feel").__setitem__("default", {"propose": {"traits": ["free"]}}),
            lambda f: q(f, "form-factors").__setitem__("default", {"propose": {"traits": ["free"]}}),
            lambda f: q(f, "brand").__setitem__("default", {"ask-later": False}),
            lambda f: q(f, "brand").__setitem__("default", {"ask-later": True, "option": "x"}),
            lambda f: q(f, "brand").__setitem__("default", {"guess": True}),
            lambda f: q(f, "data-format").__setitem__("default", {"propose": {"traits": []}}),
            # Every answer kind has what it needs.
            lambda f: q(f, "form-factors")["answer"].pop("options"),
            lambda f: q(f, "form-factors")["answer"]["options"].__setitem__(slice(1, None), []),
            lambda f: q(f, "data-format")["answer"].pop("capability"),
            lambda f: q(f, "change-method")["answer"].pop("purpose"),
            lambda f: q(f, "brand")["answer"].__setitem__("kind", "number"),
            # A condition has exactly one form, and only the forms the contract names.
            lambda f: q(f, "brand").__setitem__("when", {}),
            lambda f: q(f, "brand").__setitem__("when", {"answered": "directory", "not": {"answered": "x"}}),
            lambda f: q(f, "brand").__setitem__("when", {"sometimes": True}),
            lambda f: q(f, "brand").__setitem__("when", {"chose-at-least": {"question": "form-factors", "count": 0}}),
            lambda f: q(f, "brand").__setitem__("when", {"all": []}),
            # Advice needs what to say.
            lambda f: q(f, "form-factors")["answer"]["advise-one"].pop("adds"),
            lambda f: q(f, "form-factors")["answer"]["advise-one"].__setitem__("short-for", []),
        ):
            flow = copy.deepcopy(load(SETUP))
            change(flow)
            with self.subTest(flow=flow):
                self.assertFalse(self.validator.is_valid(flow))


if __name__ == "__main__":
    unittest.main()
