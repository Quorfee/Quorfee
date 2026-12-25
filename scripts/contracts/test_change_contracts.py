# SPDX-FileCopyrightText: 2026 David Billingham (Quorfee)
#
# SPDX-License-Identifier: MPL-2.0

"""Tests for the Change, decision, decision log and app memory contracts: contracts/change/, contracts/decision/
and contracts/memory/ (M2-06.T1).

Checks that each schema is a well-formed JSON Schema document, that the worked examples meet the schemas and
the rules the schemas can't express, and that those rules, as written here, catch what they are meant to catch:
above all that the example log's hash chain shows an edited entry and a deleted entry, both at once (the shape
of M2-06.V2). If the `jsonschema` package is installed, the examples are also validated against the schemas,
and the schemas are shown to refuse bad documents. Without it those tests are skipped, except where
QUORFEE_REQUIRE_JSONSCHEMA=1, as in CI, which installs a pinned jsonschema so they always run there.

The checks here are a test of the contracts and their examples, not Quorfee's implementation of the rules,
which is M2-06.T2's.

M2-09.T1 added `decision-log/2`, the `purged` step, `salt` and the purge fields of a Change; the purge example under
contracts/decision/examples/purge/ is checked as a repository of its own.

Run: python -m unittest scripts/contracts/test_change_contracts.py
"""

from __future__ import annotations

import copy
import hashlib
import json
import os
import re
import shutil
import tempfile
import unittest
from pathlib import Path

ROOT = Path(__file__).resolve().parents[2]
CHANGE = ROOT / "contracts" / "change"
DECISION = ROOT / "contracts" / "decision"
MEMORY = ROOT / "contracts" / "memory"
LOG = DECISION / "examples" / "log.jsonl"
PURGE = DECISION / "examples" / "purge"
PURGED_SENTENCE = "The office at the old site closes in March."
NEXT = {
    "change": {None: {"proposed"}, "proposed": {"approved", "rejected", "withdrawn"}},
    "decision": {None: {"proposed"}, "proposed": {"accepted", "rejected"}, "accepted": {"superseded"}},
}
NUMBERED = re.compile(r"^([0-9]{4,})-[a-z](?:[a-z0-9]|-(?=[a-z0-9]))*$")


def load(path: Path):
    return json.loads(path.read_text(encoding="utf-8"))


def front_matter(path: Path) -> dict:
    """The front matter of an example: `key: value` lines, each value plain, double-quoted or a bracketed list of
    double-quoted strings, the forms the examples use."""
    lines = path.read_text(encoding="utf-8").split("\n")
    assert lines[0] == "---", f"{path.name}: no front matter"
    fields = {}
    for line in lines[1 : lines.index("---", 1)]:
        key, value = line.split(": ", 1)
        fields[key] = json.loads(value) if value[:1] in '"[' else value
    return fields


def examples(folder: Path) -> dict[str, dict]:
    return {p.stem: front_matter(p) for p in sorted((folder / "examples").glob("*.md"))}


def canonical(entry: dict) -> str:
    """RFC 8785 canonical JSON for a log entry. Its values are only strings, whole numbers and null, and its keys
    plain ASCII, so sorted keys, no spaces and JSON's own string escapes are the whole of the canonical form."""
    return json.dumps(entry, sort_keys=True, separators=(",", ":"), ensure_ascii=False)


def sha256(data: bytes) -> str:
    return hashlib.sha256(data).hexdigest()


def record_hash(path: Path) -> str:
    return sha256(path.read_bytes().replace(b"\r\n", b"\n"))


def numbered_problems(docs: dict[str, dict], kind: str) -> list[str]:
    """Rules 1 and 2 of the change and decision contracts: the file is named <id>-<slug>.md, and ids are unique."""
    problems = []
    seen = {}
    for name, doc in docs.items():
        match = NUMBERED.match(name)
        if not match or match.group(1) != doc["id"]:
            problems.append(f"{kind} {name}: the file isn't named <id>-<slug>.md for id {doc['id']}")
        if doc["id"] in seen:
            problems.append(f"{kind} {name}: id {doc['id']} is also {seen[doc['id']]}'s")
        seen[doc["id"]] = name
    return problems


