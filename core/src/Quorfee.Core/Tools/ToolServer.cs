// SPDX-FileCopyrightText: 2026 David Billingham (Quorfee)
//
// SPDX-License-Identifier: MPL-2.0

using System.Text;
using System.Text.Json;
using Quorfee.Core.Apps;
using Quorfee.Core.Governance;
using Quorfee.Core.Profiles;
using Quorfee.Core.Repositories;
using Quorfee.Core.Suites;

namespace Quorfee.Core.Tools;

/// <summary>What a tool call returned, ready to write as a tool-server/1 result.</summary>
public sealed record ToolResult(string Tool, string Outcome)
{
    public SuiteReport? Report { get; init; }

    public string? ProfileText { get; init; }

    public ChangeRecord? Change { get; init; }

    public IReadOnlyList<string>? ProfileChanges { get; init; }

    public IReadOnlyList<LogEntry>? Entries { get; init; }

    public IReadOnlyDictionary<string, string>? Titles { get; init; }

    public IReadOnlyList<SuiteProblem> Problems { get; init; } = [];

    public IReadOnlyList<string> Notices { get; init; } = [];

    /// <summary>The tool's name when it is one Quorfee has, and <c>none</c> otherwise, as the result's schema allows.</summary>
    public static string ToolOf(string name) => ToolContract.Find(name) is null ? "none" : name;
}

/// <summary>Where the tool server works, and where it keeps what it needs.</summary>
/// <param name="Repository">The one suite repository every tool works on.</param>
/// <param name="DefaultBundle">The bundle release that <c>project.create</c> installs: the one beside quorfee.</param>
/// <param name="Callers">The caller tokens.</param>
/// <param name="Log">The access log.</param>
/// <param name="FailureLogDirectory">Where the detail of an unexpected failure is written.</param>
public sealed record ToolServerSettings(string Repository, string DefaultBundle, CallerStore Callers, AccessLog Log, string FailureLogDirectory)
{
    /// <summary>Where the installed adapters are: the adapters folder beside quorfee. None when empty.</summary>
    public string Adapters { get; init; } = "";
}

/// <summary>
/// The tool server's tools (contracts/tool-server, M1-04), behind the one gate every call passes: the caller is
/// authenticated, the authorisation hook decides, and the call is logged, before any tool runs. The ways in, the
/// Model Context Protocol and the HTTP endpoint, only carry calls to and from here.
/// </summary>
public sealed class ToolServer
{
    public ToolServer(ToolServerSettings settings)
    {
        Settings = settings;
    }

    public ToolServerSettings Settings { get; }

    /// <summary>
    /// Authenticates the caller and asks the authorisation hook, before anything else is read or run. A refusal is
    /// logged and returned, to be sent as it is; null means the request may go on. With
    /// <paramref name="logAllowed"/>, an allowed request is logged here too; otherwise <see cref="Run"/> logs it.
    /// </summary>
    /// <param name="transport"><c>mcp</c> or <c>http</c>.</param>
    /// <param name="token">The caller's token, if any.</param>
    /// <param name="request">What is asked, as the access log names it.</param>
    /// <param name="tool">The tool asked for, or <c>none</c> for a request that isn't a tool call.</param>
    /// <param name="logAllowed">Whether to log the request here when it is allowed.</param>
    /// <param name="caller">The authenticated caller, or null.</param>
    public ToolResult? Admit(string transport, string? token, string request, string tool, bool logAllowed, out Caller? caller)
    {
        caller = Settings.Callers.Authenticate(token);
        var decision = ToolAuthorisation.Decide(caller, tool);
        if (decision != ToolDecision.Allowed || logAllowed)
        {
            Settings.Log.Write(transport, caller, request, decision);
        }

        return Refusal(decision, ToolResult.ToolOf(tool));
    }

