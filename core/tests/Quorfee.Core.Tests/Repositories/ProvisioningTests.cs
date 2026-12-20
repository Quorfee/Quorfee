// SPDX-FileCopyrightText: 2026 David Billingham (Quorfee)
//
// SPDX-License-Identifier: MPL-2.0

using System.Text.Json.Nodes;
using Quorfee.Core.Bundles;
using Quorfee.Core.Repositories;
using Quorfee.Core.Suites;
using Quorfee.Core.Tests.Bundles;

namespace Quorfee.Core.Tests.Repositories;

/// <summary>Finding installed repository adapters, choosing one, and provisioning a suite through it (M2-07.R2).</summary>
public sealed class ProvisioningTests : IDisposable
{
    private readonly Scratch scratch = new();
    private readonly string release;

    public ProvisioningTests()
    {
        release = TestRelease.Write(scratch.Make("release"), "1.0.0");
    }

    public void Dispose() => scratch.Dispose();

    private static string Declaration(string id, bool free = true, string runs = "owner-machine", string own = ".store") => $$$"""
        {"capability":"repository","contract":"repository/1",
         "operations":["read","history","record","propose","proposals","accept","withdraw","access","export","import"],
         "runs":"{{{runs}}}",
         "limits":{"access":"none","history-alterable":true,"largest-file-bytes":null,"binary-files":true,"offline":true},
         "own-folders":["{{{own}}}"],
         "package":{"id":"{{{id}}}","name":"Example {{{id}}}","free":{{{(free ? "true" : "false")}}},"run":[["example-runtime","./adapter"]]}}
        """;

    private string Adapters(params (string Folder, string Json)[] packages)
    {
        var root = scratch.Make("adapters-" + Guid.NewGuid().ToString("N")[..8]);
        foreach (var (folder, json) in packages)
        {
            Directory.CreateDirectory(Path.Combine(root, "repository", folder));
            File.WriteAllText(Path.Combine(root, "repository", folder, RepositoryDeclaration.FileName), json);
        }

        return root;
    }

    [Fact]
    public void FindsTheInstalledRepositoryAdapters()
    {
        var folder = Adapters(("local", Declaration("example/local")), ("broken", "{}"), ("bare", Declaration("example/bare").Replace("\"package\":", "\"not-package\":", StringComparison.Ordinal)));
        var notices = new List<string>();
        var installed = InstalledAdapters.Find(folder, notices);
        var adapter = Assert.Single(installed);
        Assert.Equal("example/local", adapter.Package.Id);
        Assert.Equal([".store"], adapter.Declaration.OwnFolders);
        Assert.True(adapter.FreeAndLocal);
        Assert.Equal(2, notices.Count);
        Assert.Empty(InstalledAdapters.Find(Path.Combine(folder, "nowhere"), notices));
    }

    [Fact]
    public void ResolvesPackageFilesToFullPaths()
    {
        var folder = Adapters(("local", Declaration("example/local")));
        var adapter = InstalledAdapters.Find(folder, []).Single();
        var opened = adapter.Open();
        Assert.Equal("example/local", opened.Id);
        var program = new ProcessAdapterProgram(adapter.Package.Run);
        Assert.Equal("./adapter", program.Ways[0][1]);
    }

    [Fact]
    public void ChoosesTheFreeLocalAdapterWithNoPreference()
    {
        var installed = InstalledAdapters.Find(Adapters(("local", Declaration("example/local")), ("hosted", Declaration("example/hosted", free: false, runs: "hosted"))), []);
        var problems = new List<SuiteProblem>();
        var notices = new List<string>();
        var chosen = InstalledAdapters.Choose(installed, null, problems, notices);
        Assert.Equal("example/local", chosen!.Package.Id);
        Assert.Empty(problems);
        Assert.Contains(notices, n => n.Contains("example/hosted", StringComparison.Ordinal) && n.Contains("hosted", StringComparison.Ordinal));
    }

