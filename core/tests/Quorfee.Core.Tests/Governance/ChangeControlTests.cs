// SPDX-FileCopyrightText: 2026 David Billingham (Quorfee)
//
// SPDX-License-Identifier: MPL-2.0

using System.Text;
using Quorfee.Core.Governance;
using Quorfee.Core.Suites;
using Quorfee.Core.Tests.Bundles;

namespace Quorfee.Core.Tests.Governance;

/// <summary>Change records and the decision log (contracts/change, contracts/decision; M2-06.R1, R2).</summary>
public sealed class ChangeControlTests : IDisposable
{
    public const string Gate = "approve-example-change";

    private readonly Scratch scratch = new();
    private readonly string root;
    private DateTimeOffset now = new(2026, 11, 2, 9, 5, 0, TimeSpan.Zero);

    public ChangeControlTests()
    {
        root = scratch.Make("suite");
        WriteGate(root);
    }

    public void Dispose() => scratch.Dispose();

    /// <summary>Gives a repository a responsibility its Changes can name as their gate.</summary>
    internal static void WriteGate(string repository, string id = Gate, bool retired = false)
    {
        Directory.CreateDirectory(Path.Combine(repository, "responsibilities"));
        File.WriteAllText(
            Path.Combine(repository, "responsibilities", $"{id}.md"),
            $"---\nformat: responsibility/1\nid: \"{id}\"\nname: \"Approve an example change\"\n{(retired ? "retired: true\n" : "")}---\n\nDecides example Changes.\n");
    }

    private ChangeControl Control() => new(root, () => now);

    private ChangeResult Propose(string title = "Turn on the review rule", params string[] affects) =>
        Control().Propose(new ChangeRequest(title, "Mistakes went out that a reviewer would have caught.", affects.Length == 0 ? ["rules/review.md"] : affects, Gate, "Example Owner"));

    private string LogText => File.ReadAllText(Path.Combine(root, "decisions", "log.jsonl"));

    private string[] LogLines => LogText.Split('\n', StringSplitOptions.RemoveEmptyEntries);

    private void WriteLog(IEnumerable<string> lines) =>
        File.WriteAllText(Path.Combine(root, "decisions", "log.jsonl"), string.Concat(lines.Select(l => l + "\n")), new UTF8Encoding(false));

    private static string Codes(IEnumerable<SuiteProblem> problems) => string.Join(" ", problems.Select(p => p.Code));

    [Fact]
    public void The_contract_s_worked_example_log_verifies_against_its_records()
    {
        var examples = Path.Combine(AppContext.BaseDirectory, "ContractRepository");
        (string, string)[] records =
        [
            ("change", "contracts/change/examples/0001-add-a-review-rule.md"),
            ("change", "contracts/change/examples/0002-weekly-publishing.md"),
            ("decision", "contracts/decision/examples/0001-plain-text-records.md"),
            ("decision", "contracts/decision/examples/0002-plain-text-records-by-year.md"),
        ];

        var report = DecisionLog.Verify(examples, "contracts/decision/examples/log.jsonl", records);

        Assert.Empty(report.Problems);
        Assert.Equal(8, report.Entries.Count);
        foreach (var line in File.ReadAllLines(Path.Combine(examples, "contracts", "decision", "examples", "log.jsonl")).Zip(report.Entries))
        {
            Assert.Equal(line.First, DecisionLog.Line(line.Second));
        }
    }