    /// <summary>Runs a tool for a caller <see cref="Admit"/> allowed, and logs the call with its outcome.</summary>
    public ToolResult Run(string transport, Caller caller, string request, string tool, JsonElement input)
    {
        var result = Run(tool, input, caller);
        Settings.Log.Write(transport, caller, request, ToolDecision.Allowed, result.Outcome);
        return result;
    }

    /// <summary>Logs an allowed request that ended before its tool could run, such as one whose body wasn't JSON.</summary>
    public void LogEnded(string transport, Caller caller, string request, ToolResult result) =>
        Settings.Log.Write(transport, caller, request, ToolDecision.Allowed, result.Outcome);

    /// <summary>
    /// Calls a tool for whoever <paramref name="token"/> belongs to: authenticates, authorises and logs, then runs it.
    /// </summary>
    public ToolResult Call(string transport, string? token, string tool, JsonElement input)
    {
        var request = $"tools/call {tool}";
        return Admit(transport, token, request, tool, logAllowed: false, out var caller) ?? Run(transport, caller!, request, tool, input);
    }

    private static ToolResult? Refusal(ToolDecision decision, string tool) => decision switch
    {
        ToolDecision.Unauthenticated => new(tool, "unauthenticated")
        {
            Problems = [new("not-authenticated", null, "This call has no caller token, or one Quorfee doesn't know. quorfee token --name <name> makes one.")],
        },
        ToolDecision.Forbidden => new(tool, "forbidden")
        {
            Problems = [new("not-owner", null, "Only the owner may use Quorfee's tools until roles are in place.")],
        },
        _ => null,
    };

    private ToolResult Run(string tool, JsonElement input, Caller caller)
    {
        var definition = ToolContract.Find(tool);
        if (definition is null)
        {
            return new("none", "usage") { Problems = [new("no-such-tool", null, $"Quorfee has no tool named \"{tool}\".")] };
        }

        var problems = InputCheck.Check(input, definition.InputSchema);
        if (problems.Count > 0)
        {
            return new(tool, "usage") { Problems = problems };
        }

        try
        {
            return tool switch
            {
                "status" => Status(),
                "project.create" => CreateProject(input, caller),
                "profile.get" => GetProfile(),
                "profile.set" => SetProfile(input, caller),
                "requirements.draft" => NotAvailable(tool, "Drafting requirements isn't available in this version. It comes with requirements drafting."),
                "change.request" => RequestChange(input, caller),
                "log.query" => QueryLog(input),
                _ => throw new InvalidOperationException($"The contract names a tool, {tool}, that this server can't run."),
            };
        }
        catch (Exception e)
        {
            var log = WriteFailureLog(e);
            return new(tool, "error")
            {
                Problems = [new("unexpected-failure", log, log is null
                    ? "The tool stopped because of an unexpected failure, and no log of it could be written."
                    : $"The tool stopped because of an unexpected failure. The details are in {log}.")],
            };
        }
    }

    private static ToolResult NotAvailable(string tool, string message) =>
        new(tool, "not-available") { Problems = [new("not-available", null, message)] };

    private ToolResult Status()
    {
        var report = new SuiteRepository(Settings.Repository, Installed([])).Status();
        return From("status", report);
    }

    // The repository adapters installed beside quorfee.
    private IReadOnlyList<InstalledAdapter> Installed(List<string> notices) =>
        Settings.Adapters.Length == 0 ? [] : InstalledAdapters.Find(Settings.Adapters, notices);

    // Makes the server's folder a suite, provisioned through the free, local repository adapter installed beside
    // quorfee (M2-07.R2); or, with app, an app inside the server's suite (M2-07.R3). Either is recorded as made by the
    // caller, as the token names them.
    private ToolResult CreateProject(JsonElement input, Caller caller)
    {
        var notices = new List<string>();
        var installed = Installed(notices);
        if (input.TryGetProperty("app", out var app) && app.ValueKind == JsonValueKind.True)
        {
            return CreateApp(input, caller, new SuiteRepository(Settings.Repository, installed), notices);
        }

        var repository = new SuiteRepository(Settings.Repository, installed);
        if (!Directory.Exists(Settings.DefaultBundle))
        {
            return new("project.create", "refused")
            {
                Problems = [new("no-bundle", Settings.DefaultBundle, $"No bundle release was found beside quorfee, at {Settings.DefaultBundle}.")],
            };
        }

        var name = input.TryGetProperty("name", out var n) ? n.GetString()! : Path.GetFileName(repository.Root.TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar));
        if (name.Length == 0)
        {
            return new("project.create", "refused") { Problems = [new("name-needed", null, "The suite needs a name. Give one as `name`.")] };
        }