def supersession_problems(docs: dict[str, dict], kind: str) -> list[str]:
    """Each superseded-by names a record that exists and says it supersedes this one (for decisions, in its
    `supersedes` list; for memory, by being current). Each `supersedes` entry names a record marked superseded by
    this one."""
    problems = []
    by_id = {doc["id"]: doc for doc in docs.values()}
    for doc in docs.values():
        later_id = doc.get("superseded-by")
        if later_id is not None:
            later = by_id.get(later_id)
            if later is None:
                problems.append(f"{kind} {doc['id']}: superseded by {later_id}, which doesn't exist")
            elif "supersedes" in later or kind == "decision":
                if doc["id"] not in later.get("supersedes", []):
                    problems.append(f"{kind} {doc['id']}: {later_id} doesn't say it supersedes it")
        for earlier_id in doc.get("supersedes", []):
            earlier = by_id.get(earlier_id)
            if earlier is None or earlier.get("superseded-by") != doc["id"]:
                problems.append(f"{kind} {doc['id']}: {earlier_id} isn't marked superseded by it")
    return problems


def log_problems(lines: list[str], root: Path, records: dict[str, dict] | None = None) -> list[str]:
    """The rules of the decision-log contract that a schema can't express, for the lines of one log file.

    `records` maps each record's path to its front matter, for every Change and decision record the log should
    cover. Left out, only the chain is checked."""
    problems = []
    expected_seq = 1
    previous_line = None
    previous_time = None
    last = {}
    for number, line in enumerate(lines, start=1):
        try:
            entry = json.loads(line)
        except ValueError:
            problems.append(f"line {number}: not JSON")
            previous_line = line
            continue
        if canonical(entry) != line:
            problems.append(f"line {number}: not in canonical form")
        seq = entry.get("seq")
        gap = isinstance(seq, int) and seq > expected_seq
        if gap:
            missing = f"entry {expected_seq}" if seq == expected_seq + 1 else f"entries {expected_seq} to {seq - 1}"
            problems.append(f"line {number}: {missing} missing (deleted)")
        elif seq != expected_seq:
            problems.append(f"line {number}: seq is {seq}, expected {expected_seq}")
        if previous_line is None:
            if entry.get("previous") is not None:
                problems.append(f"line {number}: the first entry has a previous hash")
        elif entry.get("previous") != sha256(previous_line.encode("utf-8")) and not gap:
            problems.append(f"line {number}: entry {expected_seq - 1}, the line before, was changed")
        if isinstance(seq, int):
            expected_seq = max(seq, expected_seq) + 1
        previous_line = line
        before = last.get(entry.get("path"))
        allowed = NEXT[entry.get("record")].get(before["event"] if before else None, set())
        if entry.get("event") not in allowed:
            was = before["event"] if before else "nothing"
            problems.append(f"line {number}: {entry.get('event')} can't follow {was} for {entry.get('path')}")
        if previous_time is not None and str(entry.get("time")) < previous_time:
            problems.append(f"line {number}: time goes backwards")
        previous_time = str(entry.get("time"))
        last[entry.get("path")] = entry
    if records is not None:
        for path, doc in records.items():
            entry = last.get(path)
            if entry is None:
                problems.append(f"{path}: not in the log")
                continue
            if entry["event"] != doc["status"]:
                problems.append(f"{path}: the log's last step says {entry['event']}, the record says {doc['status']}")
            if entry["sha256"] != record_hash(root / path):
                problems.append(f"{path}: changed after its last step in the log")
        for path in last:
            if path not in records:
                problems.append(f"{path}: in the log, but there is no such record")
    return problems


def record_file(root: Path, entry: dict) -> Path | None:
    """The record a decision-log/2 entry names: the one file <id>-<slug>.md in changes/ or decisions/ beside the
    log's folder, `root` being the folder that holds both."""
    folder = root / ("changes" if entry.get("record") == "change" else "decisions")
    found = [p for p in sorted(folder.glob(f"{entry.get('id')}-*.md")) if NUMBERED.match(p.stem)]
    return found[0] if len(found) == 1 else None