    [Fact]
    public void The_contract_s_purge_example_verifies_in_decision_log_2_and_a_purge_misapplied_is_shown()
    {
        var example = Path.Combine(AppContext.BaseDirectory, "PurgeExample");
        (string, string)[] records =
        [
            ("change", "changes/0001-plan-next-years-office-moves.md"),
            ("change", "changes/0002-purge-information-revealed-by-accident.md"),
        ];
        var report = DecisionLog.Verify(example, GovernanceContract.LogPath, records);
        Assert.Empty(report.Problems);
        Assert.Equal(["0001", "0002"], report.Entries.Where(e => e.Event == GovernanceContract.Purged).Select(e => e.Id));
        Assert.True(ChangeControl.Applied(report, "0002"));
        var lines = File.ReadAllLines(Path.Combine(example, "decisions", "log.jsonl"));
        foreach (var (line, entry) in lines.Zip(report.Entries))
        {
            Assert.Equal(line, DecisionLog.Line(entry));
        }

        // The same purge applied again, a day later, and a purge naming a Change that isn't approved.
        var copy = scratch.Make("purge");
        foreach (var file in Directory.EnumerateFiles(example, "*", SearchOption.AllDirectories))
        {
            var target = Path.Combine(copy, Path.GetRelativePath(example, file));
            Directory.CreateDirectory(Path.GetDirectoryName(target)!);
            File.Copy(file, target);
        }

        var last = report.Entries[^1];
        var again = last with { Seq = last.Seq + 1, Time = "2026-11-21T09:00:00Z", Previous = Convert.ToHexStringLower(System.Security.Cryptography.SHA256.HashData(System.Text.Encoding.UTF8.GetBytes(lines[^1]))) };
        File.AppendAllText(Path.Combine(copy, "decisions", "log.jsonl"), DecisionLog.Line(again) + "\n");
        Assert.Contains("log-purge-applied-twice", Codes(DecisionLog.Verify(copy, GovernanceContract.LogPath, records).Problems), StringComparison.Ordinal);

        var unapproved = report.Entries[^2] with { Change = "0003" };
        File.WriteAllText(Path.Combine(copy, "decisions", "log.jsonl"), string.Join('\n', [.. lines[..^2], DecisionLog.Line(unapproved)]) + "\n");
        Assert.Contains("log-purge-not-approved", Codes(DecisionLog.Verify(copy, GovernanceContract.LogPath, records).Problems), StringComparison.Ordinal);
    }

    [Fact]
    public void Proposing_writes_the_record_and_its_first_log_entry()
    {
        var result = Propose("Turn on the review rule", "rules/review.md", "profile.md");

        Assert.Equal(SuiteOutcome.Done, result.Outcome);
        Assert.Equal("0001", result.Change!.Id);
        Assert.Equal("changes/0001-turn-on-the-review-rule.md", result.Change.Path);
        var text = File.ReadAllText(Path.Combine(root, "changes", "0001-turn-on-the-review-rule.md"));
        Assert.StartsWith("---\nformat: change/1\nid: \"0001\"\ntitle: \"Turn on the review rule\"\n", text, StringComparison.Ordinal);
        Assert.Contains("status: proposed\nrequested-by: \"Example Owner\"\nrequested-on: \"2026-11-02\"\ngate: \"approve-example-change\"\naffects: [\"rules/review.md\", \"profile.md\"]\nsalt: \"", text, StringComparison.Ordinal);
        Assert.Matches("\nsalt: \"[0-9a-f]{32}\"\n---\n", text);
        Assert.Equal(
            "{\"by\":\"Example Owner\",\"event\":\"proposed\",\"format\":\"decision-log/2\",\"id\":\"0001\",\"previous\":null,\"record\":\"change\",\"seq\":1,"
            + $"\"sha256\":\"{DecisionLog.HashRecord(Encoding.UTF8.GetBytes(text))}\",\"time\":\"2026-11-02T09:05:00Z\"}}\n",
            LogText);
        Assert.Empty(Control().Verify().Problems);
    }

