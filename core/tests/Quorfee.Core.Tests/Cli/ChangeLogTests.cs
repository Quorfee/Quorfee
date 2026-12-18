// SPDX-FileCopyrightText: 2026 David Billingham (Quorfee)
//
// SPDX-License-Identifier: MPL-2.0

using System.Text.Json;
using Quorfee.Cli;
using Quorfee.Core.Tests.Bundles;
using Quorfee.Core.Tests.Governance;

namespace Quorfee.Core.Tests.Cli;

/// <summary>The command line contract's <c>change</c> and <c>log</c> commands (contracts/cli; M2-06.R1, R2).</summary>
public sealed class ChangeLogTests : IDisposable
{
    private readonly Scratch scratch = new();
    private readonly string suite;

    public ChangeLogTests()
    {
        suite = scratch.Make("suite");
        ChangeControlTests.WriteGate(suite);
    }

    public void Dispose() => scratch.Dispose();

    private (int Code, string Out, string Error) Run(params string[] args)
    {
        var output = new StringWriter();
        var error = new StringWriter();
        var env = new CliEnvironment(output, error, new StringReader(""), false, scratch.Path, Path.Combine(scratch.Path, "bundle"), Path.Combine(scratch.Path, "logs"));
        var code = CliApp.Run([.. args, "--repository", suite], env);
        return (code, output.ToString(), error.ToString());
    }

    private (int Code, JsonElement Json) RunJson(params string[] args)
    {
        var (code, output, _) = Run(["--json", .. args]);
        using var document = JsonDocument.Parse(output);
        return (code, document.RootElement.Clone());
    }

    private (int, JsonElement) ProposeJson(string title, string affects) => RunJson(
        "change", "--propose", "--title", title, "--why", "Because it was asked for.", "--affects", affects, "--gate", ChangeControlTests.Gate, "--by", "Example Owner");

    [Fact]
    public void A_profile_change_and_a_rule_change_are_recorded_and_found_by_the_log_command()
    {
        var (code, rule) = ProposeJson("Turn on the review rule", "rules/review.md");
        var (_, profile) = ProposeJson("Publish weekly", "profile.md");
        var (approvedCode, approved) = RunJson("change", "--approve", "0001", "--by", "Example Owner");
        var (_, text, _) = Run("change", "--reject", "0002", "--by", "Example Owner");

        Assert.Equal(0, code);
        Assert.Equal(("change", "done"), (rule.GetProperty("command").GetString(), rule.GetProperty("outcome").GetString()));
        Assert.Equal("changes/0001-turn-on-the-review-rule.md", rule.GetProperty("change").GetProperty("path").GetString());
        Assert.Equal("profile.md", profile.GetProperty("change").GetProperty("affects")[0].GetString());
        Assert.Equal(0, approvedCode);
        Assert.Equal("approved", approved.GetProperty("change").GetProperty("status").GetString());
        Assert.Equal("Example Owner", approved.GetProperty("change").GetProperty("decidedBy").GetString());
        Assert.StartsWith("Rejected Change 0002: Publish weekly.", text, StringComparison.Ordinal);

        var (logCode, log) = RunJson("log");
        Assert.Equal(0, logCode);
        Assert.Equal(
            ["0001 proposed Turn on the review rule", "0002 proposed Publish weekly", "0001 approved Turn on the review rule", "0002 rejected Publish weekly"],
            log.GetProperty("entries").EnumerateArray().Select(e => $"{e.GetProperty("id").GetString()} {e.GetProperty("event").GetString()} {e.GetProperty("title").GetString()}"));
        Assert.Equal(2, RunJson("log", "--record", "change", "--id", "0002").Json.GetProperty("entries").GetArrayLength());

        var (_, listing, _) = Run("log");
        Assert.StartsWith("The decision log verifies.", listing, StringComparison.Ordinal);
        Assert.Contains("change 0001 approved by Example Owner: Turn on the review rule", listing, StringComparison.Ordinal);
    }

    [Fact]
    public void The_log_command_reports_tampering_with_exit_code_1()
    {
        ProposeJson("First", "profile.md");
        ProposeJson("Second", "profile.md");
        var log = Path.Combine(suite, "decisions", "log.jsonl");
        var earlier = Path.Combine(scratch.Path, "earlier.jsonl");
        File.Copy(log, earlier);
        File.WriteAllText(log, File.ReadAllText(log).Replace("\"seq\":1", "\"seq\":7", StringComparison.Ordinal));

        var (code, result) = RunJson("log", "--against", earlier);

        Assert.Equal(1, code);
        Assert.Equal("problems", result.GetProperty("outcome").GetString());
        var codes = result.GetProperty("problems").EnumerateArray().Select(p => p.GetProperty("code").GetString()).ToList();
        Assert.Contains("log-chain-broken", codes);
        Assert.Contains("log-rewritten", codes);
        Assert.StartsWith("The decision log doesn't verify.", Run("log").Out, StringComparison.Ordinal);
    }