    [Fact]
    public void ThePreferenceWinsAndMustBeInstalled()
    {
        var installed = InstalledAdapters.Find(Adapters(("local", Declaration("example/local")), ("hosted", Declaration("example/hosted", free: false, runs: "hosted"))), []);
        Assert.Equal("example/hosted", InstalledAdapters.Choose(installed, "example/hosted", [], [])!.Package.Id);
        var problems = new List<SuiteProblem>();
        Assert.Null(InstalledAdapters.Choose(installed, "example/missing", problems, []));
        Assert.Equal("adapter-not-installed", Assert.Single(problems).Code);
    }

    [Fact]
    public void NeverPicksBetweenTwoFreeLocalAdapters()
    {
        var installed = InstalledAdapters.Find(Adapters(("a", Declaration("example/a")), ("b", Declaration("example/b"))), []);
        var problems = new List<SuiteProblem>();
        Assert.Null(InstalledAdapters.Choose(installed, null, problems, []));
        Assert.Equal("adapter-choice", Assert.Single(problems).Code);
    }

    [Fact]
    public void WithNothingInstalledTheOwnerIsTold()
    {
        var notices = new List<string>();
        Assert.Null(InstalledAdapters.Choose([], null, [], notices));
        Assert.Contains("history isn't kept", Assert.Single(notices), StringComparison.Ordinal);
    }

    [Fact]
    public void InitProvisionsThroughTheAdapterAndRecordsEverythingButItsOwnFolder()
    {
        var program = new ScriptedProgram("""{"status":"done","result":{"point":"c1"},"informers":[]}""");
        var adapter = InstalledAdapters.Find(Adapters(("local", Declaration("example/local"))), []).Single() with { Program = program };
        var root = scratch.Make("suite");
        Directory.CreateDirectory(Path.Combine(root, ".store"));
        File.WriteAllText(Path.Combine(root, ".store", "data"), "the adapter's own");

        var repository = new SuiteRepository(root, [adapter]);
        var report = repository.Init(release, "Example", "example", new PlaceholderProfileInterview(), adapter, RepositoryActor.Person("Sam Example"));

        Assert.Equal(SuiteOutcome.Done, report.Outcome);
        Assert.Equal(new SuiteRepositoryAdapter("example/local", "Example example/local", true), report.RepositoryAdapter);
        var profile = File.ReadAllText(Path.Combine(root, "profile.md"));
        Assert.Equal(new Dictionary<string, string> { ["repository"] = "example/local" }, ProfileBindings.Read(profile));
        Assert.Equal(ProfileState.NotSetUp, report.Profile);

        var (operation, input, folder) = Assert.Single(program.Requests);
        Assert.Equal("record", operation);
        Assert.Equal(root, folder);
        Assert.Equal("Sam Example", input["by"]!["name"]!.GetValue<string>());
        var paths = input["files"]!.AsArray().Select(f => f!["path"]!.GetValue<string>()).ToList();
        Assert.Contains("suite.md", paths);
        Assert.Contains("profile.md", paths);
        Assert.Contains($"{BundleContract.InstallFolder}/{BundleContract.ManifestName}", paths);
        Assert.DoesNotContain(paths, p => p.StartsWith(".store", StringComparison.Ordinal));
        Assert.Equal(paths.Order(StringComparer.Ordinal), paths);
    }

    [Fact]
    public void AFailedRecordPutsEverythingBack()
    {
        var program = new ScriptedProgram("""{"status":"failed","result":{"reason":"The disk is full."},"informers":[]}""");
        var adapter = InstalledAdapters.Find(Adapters(("local", Declaration("example/local"))), []).Single() with { Program = program };
        var root = scratch.Make("failed");
        File.WriteAllText(Path.Combine(root, "notes.md"), "the owner's");

        var report = new SuiteRepository(root, [adapter]).Init(release, "Failed", "failed", new PlaceholderProfileInterview(), adapter);

        Assert.Equal(SuiteOutcome.Failed, report.Outcome);
        Assert.Contains("The disk is full.", Assert.Single(report.Problems).Message, StringComparison.Ordinal);
        Assert.Equal(["notes.md"], Directory.EnumerateFileSystemEntries(root).Select(Path.GetFileName));
    }