    [Fact]
    public void A_profile_change_and_a_rule_change_are_each_recorded_and_queryable()
    {
        Propose("Turn on the review rule", "rules/review.md");
        now = now.AddMinutes(5);
        Propose("Publish weekly", "profile.md");
        now = now.AddDays(1);
        var approved = Control().Decide("0001", "approved", "Example Owner");
        var rejected = Control().Decide("0002", "rejected", "Example Owner");

        Assert.Equal(SuiteOutcome.Done, approved.Outcome);
        Assert.Equal(("approved", "Example Owner", "2026-11-03"), (approved.Change!.Status, approved.Change.DecidedBy, approved.Change.DecidedOn));
        Assert.Contains(approved.Notices, n => n.Contains("applies it: change rules/review.md", StringComparison.Ordinal));
        Assert.Equal("rejected", rejected.Change!.Status);
        var text = File.ReadAllText(Path.Combine(root, approved.Change.Path));
        Assert.Contains("status: approved\nrequested-by: \"Example Owner\"\nrequested-on: \"2026-11-02\"\ndecided-by: \"Example Owner\"\ndecided-on: \"2026-11-03\"\ngate:", text, StringComparison.Ordinal);

        var query = Control().Query();
        Assert.Equal(SuiteOutcome.Done, query.Outcome);
        Assert.Equal(["0001 proposed", "0002 proposed", "0001 approved", "0002 rejected"], query.Entries.Select(e => $"{e.Id} {e.Event}"));
        Assert.Equal("Publish weekly", query.Titles["changes/0002-publish-weekly.md"]);
        Assert.Equal(["proposed", "approved"], Control().Query("change", "0001").Entries.Select(e => e.Event));
        Assert.Empty(Control().Query("decision").Entries);
    }

    [Fact]
    public void Withdrawing_is_for_whoever_asked_and_a_decided_change_is_final()
    {
        Propose();

        Assert.Equal("not-requester", Codes(Control().Decide("0001", "withdrawn", "Someone Else").Problems));
        Assert.Equal(SuiteOutcome.Done, Control().Decide("0001", "withdrawn", "Example Owner").Outcome);
        var again = Control().Decide("0001", "approved", "Example Owner");
        Assert.Equal((SuiteOutcome.Refused, "change-final"), (again.Outcome, Codes(again.Problems)));
        Assert.Equal("no-such-change", Codes(Control().Decide("0009", "approved", "Example Owner").Problems));
        Assert.DoesNotContain("decided-by", File.ReadAllText(Path.Combine(root, "changes", "0001-turn-on-the-review-rule.md")), StringComparison.Ordinal);
        Assert.Empty(Control().Verify().Problems);
    }

    [Theory]
    [InlineData("", "a reason", "rules/a.md", Gate)]
    [InlineData("A title", "two\nlines", "rules/a.md", Gate)]
    [InlineData("A title", "a reason", "../outside.md", Gate)]
    [InlineData("A title", "a reason", "/rooted.md", Gate)]
    [InlineData("A title", "a reason", "rules/a.md", "Not An Id")]
    [InlineData("A title", "a reason", "rules/a.md", "approve-something-unknown")]
    public void A_change_that_doesn_t_meet_its_contract_is_refused_and_nothing_is_written(string title, string why, string affects, string gate)
    {
        var result = Control().Propose(new ChangeRequest(title, why, [affects], gate, "Example Owner"));

        Assert.Equal(SuiteOutcome.Refused, result.Outcome);
        Assert.NotEmpty(result.Problems);
        Assert.False(Directory.Exists(Path.Combine(root, "changes")));
        Assert.False(File.Exists(Path.Combine(root, "decisions", "log.jsonl")));
    }

    [Fact]
    public void A_retired_gate_is_refused()
    {
        WriteGate(root, "approve-old-change", retired: true);

        var result = Control().Propose(new ChangeRequest("A title", "A reason", ["profile.md"], "approve-old-change", "Example Owner"));

        Assert.Equal("gate-unknown", Codes(result.Problems));
    }

