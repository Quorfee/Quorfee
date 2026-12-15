// SPDX-FileCopyrightText: 2026 David Billingham (Quorfee)
//
// SPDX-License-Identifier: MPL-2.0

using System.Text.Json;
using Quorfee.Cli;
using Quorfee.Core.Tests.Bundles;

namespace Quorfee.Core.Tests.Cli;

/// <summary>The command line contract's <c>serve</c> and <c>token</c> commands (contracts/cli, M1-04.T1).</summary>
public sealed class ServeTokenTests : IDisposable
{
    private readonly Scratch scratch = new();
    private readonly string bundle;
    private readonly Dictionary<string, string> variables = [];

    public ServeTokenTests()
    {
        bundle = TestRelease.Write(scratch.Make("bundle"), "1.0.0");
        variables["QUORFEE_HOME"] = Path.Combine(scratch.Path, "home");
    }

    public void Dispose() => scratch.Dispose();

    private (int Code, string Out, string Error) Run(string input, params string[] args)
    {
        var output = new StringWriter();
        var error = new StringWriter();
        var env = new CliEnvironment(output, error, new StringReader(input), false, scratch.Path, bundle, Path.Combine(scratch.Path, "logs"))
        {
            Variable = name => variables.GetValueOrDefault(name),
        };
        var code = CliApp.Run(args, env);
        return (code, output.ToString(), error.ToString());
    }

    private (int Code, JsonElement Json) RunJson(params string[] args)
    {
        var (code, output, _) = Run("", ["--json", .. args]);
        using var document = JsonDocument.Parse(output);
        return (code, document.RootElement.Clone());
    }

    [Fact]
    public void Token_makes_the_owner_first_lists_callers_without_tokens_and_withdraws_them()
    {
        var (code, json) = RunJson("token", "--name", "Owner");
        Assert.Equal(0, code);
        Assert.True(json.GetProperty("caller").GetProperty("owner").GetBoolean());
        var token = json.GetProperty("token").GetString()!;
        Assert.Matches("^qft_[A-Za-z0-9_-]{43}$", token);

        (_, json) = RunJson("token", "--name", "Helper");
        Assert.False(json.GetProperty("caller").GetProperty("owner").GetBoolean());

        var (listCode, listed, _) = Run("", "token", "--list");
        Assert.Equal(0, listCode);
        Assert.Contains("Owner", listed, StringComparison.Ordinal);
        Assert.Contains("Helper", listed, StringComparison.Ordinal);
        Assert.DoesNotContain("qft_", listed, StringComparison.Ordinal);

        Assert.NotEqual(0, RunJson("token", "--name", "owner").Code);
        Assert.Equal(0, RunJson("token", "--revoke", "Helper").Code);
        Assert.NotEqual(0, RunJson("token", "--revoke", "Helper").Code);
        Assert.Equal(1, RunJson("token", "--list").Json.GetProperty("callers").GetArrayLength());
        Assert.True(File.Exists(Path.Combine(variables["QUORFEE_HOME"], "callers.json")));
    }

    [Theory]
    [InlineData("token")]
    [InlineData("token", "--list", "--name", "A")]
    [InlineData("token", "--list", "--repository", ".")]
    [InlineData("serve", "--port", "48000")]
    public void A_command_line_that_isnt_allowed_is_a_usage_error(params string[] args)
    {
        Assert.Equal(2, Run("", args).Code);
    }

    [Theory]
    [InlineData("80")]
    [InlineData("70000")]
    [InlineData("port")]
    public void A_port_outside_1024_to_65535_is_refused(string port)
    {
        var (code, json) = RunJson("serve", "--http", "--port", port);

        Assert.NotEqual(0, code);
        Assert.Equal("port-not-allowed", json.GetProperty("problems")[0].GetProperty("code").GetString());
    }

    [Fact]
    public void Serve_answers_over_standard_input_and_output_with_the_token_from_QUORFEE_TOKEN()
    {
        variables["QUORFEE_TOKEN"] = RunJson("token", "--name", "Owner").Json.GetProperty("token").GetString()!;
        var repository = scratch.Make("suite");

        var (code, output, error) = Run(
            """
            {"jsonrpc": "2.0", "id": 1, "method": "initialize", "params": {"protocolVersion": "2025-06-18"}}
            {"jsonrpc": "2.0", "id": 2, "method": "tools/call", "params": {"name": "project.create", "arguments": {"name": "Example Suite"}}}
            """,
            "serve",
            "--repository",
            repository);

        Assert.Equal(0, code);
        Assert.Contains("Model Context Protocol", error, StringComparison.Ordinal);
        var lines = output.Split('\n', StringSplitOptions.RemoveEmptyEntries);
        Assert.Equal(2, lines.Length);
        using var made = JsonDocument.Parse(lines[1]);
        Assert.Equal("done", made.RootElement.GetProperty("result").GetProperty("structuredContent").GetProperty("outcome").GetString());
        Assert.True(File.Exists(Path.Combine(repository, "suite.md")));
    }

    [Fact]
    public void Serve_without_a_token_warns_and_refuses_every_call()
    {
        var (code, output, error) = Run("""{"jsonrpc": "2.0", "id": 1, "method": "tools/list"}""", "serve");

        Assert.Equal(0, code);
        Assert.Contains("QUORFEE_TOKEN isn't set", error, StringComparison.Ordinal);
        using var answer = JsonDocument.Parse(output);
        Assert.Equal(-32001, answer.RootElement.GetProperty("error").GetProperty("code").GetInt32());
    }
}
