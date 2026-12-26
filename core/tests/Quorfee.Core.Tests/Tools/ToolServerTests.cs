// SPDX-FileCopyrightText: 2026 David Billingham (Quorfee)
//
// SPDX-License-Identifier: MPL-2.0

using System.Net;
using System.Net.Http.Headers;
using System.Net.Sockets;
using System.Text;
using System.Text.Json;
using Quorfee.Core.Tests.Bundles;
using Quorfee.Core.Suites;
using Quorfee.Core.Tools;

namespace Quorfee.Core.Tests.Tools;

/// <summary>The tool server contract (contracts/tool-server): tools, caller tokens, the authorisation hook and the log.</summary>
public sealed class ToolServerTests : IDisposable
{
    private readonly Scratch scratch = new();
    private readonly CallerStore callers;
    private readonly ToolServer server;
    private readonly string owner;
    private readonly string other;

    public ToolServerTests()
    {
        var home = scratch.Make("home");
        callers = new CallerStore(home);
        server = new ToolServer(new ToolServerSettings(
            Path.Combine(scratch.Path, "suite"),
            TestRelease.Write(scratch.Make("bundle"), "1.0.0"),
            callers,
            new AccessLog(home),
            Path.Combine(scratch.Path, "logs")));
        owner = callers.Create("Owner").Token!;
        other = callers.Create("Someone else").Token!;
    }

    public void Dispose() => scratch.Dispose();

    private static JsonElement Input(string json)
    {
        using var document = JsonDocument.Parse(json);
        return document.RootElement.Clone();
    }

    private string[] LogLines() => File.ReadAllLines(server.Settings.Log.FilePath);

    [Fact]
    public void The_contract_lists_every_tool_each_with_an_input_schema()
    {
        Assert.Equal(["status", "project.create", "profile.get", "profile.set", "requirements.draft", "change.request", "log.query"], ToolContract.Tools.Select(t => t.Name));
        Assert.All(ToolContract.Tools, t => Assert.Equal("object", t.InputSchema.GetProperty("type").GetString()));
        var named = ToolContract.ResultSchema.GetProperty("properties").GetProperty("tool").GetProperty("enum").EnumerateArray().Select(e => e.GetString());
        Assert.Equal(ToolContract.Tools.Select(t => t.Name).Append("none"), named);
    }

    [Fact]
    public void The_first_caller_is_the_owner_and_withdrawing_the_owner_promotes_nobody()
    {
        var listed = callers.List([]);
        Assert.True(listed[0].Owner);
        Assert.False(listed[1].Owner);

        Assert.False(callers.Revoke("owner").Refused);
        Assert.DoesNotContain(callers.List([]), c => c.Owner);
        Assert.Null(callers.Authenticate(owner));

        var next = callers.Create("New owner");
        Assert.True(next.Caller!.Owner);
        Assert.False(callers.List([]).Single(c => c.Name == "Someone else").Owner);
    }

    [Fact]
    public void A_token_is_shown_once_and_only_its_hash_is_kept()
    {
        Assert.Matches("^qft_[A-Za-z0-9_-]{43}$", owner);
        var kept = File.ReadAllText(callers.FilePath);
        Assert.DoesNotContain(owner, kept, StringComparison.Ordinal);
        Assert.DoesNotContain("qft_", kept, StringComparison.Ordinal);
        Assert.Equal("Owner", callers.Authenticate(owner)!.Name);
        Assert.Equal("Someone else", callers.Authenticate(other)!.Name);
        Assert.Null(callers.Authenticate(null));
        Assert.Null(callers.Authenticate(""));
        Assert.Null(callers.Authenticate("qft_" + new string('A', 43)));
        Assert.Null(callers.Authenticate(owner[4..]));
        if (!OperatingSystem.IsWindows())
        {
            Assert.Equal(UnixFileMode.UserRead | UnixFileMode.UserWrite, File.GetUnixFileMode(callers.FilePath));
        }
    }