    [Fact]
    public void Tampering_is_detected_an_edited_entry_and_a_deleted_one_are_both_reported()
    {
        for (var i = 1; i <= 5; i++)
        {
            Propose($"Change number {i}");
            now = now.AddMinutes(1);
        }

        var lines = LogLines.ToList();
        lines[1] = lines[1].Replace("\"by\":\"Example Owner\"", "\"by\":\"Someone Else\"", StringComparison.Ordinal);
        lines.RemoveAt(3);
        WriteLog(lines);

        var problems = Control().Verify().Problems;

        Assert.Contains(problems, p => p.Code == "log-chain-broken" && p.Message.StartsWith("Line 3 (entry 3)", StringComparison.Ordinal) && p.Message.Contains("line 2 was edited", StringComparison.Ordinal));
        Assert.Contains(problems, p => p.Code == "log-sequence-broken" && p.Message.StartsWith("Line 4 is entry 5, where entry 4 should be", StringComparison.Ordinal));
        Assert.Contains(problems, p => p.Code == "log-chain-broken" && p.Message.StartsWith("Line 4 (entry 5)", StringComparison.Ordinal));
        Assert.Contains(problems, p => p.Code == "record-not-logged" && p.Path == "changes/0004-change-number-4.md");
        Assert.All(problems, p => Assert.NotNull(p.Path));
    }

    [Fact]
    public void A_record_edited_outside_a_change_is_detected()
    {
        var path = Propose().Change!.Path;
        var file = Path.Combine(root, path);
        File.WriteAllText(file, File.ReadAllText(file).Replace("status: proposed", "status: approved", StringComparison.Ordinal));

        var problems = Control().Verify().Problems;

        Assert.Contains(problems, p => p.Code == "record-changed" && p.Path == path);
        Assert.Contains(problems, p => p.Code == "record-status-mismatch" && p.Path == path);
    }

    [Fact]
    public void A_record_checked_out_with_crlf_line_endings_still_matches()
    {
        var path = Propose().Change!.Path;
        var file = Path.Combine(root, path);
        File.WriteAllText(file, File.ReadAllText(file).Replace("\n", "\r\n", StringComparison.Ordinal));

        Assert.Empty(Control().Verify().Problems);
        Assert.Equal(SuiteOutcome.Done, Control().Decide("0001", "approved", "Example Owner").Outcome);
        Assert.Contains("decided-on: \"2026-11-02\"\r\n", File.ReadAllText(file), StringComparison.Ordinal);
        Assert.Empty(Control().Verify().Problems);
    }

    [Fact]
    public void A_record_never_logged_and_an_entry_whose_record_is_gone_are_detected()
    {
        var path = Propose().Change!.Path;
        File.Delete(Path.Combine(root, path));
        File.WriteAllText(Path.Combine(root, "changes", "0002-unlogged.md"), "---\nformat: change/1\nid: \"0002\"\ntitle: \"Unlogged\"\nwhy: \"No reason\"\nstatus: proposed\nrequested-by: \"X\"\nrequested-on: \"2026-11-02\"\ngate: \"approve-example-change\"\naffects: [\"profile.md\"]\n---\n");

        var problems = Control().Verify().Problems;

        Assert.Contains(problems, p => p.Code == "log-record-missing" && p.Message.Contains("change 0001", StringComparison.Ordinal));
        Assert.Contains(problems, p => p.Code == "record-not-logged" && p.Path == "changes/0002-unlogged.md");
    }

    [Fact]
    public void A_log_rewritten_or_cut_short_is_detected_against_an_earlier_copy()
    {
        Propose();
        now = now.AddMinutes(1);
        Propose("Another change");
        var earlier = Encoding.UTF8.GetBytes(LogText);

        Assert.Empty(Control().Verify(earlier).Problems);

        // Rewrite the whole chain from a changed first entry: every hash is right again, but the earlier copy shows it.
        WriteLog([LogLines[0]]);
        var cut = Control().Verify(earlier).Problems;
        Assert.Contains(cut, p => p.Code == "log-rewritten" && p.Message.Contains("shorter", StringComparison.Ordinal));

        now = now.AddMinutes(1);
        File.Delete(Path.Combine(root, "changes", "0002-another-change.md"));
        Assert.Equal(SuiteOutcome.Done, Propose("Replacement").Outcome);
        var rewritten = Control().Verify(earlier).Problems;
        Assert.Contains(rewritten, p => p.Code == "log-rewritten" && p.Message.StartsWith("Line 2 ", StringComparison.Ordinal));
    }

