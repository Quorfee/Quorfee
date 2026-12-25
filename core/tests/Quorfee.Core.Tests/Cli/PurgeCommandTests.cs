// SPDX-FileCopyrightText: 2026 David Billingham (Quorfee)
//
// SPDX-License-Identifier: MPL-2.0

using System.Text.Json;
using Quorfee.Cli;
using Quorfee.Core.Apps;
using Quorfee.Core.Tests.Apps;
using Quorfee.Core.Tests.Bundles;
using Quorfee.Core.Tests.Governance;

namespace Quorfee.Core.Tests.Cli;

/// <summary>The command line contract's <c>purge</c> command (contracts/cli; M2-09.T2): the text on standard input only.</summary>
public sealed class PurgeCommandTests : IDisposable
{
    private const string Sentence = "the riverside office closes next spring";
    private readonly Scratch scratch = new();
    private readonly string suite;

    public PurgeCommandTests()
    {
        suite = scratch.Make("suite");
        ChangeControlTests.WriteGate(suite, Purges.Gate);
        AppFixture.Write(suite, "suite.md", AppFixture.Suite("example-suite", "0.1.0"));
        AppFixture.Write(suite, "ideas/next-year.md", $"# Next year\n\nWe heard {Sentence}.\n");
    }

    public void Dispose() => scratch.Dispose();

    private (int Code, string Out) Run(string input, params string[] args)
    {
        var output = new StringWriter();
        var error = new StringWriter();
        var env = new CliEnvironment(output, error, new StringReader(input), false, scratch.Path, Path.Combine(scratch.Path, "bundle"), Path.Combine(scratch.Path, "logs"));
        string[] by = args.Contains("log") ? [] : ["--by", "Example Owner"];
        var code = CliApp.Run([.. args, "--repository", suite, .. by], env);
        return (code, output + error.ToString());
    }

    private (int Code, JsonElement Json) RunJson(string input, params string[] args)
    {
        var (code, output) = Run(input, ["--json", .. args]);
        using var document = JsonDocument.Parse(output);
        return (code, document.RootElement.Clone());
    }

    [Theory]
    [InlineData("purge")]
    [InlineData("purge", "--propose")]
    [InlineData("purge", "--propose", "--kind", "other")]
    [InlineData("purge", "--apply", "0001", "--propose", "--kind", "other", "--described", "words")]
    [InlineData("purge", "--apply", "0001", "--why", "words")]
    public void A_purge_needs_one_step_and_what_it_takes(params string[] args) =>
        Assert.Equal(2, Run("", args).Code);

    [Fact]
    public void A_purge_is_proposed_approved_and_applied_with_the_text_only_on_standard_input()
    {
        var (code, proposed) = RunJson(Sentence + "\n", "purge", "--propose", "--kind", "confidential", "--described", "news about an office");
        Assert.Equal((0, "purge"), (code, proposed.GetProperty("command").GetString()));
        var change = proposed.GetProperty("change");
        Assert.Equal(("confidential", "news about an office"), (change.GetProperty("purge").GetString(), change.GetProperty("purgeDescribed").GetString()));
        Assert.Equal(["ideas/next-year.md"], proposed.GetProperty("places").EnumerateArray().Select(p => p.GetString()));
        var id = change.GetProperty("id").GetString()!;

        Assert.Equal(1, RunJson(Sentence, "purge", "--apply", id).Code);
        Assert.Equal(0, RunJson("", "change", "--approve", id).Code);
        var (text, applied) = (Run(Sentence, "purge", "--apply", id).Out, File.ReadAllText(Path.Combine(suite, "ideas", "next-year.md")));
        Assert.StartsWith($"Applied the purge, Change {id}", text, StringComparison.Ordinal);
        Assert.Contains("[purged]", applied, StringComparison.Ordinal);
        Assert.DoesNotContain("riverside", text, StringComparison.Ordinal);

        var (_, log) = RunJson("", "log");
        var last = log.GetProperty("entries").EnumerateArray().Last();
        Assert.Equal(("purged", id), (last.GetProperty("event").GetString(), last.GetProperty("change").GetString()));
        Assert.Contains($"change {id} purged by Change {id}, by Example Owner", Run("", "log").Out, StringComparison.Ordinal);
    }
}
