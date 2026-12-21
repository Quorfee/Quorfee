// SPDX-FileCopyrightText: 2026 David Billingham (Quorfee)
//
// SPDX-License-Identifier: MPL-2.0

using System.Text.Json;
using Quorfee.Cli;
using Quorfee.Core.Tests.Bundles;

namespace Quorfee.Core.Tests.Cli;

/// <summary>The command line contract (contracts/cli): commands, flags, output and exit codes.</summary>
public sealed class CliAppTests : IDisposable
{
    private readonly Scratch scratch = new();
    private readonly string bundle;
    private string answers = "";
    private bool terminal;

    public CliAppTests()
    {
        bundle = TestRelease.Write(scratch.Make("bundle"), "1.0.0");
    }

    public void Dispose() => scratch.Dispose();

    private (int Code, string Out, string Error) Run(params string[] args)
    {
        var output = new StringWriter();
        var error = new StringWriter();
        var env = new CliEnvironment(output, error, new StringReader(answers), terminal, scratch.Path, bundle, Path.Combine(scratch.Path, "logs"));
        var code = CliApp.Run(args, env);
        return (code, output.ToString(), error.ToString());
    }

    private (int Code, JsonElement Json) RunJson(params string[] args)
    {
        var (code, output, _) = Run(["--json", .. args]);
        using var document = JsonDocument.Parse(output);
        return (code, document.RootElement.Clone());
    }

    [Fact]
    public void Help_lists_every_command_and_every_flag()
    {
        var (code, output, _) = Run("--help");

        Assert.Equal(0, code);
        foreach (var command in CommandLine.Commands.Keys)
        {
            Assert.Contains($"  {command} ", output, StringComparison.Ordinal);
        }

        foreach (var flag in CommandLine.Global.Concat(CommandLine.Commands.Values.SelectMany(f => f)))
        {
            Assert.Matches($"--{flag}(?![a-z-])", output);
        }

        Assert.Equal(output, Run("status", "-h").Out);
    }

    [Fact]
    public void Version_writes_the_version()
    {
        var (code, output, _) = Run("--version");

        Assert.Equal(0, code);
        Assert.Matches(@"^quorfee \S+\r?\n$", output);
    }

    [Theory]
    [InlineData("")]
    [InlineData("build")]
    [InlineData("status init")]
    [InlineData("status --bundle x")]
    [InlineData("init --name")]
    [InlineData("init --name=")]
    [InlineData("init --app=yes")]
    [InlineData("init --frobnicate")]
    [InlineData("init -x")]
    [InlineData("init --name A --name B")]
    [InlineData("upgrade --roll-back --reinstall")]
    [InlineData("upgrade --roll-back --bundle x")]
    public void A_command_line_that_isnt_usable_is_exit_2_and_changes_nothing(string line)
    {
        var args = line.Length == 0 ? [] : line.Split(' ');
        var before = TestRelease.Snapshot(scratch.Path);

        var (code, output, error) = Run(args);

        Assert.Equal(2, code);
        Assert.Empty(output);
        Assert.Contains("quorfee --help", error, StringComparison.Ordinal);
        Assert.Equal(before.Keys, TestRelease.Snapshot(scratch.Path).Keys);

        var (jsonCode, json) = RunJson(args);
        Assert.Equal(2, jsonCode);
        Assert.Equal("usage", json.GetProperty("outcome").GetString());
    }

    [Fact]
    public void Init_status_and_upgrade_work_without_questions()
    {
        var newer = TestRelease.Write(scratch.Make("newer"), "1.1.0");

        var (init, json) = RunJson("init", "--non-interactive", "--repository", "Example Suite");
        Assert.Equal(0, init);
        Assert.Equal("done", json.GetProperty("outcome").GetString());
        Assert.Equal("example-suite", json.GetProperty("suite").GetProperty("id").GetString());
        Assert.Equal("Example Suite", json.GetProperty("suite").GetProperty("name").GetString());
        Assert.Equal("0.1.0", json.GetProperty("suite").GetProperty("version").GetString());
        Assert.True(json.GetProperty("bundle").GetProperty("valid").GetBoolean());
        Assert.Equal("not-set-up", json.GetProperty("profile").GetString());

        var (status, statusJson) = RunJson("status", "--repository", "Example Suite");
        Assert.Equal(0, status);
        Assert.Equal("done", statusJson.GetProperty("outcome").GetString());
        Assert.Equal(0, statusJson.GetProperty("problems").GetArrayLength());

        var (upgrade, upgradeJson) = RunJson("upgrade", "--repository", "Example Suite", "--bundle", newer);
        Assert.Equal(0, upgrade);
        Assert.Equal("1.1.0", upgradeJson.GetProperty("bundle").GetProperty("version").GetString());
        Assert.True(upgradeJson.GetProperty("bundle").GetProperty("canRollBack").GetBoolean());
        Assert.Contains(CliApp.GateNotice, upgradeJson.GetProperty("notices").EnumerateArray().Select(n => n.GetString()));

        var (again, againJson) = RunJson("upgrade", "--repository", "Example Suite", "--bundle", newer);
        Assert.Equal(0, again);
        Assert.Equal("unchanged", againJson.GetProperty("outcome").GetString());

        var (rollBack, rollBackJson) = RunJson("upgrade", "--repository", "Example Suite", "--roll-back");
        Assert.Equal(0, rollBack);
        Assert.Equal("1.0.0", rollBackJson.GetProperty("bundle").GetProperty("version").GetString());
        Assert.False(rollBackJson.GetProperty("bundle").GetProperty("canRollBack").GetBoolean());
    }