    [Theory]
    [InlineData("")]
    [InlineData(" Padded")]
    [InlineData("Two\nlines")]
    public void A_name_that_isnt_allowed_is_refused(string name)
    {
        Assert.Equal("name-not-allowed", callers.Create(name).Problems.Single().Code);
    }

    [Fact]
    public void A_name_another_caller_has_is_refused_whatever_its_case()
    {
        Assert.Equal("name-taken", callers.Create("OWNER").Problems.Single().Code);
        Assert.Equal("no-such-caller", callers.Revoke("Nobody").Problems.Single().Code);
        Assert.Equal(new string('x', 100), callers.Create(new string('x', 100)).Caller!.Name);
        Assert.Equal("name-not-allowed", callers.Create(new string('y', 101)).Problems.Single().Code);
    }

    [Fact]
    public void A_list_of_callers_that_cant_be_read_is_refused_and_left_as_it_is()
    {
        File.WriteAllText(callers.FilePath, "not json");

        Assert.Equal("callers-unreadable", callers.Create("Another").Problems.Single().Code);
        Assert.Equal("callers-unreadable", callers.Revoke("Owner").Problems.Single().Code);
        Assert.Null(callers.Authenticate(owner));
        Assert.Equal("not json", File.ReadAllText(callers.FilePath));
    }

    [Fact]
    public void The_hook_allows_the_owner_only_until_roles_exist()
    {
        Assert.Equal(ToolDecision.Unauthenticated, ToolAuthorisation.Decide(null, "status"));
        Assert.Equal(ToolDecision.Allowed, ToolAuthorisation.Decide(callers.Authenticate(owner), "status"));
        Assert.Equal(ToolDecision.Forbidden, ToolAuthorisation.Decide(callers.Authenticate(other), "status"));
    }

    [Fact]
    public void An_unauthenticated_call_and_a_non_owner_call_are_refused_and_logged_and_the_owner_call_succeeds()
    {
        var none = server.Call("http", null, "project.create", Input("{}"));
        var wrong = server.Call("http", "qft_unknown", "project.create", Input("{}"));
        var notOwner = server.Call("mcp", other, "project.create", Input("{}"));

        Assert.Equal("unauthenticated", none.Outcome);
        Assert.Equal("unauthenticated", wrong.Outcome);
        Assert.Equal("forbidden", notOwner.Outcome);
        Assert.Equal("not-owner", notOwner.Problems.Single().Code);
        Assert.False(File.Exists(Path.Combine(server.Settings.Repository, "suite.md")));

        var made = server.Call("mcp", owner, "project.create", Input("""{"name": "Example Suite"}"""));
        Assert.Equal("done", made.Outcome);
        Assert.Equal("example-suite", made.Report!.Suite!.Id);
        Assert.True(File.Exists(Path.Combine(server.Settings.Repository, "suite.md")));

        var log = LogLines().Select(l => JsonDocument.Parse(l).RootElement).ToList();
        Assert.Equal(4, log.Count);
        Assert.Equal(JsonValueKind.Null, log[0].GetProperty("caller").ValueKind);
        Assert.Equal("unauthenticated", log[0].GetProperty("decision").GetString());
        Assert.Equal("unauthenticated", log[1].GetProperty("decision").GetString());
        Assert.Equal("Someone else", log[2].GetProperty("caller").GetString());
        Assert.Equal("forbidden", log[2].GetProperty("decision").GetString());
        Assert.Equal("Owner", log[3].GetProperty("caller").GetString());
        Assert.Equal("allowed", log[3].GetProperty("decision").GetString());
        Assert.Equal("done", log[3].GetProperty("outcome").GetString());
        Assert.Equal("tools/call project.create", log[3].GetProperty("request").GetString());
        Assert.DoesNotContain(LogLines(), l => l.Contains("qft_", StringComparison.Ordinal) || l.Contains("Example Suite", StringComparison.Ordinal));
    }