    [Fact]
    public void A_line_that_isn_t_canonical_or_valid_is_reported()
    {
        Propose();
        var line = LogLines[0];
        WriteLog([line.Replace("{\"by\"", "{ \"by\"", StringComparison.Ordinal), "{\"format\":\"decision-log/1\"}", "not json"]);

        var problems = Control().Verify().Problems;

        Assert.Contains(problems, p => p.Code == "log-line-not-canonical" && p.Message.StartsWith("Line 1 ", StringComparison.Ordinal));
        Assert.Contains(problems, p => p.Code == "log-entry-not-valid" && p.Message.StartsWith("Line 2 ", StringComparison.Ordinal));
        Assert.Contains(problems, p => p.Code == "log-entry-not-valid" && p.Message.StartsWith("Line 3 ", StringComparison.Ordinal));
    }

    [Fact]
    public void Steps_out_of_order_and_time_going_backwards_are_reported()
    {
        Propose();
        now = now.AddMinutes(1);
        Control().Decide("0001", "approved", "Example Owner");
        var lines = LogLines;
        var first = DecisionLogEntry(lines[0]) with { Event = "approved" };
        var second = DecisionLogEntry(lines[1]) with { Time = "2026-01-01T00:00:00Z", Previous = DecisionLog.HashLine(DecisionLog.Line(first)) };
        WriteLog([DecisionLog.Line(first), DecisionLog.Line(second)]);

        var problems = Control().Verify().Problems;

        Assert.Contains(problems, p => p.Code == "log-step-out-of-order" && p.Message.Contains("must be proposed", StringComparison.Ordinal));
        Assert.Contains(problems, p => p.Code == "log-step-out-of-order" && p.Message.Contains("which is final", StringComparison.Ordinal));
        Assert.Contains(problems, p => p.Code == "log-time-backwards");
    }

    [Fact]
    public void No_step_is_added_to_a_log_that_doesn_t_verify()
    {
        Propose();
        now = now.AddMinutes(1);
        Propose("Second change");
        var lines = LogLines;
        lines[0] = lines[0].Replace("Example Owner", "Someone Else", StringComparison.Ordinal);
        WriteLog(lines);
        var path = Path.Combine(root, "decisions", "log.jsonl");
        var before = File.ReadAllText(path);

        var proposed = Propose("Third change");
        var approved = Control().Decide("0001", "approved", "Example Owner");

        Assert.Equal(SuiteOutcome.Refused, proposed.Outcome);
        Assert.Equal(SuiteOutcome.Refused, approved.Outcome);
        Assert.Contains(proposed.Problems, p => p.Code == "log-chain-broken");
        Assert.Contains(approved.Problems, p => p.Code == "log-chain-broken");
        Assert.Equal(before, File.ReadAllText(path));
        Assert.Equal(2, Directory.GetFiles(Path.Combine(root, "changes")).Length);
    }

    [Fact]
    public void A_clock_behind_the_log_is_refused_rather_than_written()
    {
        Propose();
        now = now.AddHours(-1);

        var result = Control().Decide("0001", "approved", "Example Owner");

        Assert.Equal("clock-behind", Codes(result.Problems));
        Assert.Single(LogLines);
    }

    [Fact]
    public void Ids_follow_on_from_the_highest_in_the_log_or_the_folder()
    {
        Propose();
        File.WriteAllText(Path.Combine(root, "changes", "README.md"), "Not a record.\n");

        Assert.Equal("0002", Propose("Second").Change!.Id);
        Assert.Empty(Control().Verify().Problems);
    }

