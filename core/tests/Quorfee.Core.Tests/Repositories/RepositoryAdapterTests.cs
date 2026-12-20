// SPDX-FileCopyrightText: 2026 David Billingham (Quorfee)
//
// SPDX-License-Identifier: MPL-2.0

using System.Text;
using System.Text.Json.Nodes;
using Quorfee.Core.Repositories;
using Quorfee.Core.Suites;

namespace Quorfee.Core.Tests.Repositories;

/// <summary>An adapter program that answers from a list, and keeps each request it was sent.</summary>
internal sealed class ScriptedProgram(params string[] responses) : IAdapterProgram
{
    private int _next;

    public List<(string Operation, JsonObject Input, string Folder)> Requests { get; } = [];

    public AdapterResponse Run(string capability, string operation, JsonObject input, string workingFolder)
    {
        Requests.Add((operation, input, workingFolder));
        return ProcessAdapterProgram.Parse(responses[_next++]);
    }
}

public sealed class RepositoryAdapterTests
{
    private const string Declaration = """
        {"capability":"repository","contract":"repository/1",
         "operations":["read","history","record","propose","proposals","accept","withdraw","access","export","import"],
         "runs":"owner-machine",
         "limits":{"access":"none","history-alterable":true,"largest-file-bytes":null,"binary-files":true,"offline":true}}
        """;

    private static RepositoryDeclaration Declared()
    {
        var problems = new List<SuiteProblem>();
        return RepositoryDeclaration.Read(Declaration, "repository.json", problems) ?? throw new InvalidOperationException(string.Join("; ", problems));
    }

    [Fact]
    public void ReadsADeclarationThatMeetsTheContract()
    {
        var declaration = Declared();
        Assert.True(declaration.RunsOnOwnerMachine);
        Assert.Equal("none", declaration.Access);
        Assert.True(declaration.Offline);
        Assert.Equal(10, declaration.Operations.Count);
    }

    [Theory]
    [InlineData("""{"capability":"storage","contract":"repository/1"}""", "adapter-invalid")]
    [InlineData("""{"capability":"repository","contract":"repository/2"}""", "adapter-contract")]
    [InlineData("""{"capability":"repository","contract":"repository/1","operations":["read"],"runs":"hosted","limits":{"access":"none"}}""", "adapter-invalid")]
    [InlineData("not json", "adapter-invalid")]
    public void RefusesADeclarationThatFallsShort(string json, string code)
    {
        var problems = new List<SuiteProblem>();
        Assert.Null(RepositoryDeclaration.Read(json, "repository.json", problems));
        Assert.Equal(code, Assert.Single(problems).Code);
    }

    [Fact]
    public void RecordsAndReadsThroughTheProtocol()
    {
        var program = new ScriptedProgram(
            """{"status":"done","result":{"point":"c1"},"informers":[]}""",
            """{"status":"done","result":{"at":"c1","files":[{"path":"a.md","encoding":"utf-8","content":"hello\n"},{"path":"b.bin","encoding":"base64","content":"AAEC"}]},"informers":[]}""");
        var adapter = new RepositoryAdapter("example/plain", Declared(), program);

        var recorded = adapter.Record("/suite", RepositoryActor.Person("Sam Example"), "Start.", [new("a.md", Encoding.UTF8.GetBytes("hello\n")), new("b.bin", [0xFF, 0x00]), new("gone.md", null)]);
        Assert.True(recorded.Done);
        Assert.Equal("c1", recorded.Value);
        var sent = program.Requests[0].Input;
        Assert.Equal("Sam Example", sent["by"]!["name"]!.GetValue<string>());
        var files = sent["files"]!.AsArray();
        Assert.Equal("utf-8", files[0]!["encoding"]!.GetValue<string>());
        Assert.Equal("base64", files[1]!["encoding"]!.GetValue<string>());
        Assert.Equal("remove", files[2]!["action"]!.GetValue<string>());
        Assert.Equal("/suite", program.Requests[0].Folder);

        var read = adapter.Read("/suite", ["a.md", "b.bin"], at: "c1");
        Assert.Equal("hello\n", Encoding.UTF8.GetString(read.Value!["a.md"]));
        Assert.Equal([0, 1, 2], read.Value["b.bin"]);
        Assert.Equal("c1", program.Requests[1].Input["at"]!.GetValue<string>());
    }