    [Fact]
    public void Status_and_profile_get_report_on_the_suite()
    {
        Assert.Equal("problems", server.Call("mcp", owner, "status", Input("{}")).Outcome);
        Assert.Equal("refused", server.Call("mcp", owner, "profile.get", Input("{}")).Outcome);

        server.Call("mcp", owner, "project.create", Input("""{"name": "Example Suite", "id": "example"}"""));
        var status = server.Call("mcp", owner, "status", Input("{}"));
        var profile = server.Call("mcp", owner, "profile.get", Input("{}"));

        Assert.Equal("done", status.Outcome);
        Assert.Equal("1.0.0", status.Report!.Bundle!.Version.Text);
        Assert.Equal("done", profile.Outcome);
        Assert.Equal(global::Quorfee.Core.Suites.ProfileState.NotSetUp, profile.Report!.Profile);
        Assert.Contains("Not set up yet", profile.ProfileText, StringComparison.Ordinal);
        Assert.Equal("refused", server.Call("mcp", owner, "project.create", Input("{}")).Outcome);
    }

    [Theory]
    [InlineData("requirements.draft")]
    public void A_tool_that_isnt_available_yet_says_so(string tool)
    {
        var result = server.Call("mcp", owner, tool, Input("""{"anything": true}"""));

        Assert.Equal("not-available", result.Outcome);
        Assert.Equal(tool, result.Tool);
    }