def log2_problems(lines: list[str], root: Path, check_records: bool = True) -> list[str]:
    """The rules of the decision-log contract that a schema can't express, for a log that may start in
    decision-log/1 and carries on in decision-log/2 (M2-09.T1): the chain, the status order with `purged` steps,
    rule 4 read from the last entry that isn't `purged`, and rule 10. Records are found by kind and id under `root`.
    """
    problems = []
    previous_line = None
    previous_time = None
    seen_v2 = False
    last = {}  # (record, id) -> last entry
    status = {}  # (record, id) -> last event that isn't purged
    approved_at = {}  # Change id -> the time of its approval
    applied = set()  # purge Changes whose purged entries have started
    previous_entry = None
    for number, line in enumerate(lines, start=1):
        entry = json.loads(line)
        if canonical(entry) != line:
            problems.append(f"line {number}: not in canonical form")
        if entry.get("seq") != number:
            problems.append(f"line {number}: seq is {entry.get('seq')}, expected {number}")
        expected_previous = None if previous_line is None else sha256(previous_line.encode("utf-8"))
        if entry.get("previous") != expected_previous:
            problems.append(f"line {number}: entry {number - 1}, the line before, was changed")
        previous_line = line
        if entry.get("format") == "decision-log/2":
            seen_v2 = True
        elif seen_v2:
            problems.append(f"line {number}: a decision-log/1 entry after a decision-log/2 one")
        key = (entry.get("record"), entry.get("id"))
        before = status.get(key)
        if entry.get("event") == "purged":
            if before is None:
                problems.append(f"line {number}: purged before {key[0]} {key[1]} was proposed")
            purge = entry.get("change")
            same_run = (
                previous_entry is not None
                and previous_entry.get("event") == "purged"
                and previous_entry.get("change") == purge
                and previous_entry.get("time") == entry.get("time")
            )
            if purge not in approved_at:
                problems.append(f"line {number}: purged by Change {purge}, which isn't approved")
            elif purge in applied and not same_run:
                problems.append(f"line {number}: Change {purge} applied a second time")
            applied.add(purge)
        else:
            allowed = NEXT[entry.get("record")].get(before, set())
            if entry.get("event") not in allowed:
                problems.append(
                    f"line {number}: {entry.get('event')} can't follow {before or 'nothing'} for {key[0]} {key[1]}"
                )
            status[key] = entry.get("event")
            if key[0] == "change" and entry.get("event") == "approved":
                approved_at[key[1]] = entry.get("time")
        if previous_time is not None and str(entry.get("time")) < previous_time:
            problems.append(f"line {number}: time goes backwards")
        previous_time = str(entry.get("time"))
        last[key] = entry
        previous_entry = entry
    if check_records:
        for key, entry in last.items():
            path = record_file(root, entry)
            if path is None:
                problems.append(f"{key[0]} {key[1]}: in the log, but there is no such record")
                continue
            doc = front_matter(path)
            if status[key] != doc["status"]:
                problems.append(f"{key[0]} {key[1]}: the log says {status[key]}, the record says {doc['status']}")
            if entry["sha256"] != record_hash(path):
                problems.append(f"{key[0]} {key[1]}: changed after its last step in the log")
        for folder, kind in ((root / "changes", "change"), (root / "decisions", "decision")):
            for path in sorted(folder.glob("*.md")):
                if (kind, front_matter(path)["id"]) not in last:
                    problems.append(f"{kind} {front_matter(path)['id']}: not in the log")
    return problems


def purge_lines() -> list[str]:
    text = (PURGE / "decisions" / "log.jsonl").read_text(encoding="utf-8")
    assert text.endswith("\n") and "\r" not in text, "the log is LF-ended lines"
    return text[:-1].split("\n")


def words(text: str) -> list[str]:
    return re.findall(r"[a-z0-9]+", text.lower())


def holds_a_run_of(text: str, purged: str, run: int = 3) -> bool:
    """Purge rule 1 of the change contract: any run of three or more of the purged words in a row, ignoring case,
    spacing and punctuation."""
    held = " " + " ".join(words(text)) + " "
    purged_words = words(purged)
    return any(" " + " ".join(purged_words[i : i + run]) + " " in held for i in range(len(purged_words) - run + 1))


def example_records() -> dict[str, dict]:
    records = {}
    for folder in (CHANGE, DECISION):
        for path in sorted((folder / "examples").glob("*.md")):
            records[path.relative_to(ROOT).as_posix()] = front_matter(path)
    return records


def log_lines() -> list[str]:
    text = LOG.read_text(encoding="utf-8")
    assert text.endswith("\n") and "\r" not in text, "the log is LF-ended lines"
    return text[:-1].split("\n")