    [Theory]
    [InlineData("Turn on the review rule", "turn-on-the-review-rule")]
    [InlineData("Ünïcode & symbols!!", "n-code-symbols")]
    [InlineData("???", "change")]
    [InlineData("A very long title that goes on and on well past the sixty character limit for slugs", "a-very-long-title-that-goes-on-and-on-well-past-the-sixty")]
    public void A_file_s_slug_is_made_from_its_title(string title, string slug)
    {
        Assert.Equal(slug, ChangeControl.Slug(title));
    }

    private static LogEntry DecisionLogEntry(string line)
    {
        using var json = System.Text.Json.JsonDocument.Parse(line);
        var e = json.RootElement;
        return new LogEntry(
            e.GetProperty("seq").GetInt64(),
            e.GetProperty("time").GetString()!,
            e.GetProperty("record").GetString()!,
            e.GetProperty("id").GetString()!,
            e.TryGetProperty("path", out var path) ? path.GetString()! : "",
            e.GetProperty("event").GetString()!,
            e.GetProperty("by").GetString()!,
            e.GetProperty("sha256").GetString()!,
            e.GetProperty("previous").ValueKind == System.Text.Json.JsonValueKind.Null ? null : e.GetProperty("previous").GetString());
    }

    // M2-02: whoever approves or rejects a Change holds its gate, as the profile says: those its gates list, or the owner.
    [Fact]
    public void Only_whoever_holds_the_gate_approves_or_rejects()
    {
        File.WriteAllText(Path.Combine(root, "profile.md"), $"---\nformat: profile/2\ninterview: \"setup\"\nowner-type: \"individual\"\nowner: \"Example Owner\"\n---\n# Profile\n");
        Assert.Equal(SuiteOutcome.Done, Propose().Outcome);
        var refused = Control().Decide("0001", "approved", "Someone Else");
        Assert.Equal(("not-gate-holder", SuiteOutcome.Refused), (Codes(refused.Problems), refused.Outcome));
        Assert.Contains("the profile gives it to Example Owner", refused.Problems[0].Message, StringComparison.Ordinal);
        var approved = Control().Decide("0001", "approved", "Example Owner");
        Assert.Equal(SuiteOutcome.Done, approved.Outcome);
        Assert.DoesNotContain(approved.Notices, n => n.Contains("can't check", StringComparison.Ordinal));

        // A gate the profile gives to someone else is theirs alone.
        File.WriteAllText(Path.Combine(root, "profile.md"), $"---\nformat: profile/2\ninterview: \"setup\"\nowner-type: \"individual\"\nowner: \"Example Owner\"\ngates:\n  {Gate}:\n    - person: \"Kim Example\"\n---\n# Profile\n");
        Assert.Equal(SuiteOutcome.Done, Propose("Another").Outcome);
        Assert.Equal("not-gate-holder", Codes(Control().Decide("0002", "rejected", "Example Owner").Problems));
        Assert.Equal(SuiteOutcome.Done, Control().Decide("0002", "rejected", "Kim Example").Outcome);

        // Withdrawing is whoever asked, whatever the gate.
        Assert.Equal(SuiteOutcome.Done, Propose("A third").Outcome);
        Assert.Equal(SuiteOutcome.Done, Control().Decide("0003", "withdrawn", "Example Owner").Outcome);
    }

    [Fact]
    public void A_profile_that_cant_say_who_holds_the_gate_leaves_a_notice()
    {
        Assert.Equal(SuiteOutcome.Done, Propose().Outcome);
        Assert.Contains(Control().Decide("0001", "approved", "Example Owner").Notices, n => n.Contains("the profile isn't set up yet", StringComparison.Ordinal));
        File.WriteAllText(Path.Combine(root, "profile.md"), "---\nformat: profile/1\ninterview: \"setup\"\nowner-type: \"individual\"\n---\n# Profile\n");
        Assert.Equal(SuiteOutcome.Done, Propose("Another").Outcome);
        Assert.Contains(Control().Decide("0002", "approved", "Example Owner").Notices, n => n.Contains("doesn't name its owner", StringComparison.Ordinal));
    }
}