        var id = input.TryGetProperty("id", out var i) ? i.GetString()! : SuiteDescription.IdFrom(name);
        if (id is null)
        {
            return new("project.create", "refused")
            {
                Problems = [new("id-needed", null, $"No id can be made from the name \"{name}\". Give one as `id`, such as \"my-suite\".")],
            };
        }

        var choiceProblems = new List<SuiteProblem>();
        var adapter = InstalledAdapters.Choose(installed, null, choiceProblems, notices);
        if (choiceProblems.Count > 0)
        {
            return new("project.create", "refused") { Problems = choiceProblems, Notices = notices };
        }

        var report = repository.Init(Settings.DefaultBundle, name, id, new PlaceholderProfileInterview(), adapter, RepositoryActor.Person(caller.Name));
        return From("project.create", report.Outcome == SuiteOutcome.Done ? report with { Notices = [.. notices, .. report.Notices] } : report);
    }

    private static ToolResult CreateApp(JsonElement input, Caller caller, SuiteRepository suite, List<string> notices)
    {
        var name = input.TryGetProperty("name", out var n) ? n.GetString()! : "";
        if (name.Length == 0)
        {
            return new("project.create", "refused") { Problems = [new("name-needed", null, "The app needs a name. Give one as `name`.")] };
        }

        var id = input.TryGetProperty("id", out var i) ? i.GetString()! : SuiteDescription.IdFrom(name);
        if (id is null)
        {
            return new("project.create", "refused")
            {
                Problems = [new("id-needed", null, $"No id can be made from the name \"{name}\". Give one as `id`, such as \"my-app\".")],
            };
        }

        var step = AppRepositories.MakeInSuite(suite, name, id, RepositoryActor.Person(caller.Name));
        if (step.App is not { } made)
        {
            return From("project.create", suite.Report(step.Outcome, null, step.Problems, step.Notices));
        }

        return From("project.create", suite.Report(SuiteOutcome.Done, null, [], [$"Made the app {made.Name} ({made.Id}) inside the suite, in {AppContract.AppsFolder}/{made.Id}/, on suite version {made.SuiteVersion}.", .. notices, .. step.Notices]));
    }

    // Sets up the profile from the interview answered in chat, or proposes a change to it, as the caller (M2-02.T2).
    // A change is only proposed: deciding through chat waits for the hook's checks (contract decision 9).
    private ToolResult SetProfile(JsonElement input, Caller caller)
    {
        var document = input.GetProperty("profile").GetString()!;
        var why = input.TryGetProperty("why", out var w) ? w.GetString() : null;
        var found = new List<string>();
        var suite = new SuiteRepository(Settings.Repository, Installed(found));
        var by = RepositoryActor.Person(caller.Name);
        if (PlaceholderProfileInterview.StateOf(Settings.Repository) != ProfileState.SetUp)
        {
            var report = suite.AnswerInterview(new GivenProfile(document), by);
            var result = From("profile.set", report);
            return report.Outcome == SuiteOutcome.Unchanged
                ? result with { Outcome = "refused", Problems = [new("profile-not-valid", PlaceholderProfileInterview.FileName, string.Join(" ", report.Notices.Take(report.Notices.Count - 1)))], Notices = found }
                : result with { Notices = [.. found, .. result.Notices] };
        }

        var step = ProfileChanges.Propose(suite, document, false, new Dictionary<string, string>(), why, by, approveAtOnce: false);
        return new("profile.set", step.Outcome switch
        {
            SuiteOutcome.Done => "done",
            SuiteOutcome.Unchanged => "done",
            SuiteOutcome.Refused => "refused",
            _ => "failed",
        })
        {
            Change = step.Change,
            ProfileChanges = step.Changes,
            Problems = step.Problems,
            Notices = [.. found, .. step.Notices],
        };
    }

    // The caller is whoever asks for the Change, as the token names them.
    private ToolResult RequestChange(JsonElement input, Caller caller)
    {
        static string? Text(JsonElement input, string name) => input.TryGetProperty(name, out var value) ? value.GetString() : null;
        static string[] Items(JsonElement input, string name) =>
            input.TryGetProperty(name, out var value) ? [.. value.EnumerateArray().Select(v => v.GetString()!)] : [];

        var found = new List<string>();
        var control = StepRecorders.Control(Settings.Repository, Installed(found), out var refusal);
        if (control is null)
        {
            return new("change.request", "refused") { Problems = [refusal!], Notices = found };
        }

        var step = control.Propose(new ChangeRequest(
            Text(input, "title")!,
            Text(input, "why")!,
            Items(input, "affects"),
            Text(input, "gate")!,
            caller.Name,
            Text(input, "draftedBy"),
            Items(input, "buildsOn"),
            Text(input, "body")));
        return new("change.request", step.Outcome switch
        {
            SuiteOutcome.Done => "done",
            SuiteOutcome.Refused => "refused",
            _ => "failed",
        })
        {
            Change = step.Change,
            Problems = step.Problems,
            Notices = [.. found, .. step.Notices],
        };
    }

    private ToolResult QueryLog(JsonElement input)
    {
        var record = input.TryGetProperty("record", out var r) ? r.GetString() : null;
        var id = input.TryGetProperty("id", out var i) ? i.GetString() : null;
        var query = new ChangeControl(Settings.Repository).Query(record, id);
        return new("log.query", query.Outcome == SuiteOutcome.Done ? "done" : "problems")
        {
            Entries = query.Entries,
            Titles = query.Titles,
            Problems = query.Problems,
        };
    }

    private ToolResult GetProfile()
    {
        var repository = new SuiteRepository(Settings.Repository);
        var report = repository.Report(SuiteOutcome.Done, null, [], []);
        if (report.Suite is null)
        {
            return new("profile.get", "refused")
            {
                Problems = [new("not-a-suite", SuiteContract.FileName, $"There is no readable {SuiteContract.FileName} here, so this folder isn't a suite repository. The project.create tool makes it one.")],
            };
        }

        var file = Path.Combine(repository.Root, PlaceholderProfileInterview.FileName);
        return new("profile.get", "done")
        {
            Report = report with { Bundle = null },
            ProfileText = File.Exists(file) ? File.ReadAllText(file) : null,
            Notices = report.Profile == ProfileState.SetUp ? [] : [SuiteRepository.ProfileNotSetUp],
        };
    }

    private static ToolResult From(string tool, SuiteReport report) => new(tool, report.Outcome switch
    {
        SuiteOutcome.Done or SuiteOutcome.Unchanged => "done",
        SuiteOutcome.Problems => "problems",
        SuiteOutcome.Refused => "refused",
        _ => "failed",
    })
    {
        Report = report,
        Problems = report.Problems,
        Notices = report.Notices,
    };

    /// <summary>Writes the detail of an unexpected failure to a log, and returns its path, or null if it can't.</summary>
    public string? WriteFailureLog(Exception e)
    {
        try
        {
            Directory.CreateDirectory(Settings.FailureLogDirectory);
            var path = Path.Combine(Settings.FailureLogDirectory, $"quorfee-serve-{DateTime.UtcNow:yyyyMMdd-HHmmss}-{Environment.ProcessId}.log");
            File.WriteAllText(path, e.ToString());
            return path;
        }
        catch (Exception logFailure) when (logFailure is IOException or UnauthorizedAccessException)
        {
            return null;
        }
    }

    /// <summary>The result as one JSON object, as the tool server contract's schema says.</summary>
    public static string Json(ToolResult result, bool indented = false)
    {
        using var stream = new MemoryStream();
        using (var w = Writer(stream, indented))
        {
            WriteResult(w, result);
        }

        return Encoding.UTF8.GetString(stream.ToArray());
    }

    /// <summary>A JSON writer that leaves text as it is, rather than escaping every character outside ASCII.</summary>
    public static Utf8JsonWriter Writer(Stream stream, bool indented = false) =>
        new(stream, new JsonWriterOptions { Indented = indented, Encoder = System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping });

    public static void WriteResult(Utf8JsonWriter w, ToolResult result)
    {
        w.WriteStartObject();
        w.WriteString("format", ToolContract.Format);
        w.WriteString("tool", result.Tool);
        w.WriteString("outcome", result.Outcome);
        var report = result.Report;
        if (report?.Suite is { } suite)
        {
            w.WriteStartObject("suite");
            w.WriteString("id", suite.Id);
            w.WriteString("name", suite.Name);
            w.WriteString("version", suite.Version);
            w.WriteEndObject();
        }

        if (report?.Bundle is { } bundle)
        {
            w.WriteStartObject("bundle");
            w.WriteString("id", bundle.Id);
            w.WriteString("version", bundle.Version.Text);
            w.WriteString("integrity", bundle.Integrity);
            w.WriteBoolean("valid", report.BundleValid);
            w.WriteBoolean("canRollBack", report.CanRollBack);
            w.WriteEndObject();
        }

        if (report?.Profile is { } profile)
        {
            w.WriteString("profile", profile switch { ProfileState.SetUp => "set-up", ProfileState.NotSetUp => "not-set-up", _ => "missing" });
        }

        if (result.ProfileText is { } text)
        {
            w.WriteString("profileText", text);
        }

        if (result.Change is { } change)
        {
            w.WritePropertyName("change");
            GovernanceJson.WriteChange(w, change);
        }

        if (result.ProfileChanges is { } profileChanges)
        {
            w.WriteStartArray("profileChanges");
            foreach (var sentence in profileChanges)
            {
                w.WriteStringValue(sentence);
            }

            w.WriteEndArray();
        }

        if (result.Entries is { } entries)
        {
            w.WritePropertyName("entries");
            GovernanceJson.WriteEntries(w, entries, result.Titles ?? new Dictionary<string, string>());
        }

        w.WriteStartArray("problems");
        foreach (var problem in result.Problems)
        {
            w.WriteStartObject();
            w.WriteString("code", problem.Code);
            if (problem.Path is not null)
            {
                w.WriteString("path", problem.Path);
            }

            w.WriteString("message", problem.Message);
            w.WriteEndObject();
        }

        w.WriteEndArray();
        w.WriteStartArray("notices");
        foreach (var notice in result.Notices)
        {
            w.WriteStringValue(notice);
        }

        w.WriteEndArray();
        w.WriteEndObject();
    }

    /// <summary>Writes the tools as a JSON array, each with its schemas, as both ways in list them.</summary>
    /// <param name="w">Where to write.</param>
    /// <param name="withOutputSchema">Whether to give each tool's output schema as well as its input schema.</param>
    public static void WriteTools(Utf8JsonWriter w, bool withOutputSchema)
    {
        w.WriteStartArray();
        foreach (var tool in ToolContract.Tools)
        {
            w.WriteStartObject();
            w.WriteString("name", tool.Name);
            w.WriteString("title", tool.Title);
            w.WriteString("description", tool.Description);
            w.WritePropertyName("inputSchema");
            tool.InputSchema.WriteTo(w);
            if (withOutputSchema)
            {
                w.WritePropertyName("outputSchema");
                ToolContract.ResultSchema.WriteTo(w);
            }

            w.WriteEndObject();
        }

        w.WriteEndArray();
    }
}