class SchemaShape(unittest.TestCase):
    def test_each_schema_is_a_draft_2020_12_contract_with_its_own_id(self):
        for folder, file, kind in [
            (CHANGE, "change.schema.json", "change"),
            (DECISION, "decision.schema.json", "decision"),
            (DECISION / "v1", "decision-log.schema.json", "decision-log"),
            (MEMORY, "memory.schema.json", "memory"),
        ]:
            schema = load(folder / file)
            self.assertEqual(schema["$schema"], "https://json-schema.org/draft/2020-12/schema", file)
            self.assertEqual(schema["$id"], f"urn:quorfee:contract:{kind}/1", file)
            self.assertEqual(schema["properties"]["format"]["const"], f"{kind}/1", file)
        schema = load(DECISION / "decision-log.schema.json")
        self.assertEqual(schema["$id"], "urn:quorfee:contract:decision-log/2")
        self.assertEqual(schema["properties"]["format"]["const"], "decision-log/2")

    def test_decision_log_2_keeps_every_field_of_1_but_path_and_adds_only_change(self):
        one = set(load(DECISION / "v1" / "decision-log.schema.json")["properties"])
        two = set(load(DECISION / "decision-log.schema.json")["properties"])
        self.assertEqual(two, (one - {"path"}) | {"change"})

    def test_every_field_is_described(self):
        for path in [*CHANGE.glob("*.schema.json"), *DECISION.rglob("*.schema.json"), *MEMORY.glob("*.schema.json")]:
            for name, field in load(path)["properties"].items():
                self.assertTrue(field.get("description"), f"{path.name}: {name} has no description")


class ExampleRules(unittest.TestCase):
    def test_the_change_and_decision_examples_keep_the_rules(self):
        self.assertEqual(numbered_problems(examples(CHANGE), "change"), [])
        self.assertEqual(numbered_problems(examples(DECISION), "decision"), [])
        self.assertEqual(supersession_problems(examples(DECISION), "decision"), [])

    def test_the_memory_examples_keep_the_rules(self):
        docs = examples(MEMORY)
        for name, doc in docs.items():
            self.assertEqual(name, doc["id"], "a memory decision is named <id>.md")
        self.assertEqual(supersession_problems(docs, "memory"), [])

    def test_a_decision_names_only_changes_that_exist(self):
        changes = {doc["id"] for doc in examples(CHANGE).values()}
        for doc in examples(DECISION).values():
            if "change" in doc:
                self.assertIn(doc["change"], changes)

    def test_the_rules_catch_a_misnamed_file_and_a_broken_supersession(self):
        docs = copy.deepcopy(examples(DECISION))
        docs["0003-misnamed"] = dict(docs.pop("0002-plain-text-records-by-year"))
        docs["0003-misnamed"]["supersedes"] = []
        self.assertTrue(any("isn't named" in p for p in numbered_problems(docs, "decision")))
        self.assertTrue(any("doesn't say it supersedes" in p for p in supersession_problems(docs, "decision")))