    [Fact]
    public void PassesOnRefusalsAndChoices()
    {
        var program = new ScriptedProgram(
            """{"status":"refused","result":{"reason":"The accepted state has moved on."},"informers":[]}""",
            """{"status":"needs-choice","result":{},"informers":[{"summary":"It can't limit access.","options":[{"choice":"Control the folder","consequence":"Outside Quorfee."}],"recommended":"Control the folder"}]}""");
        var adapter = new RepositoryAdapter("example/plain", Declared(), program);

        var refused = adapter.Record("/suite", RepositoryActor.Person("Sam Example"), "Late.", [new("a.md", [65])], @base: "c0");
        Assert.Equal(AdapterStatus.Refused, refused.Status);
        Assert.Equal("The accepted state has moved on.", refused.Reason);

        var choice = adapter.History("/suite");
        Assert.Equal(AdapterStatus.NeedsChoice, choice.Status);
        var informer = Assert.Single(choice.Informers);
        Assert.Contains("Control the folder", informer.ToString());
    }

    [Theory]
    [InlineData("")]
    [InlineData("not json")]
    [InlineData("""{"status":"finished","result":{}}""")]
    [InlineData("""{"status":"done"}""")]
    [InlineData("""{"status":"needs-choice","result":{},"informers":[]}""")]
    public void AnAnswerTheProtocolDoesNotAllowIsAFailure(string output)
    {
        var response = ProcessAdapterProgram.Parse(output, "a log line\nthe last log line\n");
        Assert.Equal(AdapterStatus.Failed, response.Status);
        Assert.Contains("the last log line", response.Reason, StringComparison.Ordinal);
    }

    [Fact]
    public void AResultTheContractDoesNotAllowIsAFailure()
    {
        var adapter = new RepositoryAdapter("example/plain", Declared(), new ScriptedProgram("""{"status":"done","result":{"changes":"many","proposals":0},"informers":[]}"""));
        var export = adapter.Export("/suite", "/out");
        Assert.Equal(AdapterStatus.Failed, export.Status);
        Assert.Contains("doesn't allow", export.Reason, StringComparison.Ordinal);
    }

    [Fact]
    public void AProgramThatCanNotBeRunFailsPlainly()
    {
        var program = new ProcessAdapterProgram(["quorfee-no-such-program-anywhere"]);
        var response = program.Run("repository", "history", [], Path.GetTempPath());
        Assert.Equal(AdapterStatus.Failed, response.Status);
        Assert.Contains("couldn't be started", response.Reason, StringComparison.Ordinal);
    }

    [Fact]
    public void RunsAProgramOneProcessPerOperation()
    {
        if (OperatingSystem.IsWindows())
        {
            return;
        }

        // A program that reads the request, logs to standard error and answers on standard output.
        var program = new ProcessAdapterProgram(["/bin/sh", "-c", "cat > request.json; echo logged >&2; echo '{\"status\":\"done\",\"result\":{\"changes\":[]},\"informers\":[]}'"]);
        var folder = Directory.CreateTempSubdirectory("quorfee-adapter-").FullName;
        try
        {
            var response = program.Run("repository", "history", new JsonObject { ["limit"] = 1 }, folder);
            Assert.Equal(AdapterStatus.Done, response.Status);
            var request = JsonNode.Parse(File.ReadAllText(Path.Combine(folder, "request.json")))!;
            Assert.Equal("1.0", request["protocol"]!.GetValue<string>());
            Assert.Equal("repository", request["capability"]!.GetValue<string>());
            Assert.Equal("history", request["operation"]!.GetValue<string>());
            Assert.Equal(1, request["input"]!["limit"]!.GetValue<int>());
        }
        finally
        {
            Directory.Delete(folder, recursive: true);
        }
    }
}