    [Fact]
    public void Init_asks_for_the_name_at_a_terminal_and_not_when_told_not_to()
    {
        terminal = true;
        answers = "Asked For\n";
        var (code, output, error) = Run("init", "--repository", "asked");
        Assert.Equal(0, code);
        Assert.Contains("Suite name [asked]: ", error, StringComparison.Ordinal);
        Assert.Contains("Asked For (asked-for)", output, StringComparison.Ordinal);

        var (quiet, quietOutput, quietError) = Run("init", "--non-interactive", "--repository", "quiet");
        Assert.Equal(0, quiet);
        Assert.Empty(quietError);
        Assert.Contains("quiet (quiet)", quietOutput, StringComparison.Ordinal);

        terminal = false;
        var (piped, _, pipedError) = Run("init", "--repository", "piped");
        Assert.Equal(0, piped);
        Assert.Empty(pipedError);
    }

    [Fact]
    public void Init_takes_the_name_and_id_given()
    {
        var (code, json) = RunJson("init", "--repository", "folder", "--name", "Given Name", "--id=given-id");

        Assert.Equal(0, code);
        Assert.Equal("given-id", json.GetProperty("suite").GetProperty("id").GetString());
        Assert.Equal("Given Name", json.GetProperty("suite").GetProperty("name").GetString());
    }

    [Fact]
    public void Init_refuses_when_no_id_can_be_made_from_the_name()
    {
        var (code, json) = RunJson("init", "--repository", "folder", "--name", "北");

        Assert.Equal(1, code);
        Assert.Equal("refused", json.GetProperty("outcome").GetString());
        Assert.Equal("id-needed", json.GetProperty("problems")[0].GetProperty("code").GetString());
        Assert.False(Directory.Exists(Path.Combine(scratch.Path, "folder")));
    }

    [Fact]
    public void Init_refuses_when_there_is_no_bundle_beside_the_tool_or_where_given()
    {
        var (code, json) = RunJson("init", "--repository", "folder", "--bundle", "nowhere");

        Assert.Equal(1, code);
        Assert.Equal("no-bundle", json.GetProperty("problems")[0].GetProperty("code").GetString());
        Assert.False(Directory.Exists(Path.Combine(scratch.Path, "folder")));
    }

    [Fact]
    public void What_this_version_doesnt_have_is_exit_4()
    {
        var (chat, chatJson) = RunJson("chat");
        Assert.Equal(4, chat);
        Assert.Equal("not-available", chatJson.GetProperty("outcome").GetString());
    }

    [Fact]
    public void An_app_needs_a_suite_to_inherit_from()
    {
        var (app, appJson) = RunJson("init", "--app", "--name", "Golf Club", "--repository", "app");
        Assert.Equal(1, app);
        Assert.Equal("not-a-suite", appJson.GetProperty("problems")[0].GetProperty("code").GetString());
        Assert.False(Directory.Exists(Path.Combine(scratch.Path, "app")));
    }

    [Fact]
    public void Status_of_a_folder_that_isnt_a_suite_is_exit_1()
    {
        var (code, json) = RunJson("status", "--repository", scratch.Make("plain"));

        Assert.Equal(1, code);
        Assert.Equal("problems", json.GetProperty("outcome").GetString());
        Assert.Contains("not-a-suite", json.GetProperty("problems").EnumerateArray().Select(p => p.GetProperty("code").GetString()));
    }

    [Fact]
    public void A_failed_upgrade_is_refused_with_exit_1()
    {
        RunJson("init", "--repository", "suite");
        var older = TestRelease.Write(scratch.Make("older"), "0.9.0");

        var (code, json) = RunJson("upgrade", "--repository", "suite", "--bundle", older);

        Assert.Equal(1, code);
        Assert.Equal("version-earlier", json.GetProperty("problems")[0].GetProperty("code").GetString());
    }

    [Fact]
    public void An_unexpected_failure_is_exit_5_with_a_log_and_no_runtime_terms()
    {
        var (code, output, _) = Run("status", "--repository", "bad\0path");

        Assert.Equal(5, code);
        Assert.Contains("The details are in", output, StringComparison.Ordinal);
        Assert.DoesNotContain("Exception", output, StringComparison.Ordinal);
        Assert.DoesNotContain(" at ", output, StringComparison.Ordinal);
        var log = Assert.Single(Directory.GetFiles(Path.Combine(scratch.Path, "logs")));
        Assert.Contains("Exception", File.ReadAllText(log), StringComparison.Ordinal);
    }

    [Fact]
    public void Json_output_is_one_object_with_every_required_field()
    {
        foreach (var args in new[] { new[] { "status" }, new[] { "chat" }, new[] { "build" }, new[] { "init", "--repository", "j" } })
        {
            var (_, output, _) = Run(["--json", .. args]);
            Assert.EndsWith("}\n", output, StringComparison.Ordinal);
            using var document = JsonDocument.Parse(output);
            var root = document.RootElement;
            Assert.Equal("cli/1", root.GetProperty("format").GetString());
            foreach (var field in new[] { "command", "outcome", "problems", "notices" })
            {
                Assert.True(root.TryGetProperty(field, out _), $"{string.Join(' ', args)}: {field}");
            }
        }
    }
}