class TheLog(unittest.TestCase):
    def test_the_example_log_is_whole_and_matches_every_record(self):
        self.assertEqual(log_problems(log_lines(), ROOT, example_records()), [])

    def test_an_edited_entry_and_a_deleted_entry_are_both_reported(self):
        lines = log_lines()
        edited = json.loads(lines[1])
        edited["by"] = "Someone Else"
        lines[1] = canonical(edited)
        del lines[4]
        problems = log_problems(lines, ROOT)
        self.assertIn("line 3: entry 2, the line before, was changed", problems)
        self.assertIn("line 5: entry 5 missing (deleted)", problems)
        self.assertEqual(len(problems), 2, problems)

    def test_an_edit_that_keeps_the_hash_of_the_next_line_is_impossible_without_editing_every_line_after(self):
        lines = log_lines()
        edited = json.loads(lines[0])
        edited["time"] = "2026-09-27T10:12:00Z"
        lines[0] = canonical(edited)
        following = json.loads(lines[1])
        following["previous"] = sha256(lines[0].encode("utf-8"))
        lines[1] = canonical(following)
        self.assertEqual(log_problems(lines, ROOT), ["line 3: entry 2, the line before, was changed"])

    def test_a_record_edited_after_its_last_step_is_reported(self):
        records = example_records()
        path = "contracts/change/examples/0002-weekly-publishing.md"
        with tempfile.TemporaryDirectory() as folder:
            copy_root = Path(folder)
            for record in records:
                (copy_root / record).parent.mkdir(parents=True, exist_ok=True)
                shutil.copyfile(ROOT / record, copy_root / record)
            edited = (ROOT / path).read_bytes().replace(b"status: proposed", b"status: approved")
            (copy_root / path).write_bytes(edited)
            problems = log_problems(log_lines(), copy_root, {**records, path: {**records[path], "status": "approved"}})
        self.assertIn(f"{path}: the log's last step says proposed, the record says approved", problems)
        self.assertIn(f"{path}: changed after its last step in the log", problems)

    def test_a_step_out_of_order_and_a_time_going_backwards_are_reported(self):
        lines = log_lines()
        step = json.loads(lines[-1])
        step.update(seq=9, event="withdrawn", time="2026-11-19T00:00:00Z", previous=sha256(lines[-1].encode("utf-8")))
        problems = log_problems([*lines, canonical(step)], ROOT)
        self.assertEqual(problems, ["line 9: time goes backwards"])
        step.update(event="proposed")
        problems = log_problems([*lines, canonical(step)], ROOT)
        self.assertIn(f"line 9: proposed can't follow proposed for {step['path']}", problems)

    def test_a_record_missing_from_the_log_is_reported(self):
        lines = log_lines()[:-1]
        self.assertIn(
            "contracts/change/examples/0002-weekly-publishing.md: not in the log",
            log_problems(lines, ROOT, example_records()),
        )

    def test_crlf_line_endings_do_not_change_a_record_hash(self):
        path = ROOT / "contracts/change/examples/0001-add-a-review-rule.md"
        lf = path.read_bytes()
        self.assertEqual(sha256(lf.replace(b"\n", b"\r\n").replace(b"\r\n", b"\n")), record_hash(path))


class ThePurgeExample(unittest.TestCase):
    """The purge example: a repository in decision-log/2 where an approved Change had a sentence purged (M2-09.T1)."""

    def test_its_log_is_whole_and_matches_every_record(self):
        self.assertEqual(log2_problems(purge_lines(), PURGE), [])

    def test_no_record_holds_any_of_the_purged_sentence(self):
        for path in sorted((PURGE / "changes").glob("*.md")):
            self.assertFalse(holds_a_run_of(path.read_text(encoding="utf-8"), PURGED_SENTENCE), path.name)
        log = (PURGE / "decisions" / "log.jsonl").read_text(encoding="utf-8")
        self.assertFalse(holds_a_run_of(log, PURGED_SENTENCE))

    def test_the_three_word_rule_catches_a_run_and_spares_a_shared_word(self):
        self.assertTrue(holds_a_run_of("It said: the OLD   site, closes soon.", PURGED_SENTENCE))
        self.assertFalse(holds_a_run_of("An office at another site.", PURGED_SENTENCE))

    def test_each_record_has_a_salt_and_the_purge_says_what_kind_it_was(self):
        changes = {p.stem: front_matter(p) for p in sorted((PURGE / "changes").glob("*.md"))}
        for name, doc in changes.items():
            self.assertRegex(doc.get("salt", ""), r"^[0-9a-f]{32}$", name)
        purge = changes["0002-purge-information-revealed-by-accident"]
        self.assertEqual(purge["purge"], "confidential")
        self.assertIn("changes/0001-plan-next-years-office-moves.md", purge["affects"])

    def test_a_purged_step_can_follow_a_final_status_and_changes_none(self):
        lines = purge_lines()
        self.assertEqual(json.loads(lines[1])["event"], "approved")
        self.assertEqual(json.loads(lines[-2])["event"], "purged")
        step = json.loads(lines[-2])
        step.update(seq=7, event="withdrawn", previous=sha256(lines[-1].encode("utf-8")))
        step.pop("change")
        self.assertIn(
            "line 7: withdrawn can't follow approved for change 0001",
            log2_problems([*lines, canonical(step)], PURGE, False),
        )

    def test_a_purge_not_approved_or_applied_twice_is_reported(self):
        lines = purge_lines()
        unapproved = json.loads(lines[-2])
        unapproved.update(change="0003")
        self.assertIn(
            "line 5: purged by Change 0003, which isn't approved",
            log2_problems([*lines[:-2], canonical(unapproved)], PURGE, False),
        )
        again = json.loads(lines[-2])
        again.update(seq=7, time="2026-11-21T09:00:00Z", previous=sha256(lines[-1].encode("utf-8")))
        self.assertIn(
            "line 7: Change 0002 applied a second time", log2_problems([*lines, canonical(again)], PURGE, False)
        )

    def test_the_purge_s_own_change_is_marked_applied_in_the_same_step(self):
        last, own = (json.loads(line) for line in purge_lines()[-2:])
        self.assertEqual((own["id"], own["event"], own["change"]), ("0002", "purged", "0002"))
        self.assertEqual(own["time"], last["time"])

    def test_a_record_renamed_by_a_purge_is_still_found_and_an_edit_is_still_shown(self):
        with tempfile.TemporaryDirectory() as folder:
            root = Path(folder)
            shutil.copytree(PURGE, root, dirs_exist_ok=True)
            old = root / "changes" / "0001-plan-next-years-office-moves.md"
            old.rename(root / "changes" / "0001-plan-office-moves.md")
            self.assertEqual(log2_problems(purge_lines(), root), [])
            renamed = root / "changes" / "0001-plan-office-moves.md"
            renamed.write_bytes(renamed.read_bytes().replace(b"[purged]", b"something else"))
            self.assertIn("change 0001: changed after its last step in the log", log2_problems(purge_lines(), root))

    def test_a_log_carries_on_from_decision_log_1_but_never_goes_back(self):
        first = json.loads(log_lines()[0])
        rest = []
        for entry in (json.loads(line) for line in purge_lines()):
            entry["seq"] += 1
            rest.append(entry)
        chain = [canonical(first)]
        for entry in rest:
            entry["previous"] = sha256(chain[-1].encode("utf-8"))
            chain.append(canonical(entry))
        self.assertEqual(log2_problems(chain, PURGE, False), [])
        back = dict(first, seq=8, time="2026-11-21T00:00:00Z", previous=sha256(chain[-1].encode("utf-8")))
        self.assertIn(
            "line 8: a decision-log/1 entry after a decision-log/2 one",
            log2_problems([*chain, canonical(back)], PURGE, False),
        )


