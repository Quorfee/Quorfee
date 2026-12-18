// SPDX-FileCopyrightText: 2026 David Billingham (Quorfee)
//
// SPDX-License-Identifier: MPL-2.0

using System.Text.Json;
using Quorfee.Cli;
using Quorfee.Core.Tests.Bundles;
using Quorfee.Core.Tests.Interview;

namespace Quorfee.Core.Tests.Cli;

/// <summary>The setup interview at the command line: in <c>init</c>, and as <c>quorfee interview</c> (contracts/cli).</summary>
public sealed class InterviewCommandTests : IDisposable
{
    private readonly Scratch scratch = new();
    private readonly string bundle;

    public InterviewCommandTests()
    {
        bundle = SetupInterviewTests.ReleaseWithInterview(scratch);
    }

    public void Dispose() => scratch.Dispose();

    private string Suite => Path.Combine(scratch.Path, "suite");

    private (int Code, string Out, string Error) Run(string answers, bool terminal, params string[] args)
    {
        var output = new StringWriter();
        var error = new StringWriter();
        var env = new CliEnvironment(output, error, new StringReader(answers), terminal, scratch.Path, bundle, Path.Combine(scratch.Path, "logs"));
        var code = CliApp.Run(["--repository", Suite, .. args], env);
        return (code, output.ToString(), error.ToString());
    }

    // An individual who wants the web only, and skips the look and feel. Nothing is installed to choose from.
    private const string Individual = "2\n1\n\n";

    [Fact]
    public void Init_in_a_terminal_runs_the_setup_interview()
    {
        var (code, output, error) = Run(Individual, true, "init", "--name", "Mine");

        Assert.Equal(0, code);
        Assert.Contains("Are these apps for an organisation, or for you as an individual?", error, StringComparison.Ordinal);
        Assert.Contains("  2. An individual", error, StringComparison.Ordinal);
        Assert.Contains("No adapter for repository is installed", error, StringComparison.Ordinal);
        Assert.DoesNotContain("directory", error, StringComparison.Ordinal);
        Assert.DoesNotContain("Are these apps", output, StringComparison.Ordinal);
        var profile = File.ReadAllText(Path.Combine(Suite, "profile.md"));
        Assert.StartsWith("---\nformat: profile/1\n", profile, StringComparison.Ordinal);
        Assert.Contains("owner-type: \"individual\"", profile, StringComparison.Ordinal);
        Assert.Contains("  form-factors: [\"web\"]", profile, StringComparison.Ordinal);
    }

    [Fact]
    public void Init_without_a_terminal_writes_the_placeholder_and_interview_runs_it_later()
    {
        Assert.Equal(0, Run("", false, "init", "--name", "Later").Code);
        Assert.DoesNotContain("format:", File.ReadAllText(Path.Combine(Suite, "profile.md")), StringComparison.Ordinal);

        var (refused, json) = RunJson("", false, "interview");
        Assert.Equal(1, refused);
        Assert.Equal("needs-a-terminal", json.GetProperty("problems")[0].GetProperty("code").GetString());

        Assert.Equal(1, Run(Individual, true, "--non-interactive", "interview").Code);

        var (code, output, _) = Run(Individual, true, "interview");
        Assert.Equal(0, code);
        Assert.StartsWith("Saved your answers in profile.md.", output, StringComparison.Ordinal);
        Assert.Contains("owner-type: \"individual\"", File.ReadAllText(Path.Combine(Suite, "profile.md")), StringComparison.Ordinal);

        var (again, againJson) = RunJson(Individual, true, "interview");
        Assert.Equal(1, again);
        Assert.Equal("profile-set-up", againJson.GetProperty("problems")[0].GetProperty("code").GetString());
    }

    [Fact]
    public void Input_that_ends_part_way_saves_nothing()
    {
        Run("", false, "init", "--name", "Stopped");

        var (code, json) = RunJson("2\n", true, "interview");

        Assert.Equal(0, code);
        Assert.Equal("unchanged", json.GetProperty("outcome").GetString());
        Assert.DoesNotContain("format:", File.ReadAllText(Path.Combine(Suite, "profile.md")), StringComparison.Ordinal);
    }

    [Fact]
    public void A_wrong_answer_is_asked_again()
    {
        var (code, _, error) = Run("3\n\n2\n1,1\n1\n\n", true, "init", "--name", "Retry");

        Assert.Equal(0, code);
        Assert.Contains("Give one number from 1 to 2.", error, StringComparison.Ordinal);
        Assert.Contains("This one needs an answer.", error, StringComparison.Ordinal);
        Assert.Contains("Give one or more numbers from 1 to 3, separated by commas.", error, StringComparison.Ordinal);
    }

    [Fact]
    public void Interview_is_refused_outside_a_suite_repository()
    {
        Directory.CreateDirectory(Suite);

        var (code, json) = RunJson(Individual, true, "interview");

        Assert.Equal(1, code);
        Assert.Equal("refused", json.GetProperty("outcome").GetString());
        Assert.False(File.Exists(Path.Combine(Suite, "profile.md")));
    }

    private (int Code, JsonElement Json) RunJson(string answers, bool terminal, params string[] args)
    {
        var (code, output, _) = Run(answers, terminal, ["--json", .. args]);
        using var document = JsonDocument.Parse(output);
        return (code, document.RootElement.Clone());
    }
}