    [Fact]
    public void InitRefusesToProvisionOverAProfileAlreadyThere()
    {
        var adapter = InstalledAdapters.Find(Adapters(("local", Declaration("example/local"))), []).Single() with { Program = new ScriptedProgram() };
        var root = scratch.Make("has-profile");
        File.WriteAllText(Path.Combine(root, "profile.md"), "# Mine\n");
        var report = new SuiteRepository(root, [adapter]).Init(release, "Mine", "mine", new PlaceholderProfileInterview(), adapter);
        Assert.Equal(SuiteOutcome.Refused, report.Outcome);
        Assert.Contains(report.Problems, p => p.Code == "profile-exists");
    }

    [Fact]
    public void ExportGoesThroughTheAdapter()
    {
        var program = new ScriptedProgram(
            """{"status":"done","result":{"changes":3,"proposals":1},"informers":[]}""",
            """{"status":"refused","result":{"reason":"That folder isn't empty."},"informers":[]}""");
        var adapter = InstalledAdapters.Find(Adapters(("local", Declaration("example/local"))), []).Single() with { Program = program };
        var repository = new SuiteRepository(scratch.Make("export"), [adapter]);

        var done = repository.Export(adapter, "/somewhere/out");
        Assert.Equal(SuiteOutcome.Done, done.Outcome);
        Assert.Contains("3 changes and 1 proposals", Assert.Single(done.Notices), StringComparison.Ordinal);
        Assert.Equal("/somewhere/out", program.Requests[0].Input["to"]!.GetValue<string>());

        var refused = repository.Export(adapter, "/somewhere/out");
        Assert.Equal(SuiteOutcome.Refused, refused.Outcome);
        Assert.Equal("That folder isn't empty.", Assert.Single(refused.Problems).Message);
    }

    [Fact]
    public void ProfileBindingsAreReadAndWritten()
    {
        var only = ProfileBindings.RenderBindingsOnly(new Dictionary<string, string> { ["repository"] = "example/local" });
        Assert.True(ProfileBindings.IsBindingsOnly(only));
        Assert.False(ProfileBindings.IsSetUp(only));
        Assert.Equal("example/local", ProfileBindings.Read(only)["repository"]);

        const string SetUp = "---\nformat: profile/1\ninterview: \"setup\"\nowner-type: \"individual\"\nadapters:\n  repository: \"example/local\"\n  storage: \"example/files\"\nanswers:\n  look-and-feel: \"calm\"\n---\n# Profile\n";
        Assert.True(ProfileBindings.IsSetUp(SetUp));
        Assert.False(ProfileBindings.IsBindingsOnly(SetUp));
        Assert.Equal(new Dictionary<string, string> { ["repository"] = "example/local", ["storage"] = "example/files" }, ProfileBindings.Read(SetUp));
        Assert.Empty(ProfileBindings.Read("# No front matter\n"));
        Assert.False(ProfileBindings.IsBindingsOnly("---\nformat: profile/1\nsomething: \"else\"\n---\n"));
    }

    [Fact]
    public void AProgramIsStartedTheFirstWayThatWorks()
    {
        if (OperatingSystem.IsWindows())
        {
            return;
        }

        var program = new ProcessAdapterProgram([["quorfee-no-such-runtime"], ["/bin/sh", "-c", "cat > /dev/null; echo '{\"status\":\"done\",\"result\":{\"changes\":[]},\"informers\":[]}'"]]);
        Assert.Equal(AdapterStatus.Done, program.Run("repository", "history", new JsonObject(), Path.GetTempPath()).Status);
        Assert.Equal(AdapterStatus.Done, program.Run("repository", "history", new JsonObject(), Path.GetTempPath()).Status);
    }
}