try:
    import jsonschema
except ImportError:  # pragma: no cover - depends on the environment
    jsonschema = None


@unittest.skipIf(jsonschema is None and os.environ.get("QUORFEE_REQUIRE_JSONSCHEMA") != "1", "jsonschema not installed")
class AgainstTheSchemas(unittest.TestCase):
    def validator(self, folder: Path, file: str):
        if jsonschema is None:
            self.fail("QUORFEE_REQUIRE_JSONSCHEMA=1, but jsonschema isn't installed")
        schema = load(folder / file)
        jsonschema.Draft202012Validator.check_schema(schema)
        return jsonschema.Draft202012Validator(schema)

    def assert_refused(self, validator, doc, why):
        self.assertFalse(validator.is_valid(doc), why)

    def test_the_examples_meet_the_schemas(self):
        for folder, file in [
            (CHANGE, "change.schema.json"),
            (DECISION, "decision.schema.json"),
            (MEMORY, "memory.schema.json"),
        ]:
            validator = self.validator(folder, file)
            for name, doc in examples(folder).items():
                self.assertEqual(list(validator.iter_errors(doc)), [], name)
        log = self.validator(DECISION / "v1", "decision-log.schema.json")
        for line in log_lines():
            self.assertEqual(list(log.iter_errors(json.loads(line))), [], line)

    def test_the_change_schema_refuses_bad_records(self):
        validator = self.validator(CHANGE, "change.schema.json")
        approved = examples(CHANGE)["0001-add-a-review-rule"]
        proposed = examples(CHANGE)["0002-weekly-publishing"]
        self.assert_refused(validator, {k: v for k, v in approved.items() if k != "decided-by"}, "approved, no decider")
        self.assert_refused(
            validator, {**proposed, "decided-by": "Someone", "decided-on": "2026-11-21"}, "proposed, decided"
        )
        self.assert_refused(validator, {**proposed, "status": "applied"}, "unknown status")
        self.assert_refused(validator, {**proposed, "id": "2"}, "id under four digits")
        self.assert_refused(validator, {**proposed, "affects": ["../outside.md"]}, "path leaves the repository")
        self.assert_refused(validator, {**proposed, "affects": []}, "affects nothing")
        self.assert_refused(validator, {**proposed, "gate": "Example Owner"}, "gate isn't a responsibility id")

    def test_the_decision_schema_refuses_bad_records(self):
        validator = self.validator(DECISION, "decision.schema.json")
        superseded = examples(DECISION)["0001-plain-text-records"]
        accepted = examples(DECISION)["0002-plain-text-records-by-year"]
        self.assert_refused(validator, {k: v for k, v in superseded.items() if k != "superseded-by"}, "no successor")
        self.assert_refused(validator, {**accepted, "superseded-by": "0003"}, "accepted, yet superseded")
        self.assert_refused(validator, {k: v for k, v in accepted.items() if k != "decided-on"}, "accepted, no date")
        self.assert_refused(validator, {**accepted, "status": "proposed"}, "proposed, yet decided")

    def test_the_log_schema_refuses_bad_entries(self):
        validator = self.validator(DECISION / "v1", "decision-log.schema.json")
        first, second = (json.loads(line) for line in log_lines()[:2])
        self.assert_refused(validator, {**first, "previous": second["previous"]}, "first entry with a previous hash")
        self.assert_refused(validator, {**second, "previous": None}, "later entry with no previous hash")
        self.assert_refused(validator, {**first, "record": "change", "event": "accepted"}, "a Change is approved")
        self.assert_refused(validator, {**first, "event": "approved"}, "a decision is accepted")
        self.assert_refused(validator, {**first, "time": "2026-09-28 10:12"}, "time not in UTC form")
        self.assert_refused(validator, {**first, "sha256": "ABC"}, "not a hash")
        self.assert_refused(validator, {**first, "note": "extra"}, "unknown field")

    def test_the_purge_example_meets_the_schemas(self):
        change = self.validator(CHANGE, "change.schema.json")
        for path in sorted((PURGE / "changes").glob("*.md")):
            self.assertEqual(list(change.iter_errors(front_matter(path))), [], path.name)
        log = self.validator(DECISION, "decision-log.schema.json")
        for line in purge_lines():
            self.assertEqual(list(log.iter_errors(json.loads(line))), [], line)

    def test_the_purge_fields_and_salt_are_refused_when_wrong(self):
        change = self.validator(CHANGE, "change.schema.json")
        purge = front_matter(PURGE / "changes" / "0002-purge-information-revealed-by-accident.md")
        self.assert_refused(change, {k: v for k, v in purge.items() if k != "purge-described"}, "kind, no words")
        self.assert_refused(change, {k: v for k, v in purge.items() if k != "purge"}, "words, no kind")
        self.assert_refused(change, {**purge, "purge": "secret"}, "unknown kind")
        self.assert_refused(change, {**purge, "salt": "ABC"}, "salt not 32 hexadecimal characters")
        decision = self.validator(DECISION, "decision.schema.json")
        accepted = examples(DECISION)["0002-plain-text-records-by-year"]
        decision.validate({**accepted, "salt": "0" * 32})
        self.assert_refused(decision, {**accepted, "salt": "0" * 31}, "short salt")

    def test_the_log_2_schema_refuses_bad_entries(self):
        validator = self.validator(DECISION, "decision-log.schema.json")
        lines = [json.loads(line) for line in purge_lines()]
        approved, purged = lines[3], lines[4]
        self.assert_refused(validator, {**approved, "path": "changes/0002-x.md"}, "a path")
        self.assert_refused(validator, {k: v for k, v in purged.items() if k != "change"}, "purged, no Change")
        self.assert_refused(validator, {**approved, "change": "0002"}, "a Change on a step that isn't purged")
        self.assert_refused(validator, {**approved, "format": "decision-log/1"}, "the old format")
        self.assert_refused(validator, {**purged, "record": "decision", "event": "approved"}, "a decision is accepted")
        validator.validate({**purged, "record": "decision"})

    def test_the_memory_schema_refuses_bad_decisions(self):
        validator = self.validator(MEMORY, "memory.schema.json")
        current = examples(MEMORY)["order-list-newest-first"]
        self.assert_refused(validator, {**current, "status": "superseded"}, "superseded, no successor")
        self.assert_refused(validator, {**current, "superseded-by": "x"}, "current, yet superseded")
        self.assert_refused(validator, {**current, "about": []}, "about nothing")
        self.assert_refused(validator, {**current, "id": "Order-List"}, "id not kebab case")


if __name__ == "__main__":
    unittest.main()