    [Fact]
    public void An_app_is_made_inside_the_servers_suite()
    {
        var refused = server.Call("mcp", owner, "project.create", Input("""{"app": true, "name": "Golf Club"}"""));
        Assert.Equal("refused", refused.Outcome);
        Assert.Contains(refused.Problems, p => p.Code == "not-a-suite");
        Assert.Equal("name-needed", Assert.Single(server.Call("mcp", owner, "project.create", Input("""{"app": true}""")).Problems).Code);

        Assert.Equal("done", server.Call("mcp", owner, "project.create", Input("""{"name": "Example"}""")).Outcome);
        var made = server.Call("mcp", owner, "project.create", Input("""{"app": true, "name": "Golf Club"}"""));
        Assert.Equal("done", made.Outcome);
        Assert.Contains(made.Notices, n => n.StartsWith("Made the app Golf Club (golf-club)", StringComparison.Ordinal));
        Assert.Equal("golf-club", Assert.Single(made.Report!.Apps).Id);
        Assert.Contains("owner: \"Owner\"", File.ReadAllText(Path.Combine(server.Settings.Repository, "apps", "golf-club", "app.md")), StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("status", """{"extra": 1}""", "input-unknown")]
    [InlineData("project.create", """{"name": 5}""", "input-type")]
    [InlineData("project.create", """{"name": ""}""", "input-too-short")]
    [InlineData("project.create", """{"app": "yes"}""", "input-type")]
    [InlineData("status", "[]", "input-not-object")]
    [InlineData("profile.set", """{"why": "w"}""", "input-missing")]
    [InlineData("profile.set", """{"profile": ""}""", "input-too-short")]
    [InlineData("change.request", """{"why": "w", "affects": ["a.md"], "gate": "g"}""", "input-missing")]
    [InlineData("change.request", """{"title": "t", "why": "w", "affects": "a.md", "gate": "g"}""", "input-type")]
    [InlineData("change.request", """{"title": "t", "why": "w", "affects": [], "gate": "g"}""", "input-too-short")]
    [InlineData("change.request", """{"title": "t", "why": "w", "affects": [5], "gate": "g"}""", "input-type")]
    [InlineData("log.query", """{"record": "rule"}""", "input-not-allowed")]
    [InlineData("log.query", """{"id": "1"}""", "input-not-allowed")]
    [InlineData("log.query", """{"id": "0001\n"}""", "input-not-allowed")]
    public void Input_that_doesnt_meet_the_schema_is_refused_as_usage(string tool, string input, string code)
    {
        var result = server.Call("mcp", owner, tool, Input(input));

        Assert.Equal("usage", result.Outcome);
        Assert.Equal(code, result.Problems.First().Code);
    }

    [Fact]
    public void The_profile_is_set_up_through_chat_then_changed_only_by_proposing_a_change()
    {
        Assert.Equal("done", server.Call("mcp", owner, "project.create", Input("""{"name": "Example Suite"}""")).Outcome);
        Governance.ChangeControlTests.WriteGate(server.Settings.Repository, "approve-suite-change");
        static string Profile(string storage) => JsonSerializer.Serialize(new Dictionary<string, string>
        {
            ["profile"] = $"---\nformat: profile/2\ninterview: \"setup\"\nowner-type: \"individual\"\nowner: \"Owner\"\nadapters:\n  storage: \"{storage}\"\nprofile-changes:\n  needs-approval: false\n---\n# Profile\n",
        });

        var setUp = server.Call("mcp", owner, "profile.set", Input(Profile("example/plain-files")));
        Assert.Equal("done", setUp.Outcome);
        Assert.Equal(ProfileState.SetUp, PlaceholderProfileInterview.StateOf(server.Settings.Repository));

        var invalid = server.Call("mcp", owner, "profile.set", Input("""{"profile": "---\nformat: profile/2\n---\n"}"""));
        Assert.Equal("refused", invalid.Outcome);

        // Even when the profile needs no approval, chat only proposes.
        var proposed = server.Call("http", owner, "profile.set", Input(Profile("example/cloud-files")));
        Assert.Equal("done", proposed.Outcome);
        Assert.Equal(("proposed", "Owner"), (proposed.Change!.Status, proposed.Change.RequestedBy));
        Assert.Equal(["The storage adapter changes from example/plain-files to example/cloud-files."], proposed.ProfileChanges);
        Assert.Contains("example/plain-files", File.ReadAllText(Path.Combine(server.Settings.Repository, "profile.md")), StringComparison.Ordinal);
    }

    [Fact]
    public void A_change_requested_through_chat_is_recorded_for_the_caller_and_found_by_querying_the_log()
    {
        Directory.CreateDirectory(server.Settings.Repository);
        Governance.ChangeControlTests.WriteGate(server.Settings.Repository);

        var requested = server.Call("http", owner, "change.request", Input("""
            {"title": "Turn on the review rule", "why": "Mistakes went out.", "affects": ["rules/review.md", "profile.md"], "gate": "approve-example-change", "draftedBy": "example-writer"}
            """));
        var queried = server.Call("mcp", owner, "log.query", Input("""{"record": "change", "id": "0001"}"""));

        Assert.Equal("done", requested.Outcome);
        Assert.Equal(("0001", "proposed", "Owner", "example-writer"), (requested.Change!.Id, requested.Change.Status, requested.Change.RequestedBy, requested.Change.DraftedBy));
        Assert.Equal("done", queried.Outcome);
        var entry = Assert.Single(queried.Entries!);
        Assert.Equal(("0001", "proposed", "example-writer"), (entry.Id, entry.Event, entry.By));
        using var json = JsonDocument.Parse(ToolServer.Json(queried));
        Assert.Equal("Turn on the review rule", json.RootElement.GetProperty("entries")[0].GetProperty("title").GetString());
        using var change = JsonDocument.Parse(ToolServer.Json(requested));
        Assert.Equal("rules/review.md", change.RootElement.GetProperty("change").GetProperty("affects")[0].GetString());
    }

    [Fact]
    public void Decisions_are_found_by_querying_the_log_through_chat()
    {
        Directory.CreateDirectory(server.Settings.Repository);
        Governance.ChangeControlTests.WriteGate(server.Settings.Repository);
        var control = new global::Quorfee.Core.Governance.ChangeControl(server.Settings.Repository);
        control.ProposeDecision(new("Plain text", Governance.ChangeControlTests.Gate, "example-writer"));
        control.DecideDecision("0001", "accepted", "Owner");

        var queried = server.Call("mcp", owner, "log.query", Input("""{"record": "decision"}"""));

        Assert.Equal("done", queried.Outcome);
        Assert.Equal(["proposed", "accepted"], queried.Entries!.Select(e => e.Event));
    }

    [Fact]
    public void A_log_that_doesnt_verify_is_reported_by_the_query()
    {
        Directory.CreateDirectory(Path.Combine(server.Settings.Repository, "changes"));
        File.WriteAllText(Path.Combine(server.Settings.Repository, "changes", "0001-unlogged.md"), "---\nformat: change/1\n---\n");

        var queried = server.Call("mcp", owner, "log.query", Input("{}"));

        Assert.Equal("problems", queried.Outcome);
        Assert.Contains(queried.Problems, p => p.Path == "changes/0001-unlogged.md");
    }

    [Fact]
    public void A_tool_quorfee_doesnt_have_is_named_none()
    {
        var result = server.Call("mcp", owner, "no.such", Input("{}"));

        Assert.Equal("none", result.Tool);
        Assert.Equal("no-such-tool", result.Problems.Single().Code);
        Assert.Equal("none", server.Call("mcp", null, "no.such", Input("{}")).Tool);
    }

    [Fact]
    public void A_result_names_no_runtime_and_meets_the_schema_s_shape()
    {
        var json = ToolServer.Json(server.Call("mcp", owner, "status", Input("{}")));
        using var document = JsonDocument.Parse(json);
        var root = document.RootElement;

        Assert.Equal("tool-server/1", root.GetProperty("format").GetString());
        foreach (var required in ToolContract.ResultSchema.GetProperty("required").EnumerateArray())
        {
            Assert.True(root.TryGetProperty(required.GetString()!, out _));
        }

        Assert.DoesNotContain(".NET", json, StringComparison.Ordinal);
        Assert.DoesNotContain("Exception", json, StringComparison.Ordinal);
    }

    private McpServer Mcp(string? token) => new(server, token, "0.0.0-test");

    private static JsonElement Answer(McpServer mcp, string message)
    {
        using var document = JsonDocument.Parse(mcp.Handle(message)!);
        return document.RootElement.Clone();
    }

    [Theory]
    [InlineData("2025-06-18", "2025-06-18")]
    [InlineData("2024-11-05", "2024-11-05")]
    [InlineData("1999-01-01", "2025-06-18")]
    public void Initialize_agrees_a_version_and_needs_no_caller(string asked, string agreed)
    {
        var answer = Answer(Mcp(null), """{"jsonrpc": "2.0", "id": 1, "method": "initialize", "params": {"protocolVersion": """ + JsonSerializer.Serialize(asked) + """, "capabilities": {}, "clientInfo": {"name": "test", "version": "1"}}}""");

        var result = answer.GetProperty("result");
        Assert.Equal(agreed, result.GetProperty("protocolVersion").GetString());
        Assert.Equal("quorfee", result.GetProperty("serverInfo").GetProperty("name").GetString());
        Assert.True(result.GetProperty("capabilities").TryGetProperty("tools", out _));
    }

    [Fact]
    public void Listing_and_calling_need_the_owner()
    {
        const string list = """{"jsonrpc": "2.0", "id": 2, "method": "tools/list"}""";
        const string call = """{"jsonrpc": "2.0", "id": 3, "method": "tools/call", "params": {"name": "status", "arguments": {}}}""";

        Assert.Equal(-32001, Answer(Mcp(null), list).GetProperty("error").GetProperty("code").GetInt32());
        Assert.Equal(-32001, Answer(Mcp("qft_nope"), call).GetProperty("error").GetProperty("code").GetInt32());
        var refused = Answer(Mcp(other), call).GetProperty("error");
        Assert.Equal(-32003, refused.GetProperty("code").GetInt32());
        Assert.Equal("forbidden", refused.GetProperty("data").GetProperty("outcome").GetString());

        var tools = Answer(Mcp(owner), list).GetProperty("result").GetProperty("tools");
        Assert.Equal(7, tools.GetArrayLength());
        Assert.All(tools.EnumerateArray(), t => Assert.True(t.TryGetProperty("inputSchema", out _)));
    }

    [Fact]
    public void A_call_returns_the_result_as_text_and_from_2025_06_18_as_structured_content()
    {
        var mcp = Mcp(owner);
        Answer(mcp, """{"jsonrpc": "2.0", "id": 1, "method": "initialize", "params": {"protocolVersion": "2024-11-05"}}""");
        var old = Answer(mcp, """{"jsonrpc": "2.0", "id": "a", "method": "tools/call", "params": {"name": "status"}}""").GetProperty("result");
        Assert.False(old.TryGetProperty("structuredContent", out _));
        Assert.True(old.GetProperty("isError").GetBoolean());
        using (var text = JsonDocument.Parse(old.GetProperty("content")[0].GetProperty("text").GetString()!))
        {
            Assert.Equal("problems", text.RootElement.GetProperty("outcome").GetString());
        }

        var listed = Answer(mcp, """{"jsonrpc": "2.0", "id": 2, "method": "tools/list"}""").GetProperty("result").GetProperty("tools")[0];
        Assert.False(listed.TryGetProperty("outputSchema", out _));

        Answer(mcp, """{"jsonrpc": "2.0", "id": 3, "method": "initialize", "params": {"protocolVersion": "2025-06-18"}}""");
        var made = Answer(mcp, """{"jsonrpc": "2.0", "id": 4, "method": "tools/call", "params": {"name": "project.create", "arguments": {"name": "Example Suite"}}}""");
        Assert.Equal("a", Answer(mcp, """{"jsonrpc": "2.0", "id": "a", "method": "ping"}""").GetProperty("id").GetString());
        var structured = made.GetProperty("result").GetProperty("structuredContent");
        Assert.Equal("done", structured.GetProperty("outcome").GetString());
        Assert.False(made.GetProperty("result").GetProperty("isError").GetBoolean());
        Assert.True(Answer(mcp, """{"jsonrpc": "2.0", "id": 5, "method": "tools/list"}""").GetProperty("result").GetProperty("tools")[0].TryGetProperty("outputSchema", out _));
    }

    [Theory]
    [InlineData("not json", -32700)]
    [InlineData("""[{"jsonrpc": "2.0", "id": 1, "method": "ping"}]""", -32600)]
    [InlineData("""{"jsonrpc": "1.0", "id": 1, "method": "ping"}""", -32600)]
    [InlineData("""{"jsonrpc": "2.0", "id": 1, "method": "resources/list"}""", -32601)]
    [InlineData("""{"jsonrpc": "2.0", "id": 1, "method": "tools/call", "params": {"name": "no.such"}}""", -32602)]
    [InlineData("""{"jsonrpc": "2.0", "id": 1, "method": "tools/call", "params": {"name": "status", "arguments": 3}}""", -32602)]
    public void A_message_that_isnt_usable_is_a_json_rpc_error(string message, int code)
    {
        Assert.Equal(code, Answer(Mcp(owner), message).GetProperty("error").GetProperty("code").GetInt32());
    }

    [Fact]
    public void A_notification_and_a_client_s_answer_get_no_answer()
    {
        Assert.Null(Mcp(owner).Handle("""{"jsonrpc": "2.0", "method": "notifications/initialized"}"""));
        Assert.Null(Mcp(owner).Handle("""{"jsonrpc": "2.0", "id": 9, "result": {}}"""));
    }

    [Fact]
    public void Run_answers_each_line_until_the_input_ends()
    {
        var output = new StringWriter();
        Mcp(owner).Run(new StringReader("""
            {"jsonrpc": "2.0", "id": 1, "method": "ping"}

            {"jsonrpc": "2.0", "method": "notifications/initialized"}
            {"jsonrpc": "2.0", "id": 2, "method": "tools/call", "params": {"name": "status"}}
            """), output);

        var lines = output.ToString().Split('\n', StringSplitOptions.RemoveEmptyEntries);
        Assert.Equal(2, lines.Length);
        Assert.All(lines, l => Assert.Equal("2.0", JsonDocument.Parse(l).RootElement.GetProperty("jsonrpc").GetString()));
    }

    private static int FreePort()
    {
        var probe = new TcpListener(IPAddress.Loopback, 0);
        probe.Start();
        var port = ((IPEndPoint)probe.LocalEndpoint).Port;
        probe.Stop();
        return port;
    }

    [Fact]
    public async Task The_http_endpoint_offers_the_same_tools_behind_the_same_gate()
    {
        var port = FreePort();
        using var http = new HttpToolServer(server, port);
        http.Start();
        using var stop = new CancellationTokenSource();
        var running = http.RunAsync(stop.Token);
        using var client = new HttpClient { BaseAddress = new Uri($"http://localhost:{port}/") };

        async Task<(HttpStatusCode Status, JsonElement Body)> Send(HttpMethod method, string path, string? token, string? body = null)
        {
            using var request = new HttpRequestMessage(method, path);
            if (token is not null)
            {
                request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
            }

            request.Content = new StringContent(body ?? "", Encoding.UTF8, "application/json");
            using var response = await client.SendAsync(request);
            using var document = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
            return (response.StatusCode, document.RootElement.Clone());
        }

        try
        {
            var (status, body) = await Send(HttpMethod.Get, "tools", null);
            Assert.Equal(HttpStatusCode.Unauthorized, status);
            Assert.Equal("unauthenticated", body.GetProperty("outcome").GetString());

            (status, body) = await Send(HttpMethod.Post, "tools/status", other);
            Assert.Equal(HttpStatusCode.Forbidden, status);
            Assert.Equal("forbidden", body.GetProperty("outcome").GetString());

            (status, body) = await Send(HttpMethod.Get, "tools", owner);
            Assert.Equal(HttpStatusCode.OK, status);
            Assert.Equal(7, body.GetProperty("tools").GetArrayLength());

            (status, body) = await Send(HttpMethod.Post, "tools/project.create", owner, """{"name": "Example Suite"}""");
            Assert.Equal(HttpStatusCode.OK, status);
            Assert.Equal("done", body.GetProperty("outcome").GetString());

            (status, body) = await Send(HttpMethod.Post, "tools/status", owner);
            Assert.Equal(HttpStatusCode.OK, status);
            Assert.Equal("done", body.GetProperty("outcome").GetString());

            Assert.Equal(HttpStatusCode.BadRequest, (await Send(HttpMethod.Post, "tools/status", owner, "not json")).Status);
            Assert.Equal(HttpStatusCode.BadRequest, (await Send(HttpMethod.Post, "tools/status", owner, """{"x": 1}""")).Status);
            Assert.Equal(HttpStatusCode.NotFound, (await Send(HttpMethod.Post, "tools/no.such", owner, "{}")).Status);
            Assert.Equal(HttpStatusCode.MethodNotAllowed, (await Send(HttpMethod.Get, "tools/status", owner)).Status);
            Assert.Equal(HttpStatusCode.NotFound, (await Send(HttpMethod.Get, "elsewhere", owner)).Status);

            // The server refuses an oversized body from its Content-Length, without reading it, so a client still
            // sending one can find the connection closed under it. Send the headers alone and read the answer.
            using (var raw = new TcpClient())
            {
                await raw.ConnectAsync("localhost", port, TestContext.Current.CancellationToken);
                var stream = raw.GetStream();
                var head = $"POST /tools/status HTTP/1.1\r\nHost: localhost:{port}\r\nAuthorization: Bearer {owner}\r\nContent-Type: application/json\r\nContent-Length: {HttpToolServer.MaxBody + 1}\r\n\r\n";
                await stream.WriteAsync(Encoding.ASCII.GetBytes(head), TestContext.Current.CancellationToken);
                using var reader = new StreamReader(stream, Encoding.ASCII);
                Assert.StartsWith("HTTP/1.1 413", await reader.ReadLineAsync(TestContext.Current.CancellationToken), StringComparison.Ordinal);
            }
        }
        finally
        {
            stop.Cancel();
            await running;
        }

        Assert.Contains(LogLines(), l => l.Contains("\"transport\":\"http\"", StringComparison.Ordinal) && l.Contains("\"decision\":\"forbidden\"", StringComparison.Ordinal));
    }
}