    [Fact]
    public void A_refused_step_exits_1_and_writes_nothing()
    {
        var (code, result) = RunJson("change", "--propose", "--title", "T", "--why", "W", "--affects", "../x.md", "--gate", ChangeControlTests.Gate, "--by", "Me");

        Assert.Equal(1, code);
        Assert.Equal("refused", result.GetProperty("outcome").GetString());
        Assert.False(Directory.Exists(Path.Combine(suite, "changes")));
        Assert.Equal(1, RunJson("change", "--approve", "0001", "--by", "Me").Code);
    }

    [Fact]
    public void Affects_and_builds_on_can_be_given_more_than_once_and_a_body_read_from_a_file()
    {
        var body = Path.Combine(scratch.Path, "body.md");
        File.WriteAllText(body, "## What changes\n\nEverything.\n");

        var (code, result) = RunJson(
            "change", "--propose", "--title", "Two files", "--why", "W", "--affects", "profile.md", "--affects", "rules/a.md",
            "--builds-on", "0001", "--builds-on", "M2-06", "--gate", ChangeControlTests.Gate, "--by", "Me", "--drafted-by", "writer", "--body", body);

        Assert.Equal(0, code);
        Assert.Equal(2, result.GetProperty("change").GetProperty("affects").GetArrayLength());
        Assert.Equal(2, result.GetProperty("change").GetProperty("buildsOn").GetArrayLength());
        Assert.EndsWith("---\n\n## What changes\n\nEverything.\n", File.ReadAllText(Path.Combine(suite, "changes", "0001-two-files.md")), StringComparison.Ordinal);
    }

    [Fact]
    public void A_decision_is_proposed_accepted_and_superseded_from_the_command_line()
    {
        Assert.Equal(0, RunJson("decision", "--propose", "--title", "Plain text", "--gate", ChangeControlTests.Gate, "--by", "example-writer").Code);
        Assert.Equal(0, RunJson("decision", "--accept", "0001", "--by", "Example Owner").Code);
        var (code, second) = RunJson("decision", "--propose", "--title", "Plain text by year", "--gate", ChangeControlTests.Gate, "--by", "example-writer", "--supersedes", "0001");
        var (_, text, _) = Run("decision", "--accept", "0002", "--by", "Example Owner");

        Assert.Equal(0, code);
        Assert.Equal(("decision", "proposed"), (second.GetProperty("command").GetString(), second.GetProperty("decision").GetProperty("status").GetString()));
        Assert.Equal("0001", second.GetProperty("decision").GetProperty("supersedes")[0].GetString());
        Assert.StartsWith("Accepted decision 0002: Plain text by year.", text, StringComparison.Ordinal);
        Assert.Contains("0001, which is now superseded", text, StringComparison.Ordinal);

        var (logCode, log) = RunJson("log", "--record", "decision");
        Assert.Equal(0, logCode);
        Assert.Equal(
            ["0001 proposed", "0001 accepted", "0002 proposed", "0002 accepted", "0001 superseded"],
            log.GetProperty("entries").EnumerateArray().Select(e => $"{e.GetProperty("id").GetString()} {e.GetProperty("event").GetString()}"));
        Assert.Equal(1, RunJson("decision", "--accept", "0001", "--by", "Example Owner").Code);
    }

    [Theory]
    [InlineData("decision")]
    [InlineData("decision --propose --title T --by Me")]
    [InlineData("decision --propose --accept 0001 --by Me")]
    [InlineData("decision --accept 0001")]
    [InlineData("decision --reject 0001 --by Me --supersedes 0002")]
    [InlineData("decision --propose --title T --gate g --by Me --why W")]
    [InlineData("change")]
    [InlineData("change --propose --approve 0001 --by Me")]
    [InlineData("change --propose --title T --why W --affects a.md --by Me")]
    [InlineData("change --approve 0001")]
    [InlineData("change --approve 0001 --by Me --title T")]
    [InlineData("change --propose --title T --title U --why W --affects a.md --gate g --by Me")]
    [InlineData("log --record rule")]
    [InlineData("log --id 1")]
    [InlineData("log --title T")]
    public void A_command_line_that_isn_t_usable_exits_2(string line)
    {
        var (code, result) = RunJson(line.Split(' '));

        Assert.Equal(2, code);
        Assert.Equal("usage", result.GetProperty("outcome").GetString());
    }
}
