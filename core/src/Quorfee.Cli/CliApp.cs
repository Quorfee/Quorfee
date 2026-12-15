// SPDX-FileCopyrightText: 2026 David Billingham (Quorfee)
//
// SPDX-License-Identifier: MPL-2.0

using System.Globalization;
using System.Reflection;
using System.Text;
using System.Text.Json;
using Quorfee.Core.Bundles;
using Quorfee.Core.Suites;

namespace Quorfee.Cli;

/// <summary>Where a run of the tool reads from and writes to, so tests can give their own.</summary>
/// <param name="Out">Standard output: results, help and version.</param>
/// <param name="Error">Standard error: usage errors, questions, and where an error's log is.</param>
/// <param name="In">Standard input, for answers to questions.</param>
/// <param name="InputIsTerminal">Whether standard input is a terminal. The tool asks nothing when it isn't.</param>
/// <param name="CurrentDirectory">The folder relative paths are taken from.</param>
/// <param name="DefaultBundle">The bundle release used when no <c>--bundle</c> is given: beside the executable.</param>
/// <param name="LogDirectory">Where the log of an unexpected failure is written.</param>
internal sealed record CliEnvironment(TextWriter Out, TextWriter Error, TextReader In, bool InputIsTerminal, string CurrentDirectory, string DefaultBundle, string LogDirectory);

/// <summary>What a command did, as the command line contract's outcomes and exit codes say.</summary>
internal enum CliOutcome
{
    Done,
    Unchanged,
    Problems,
    Refused,
    Usage,
    Failed,
    NotAvailable,
    Error,
}

/// <summary>The <c>quorfee</c> command line tool (contracts/cli, format cli/1).</summary>
internal static class CliApp
{
    /// <summary>The name of the folder beside the executable that holds the bundle release a package ships.</summary>
    public const string BundleFolder = "bundle";

    public const string GateNotice = "Upgrades will go through the suite's gate as a Change once Quorfee's workflow engine is in place. Until then, upgrade applies the release directly.";

    public static string Version =>
        typeof(CliApp).Assembly.GetCustomAttribute<AssemblyInformationalVersionAttribute>()?.InformationalVersion ?? "0.0.0-dev";

    public static int Run(IReadOnlyList<string> args, CliEnvironment env)
    {
        var line = CommandLine.Parse(args);
        var json = line.Has("json");
        if (line.Has("help"))
        {
            env.Out.Write(Help);
            return 0;
        }

        if (line.Has("version"))
        {
            env.Out.WriteLine($"quorfee {Version}");
            return 0;
        }

        var command = line.Command is not null && CommandLine.Commands.ContainsKey(line.Command) ? line.Command : "none";
        if (line.Error is not null || line.Command is null)
        {
            var message = line.Error ?? "Give a command: init, status, upgrade or chat.";
            return Write(env, json, new Result(command, CliOutcome.Usage) { Problems = [new("usage", null, message)] });
        }

        try
        {
            var result = command switch
            {
                "init" => Init(line, env),
                "status" => Status(line, env),
                "upgrade" => Upgrade(line, env),
                _ => new Result(command, CliOutcome.NotAvailable)
                {
                    Problems = [new("not-available", null, "Chat isn't available in this version of quorfee. It comes with Quorfee's tool server.")],
                },
            };
            return Write(env, json, result);
        }
        catch (Exception e)
        {
            var log = WriteLog(env, e);
            var message = log is null
                ? "quorfee stopped because of an unexpected failure, and couldn't write a log of it."
                : $"quorfee stopped because of an unexpected failure. The details are in {log}.";
            return Write(env, json, new Result(command, CliOutcome.Error) { Problems = [new("unexpected-failure", log, message)] });
        }
    }

    private static Result Init(CommandLine line, CliEnvironment env)
    {
        if (line.Has("app"))
        {
            return new Result("init", CliOutcome.NotAvailable)
            {
                Problems = [new("not-available", null, "Making an app repository from an existing suite isn't available in this version of quorfee. It comes with suite-to-app inheritance.")],
            };
        }

        var repository = new SuiteRepository(RepositoryOf(line, env));
        var bundle = BundleOf(line, env, out var missing);
        if (missing is not null)
        {
            return new Result("init", CliOutcome.Refused) { Problems = [missing] };
        }

        var name = line.Value("name");
        if (name is null)
        {
            var folder = Path.GetFileName(repository.Root.TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar));
            name = folder;
            if (CanAsk(line, env))
            {
                env.Error.Write(folder.Length > 0 ? $"Suite name [{folder}]: " : "Suite name: ");
                var answer = env.In.ReadLine()?.Trim();
                if (!string.IsNullOrEmpty(answer))
                {
                    name = answer;
                }
            }

            if (name.Length == 0)
            {
                return new Result("init", CliOutcome.Refused) { Problems = [new("name-needed", null, "The suite needs a name. Give one with --name.")] };
            }
        }

        var id = line.Value("id") ?? SuiteDescription.IdFrom(name);
        if (id is null)
        {
            return new Result("init", CliOutcome.Refused)
            {
                Problems = [new("id-needed", null, $"No id can be made from the name \"{name}\". Give one with --id, such as --id my-suite.")],
            };
        }

        return From("init", repository.Init(bundle, name, id, new PlaceholderProfileInterview())) with { Repository = repository.Root };
    }

    private static Result Status(CommandLine line, CliEnvironment env) =>
        From("status", new SuiteRepository(RepositoryOf(line, env)).Status());

    private static Result Upgrade(CommandLine line, CliEnvironment env)
    {
        var repository = new SuiteRepository(RepositoryOf(line, env));
        BundleResult step;
        if (line.Has("roll-back"))
        {
            step = repository.Installer.RollBack();
        }
        else
        {
            var bundle = BundleOf(line, env, out var missing);
            if (missing is not null)
            {
                return new Result("upgrade", CliOutcome.Refused) { Problems = [missing] };
            }

            step = line.Has("reinstall") ? repository.Installer.Reinstall(bundle) : repository.Installer.Upgrade(bundle);
        }

        var outcome = step.Outcome switch
        {
            BundleOutcome.Unchanged => SuiteOutcome.Unchanged,
            BundleOutcome.Refused => SuiteOutcome.Refused,
            BundleOutcome.Failed => SuiteOutcome.Failed,
            _ => SuiteOutcome.Done,
        };
        string[] notices = step.Outcome == BundleOutcome.Upgraded ? [GateNotice] : [];
        return From("upgrade", repository.Report(outcome, step.Installed, step.Problems.Select(SuiteProblem.From).ToList(), notices)) with { Step = step.Outcome };
    }

    private static string RepositoryOf(CommandLine line, CliEnvironment env) =>
        Path.GetFullPath(line.Value("repository") ?? ".", env.CurrentDirectory);

    private static string BundleOf(CommandLine line, CliEnvironment env, out SuiteProblem? missing)
    {
        var given = line.Value("bundle");
        var bundle = given is null ? env.DefaultBundle : Path.GetFullPath(given, env.CurrentDirectory);
        missing = Directory.Exists(bundle) ? null : new SuiteProblem(
            "no-bundle",
            bundle,
            given is null
                ? $"No bundle release was found beside quorfee, at {bundle}. Give one with --bundle <folder>."
                : $"There is no bundle release at {bundle}.");
        return bundle;
    }

    private static bool CanAsk(CommandLine line, CliEnvironment env) => env.InputIsTerminal && !line.Has("non-interactive");

    private static Result From(string command, SuiteReport report) => new(command, report.Outcome switch
    {
        SuiteOutcome.Done => CliOutcome.Done,
        SuiteOutcome.Unchanged => CliOutcome.Unchanged,
        SuiteOutcome.Problems => CliOutcome.Problems,
        SuiteOutcome.Refused => CliOutcome.Refused,
        _ => CliOutcome.Failed,
    })
    {
        Report = report,
        Problems = report.Problems,
        Notices = report.Notices,
    };

    private static string? WriteLog(CliEnvironment env, Exception e)
    {
        try
        {
            Directory.CreateDirectory(env.LogDirectory);
            var path = Path.Combine(env.LogDirectory, $"quorfee-{DateTime.UtcNow:yyyyMMdd-HHmmss}-{Environment.ProcessId}.log");
            File.WriteAllText(path, $"quorfee {Version}\n{e}\n");
            return path;
        }
        catch (Exception logFailure) when (logFailure is IOException or UnauthorizedAccessException)
        {
            return null;
        }
    }

    public static int ExitCode(CliOutcome outcome) => outcome switch
    {
        CliOutcome.Done or CliOutcome.Unchanged => 0,
        CliOutcome.Problems or CliOutcome.Refused => 1,
        CliOutcome.Usage => 2,
        CliOutcome.Failed => 3,
        CliOutcome.NotAvailable => 4,
        _ => 5,
    };

    private static int Write(CliEnvironment env, bool json, Result result)
    {
        if (json)
        {
            env.Out.Write(Json(result));
        }
        else if (result.Outcome == CliOutcome.Usage)
        {
            env.Error.WriteLine(result.Problems[0].Message);
            env.Error.WriteLine("quorfee --help lists every command and flag.");
        }
        else
        {
            env.Out.Write(Text(result));
        }

        return ExitCode(result.Outcome);
    }

    internal static string Text(Result result)
    {
        var text = new StringBuilder();
        var report = result.Report;
        var suite = report?.Suite;
        var bundle = report?.Bundle;
        text.AppendLine(result switch
        {
            { Outcome: CliOutcome.Refused } => "Refused. Nothing was changed.",
            { Outcome: CliOutcome.Failed } => "Failed part-way. Everything was put back as it was.",
            { Outcome: CliOutcome.NotAvailable } => "Not available in this version.",
            { Outcome: CliOutcome.Error } => "Stopped by an unexpected failure.",
            { Command: "init" } => $"Made {result.Repository} the suite repository for {suite?.Name} ({suite?.Id}), with bundle {bundle?.Id} {bundle?.Version}.",
            { Command: "upgrade", Step: BundleOutcome.Upgraded } => $"Upgraded the bundle to {bundle?.Id} {bundle?.Version}.",
            { Command: "upgrade", Step: BundleOutcome.RolledBack } => $"Rolled the bundle back to {bundle?.Id} {bundle?.Version}.",
            { Command: "upgrade", Step: BundleOutcome.Reinstalled } => $"Reinstalled bundle {bundle?.Id} {bundle?.Version}.",
            { Command: "upgrade", Outcome: CliOutcome.Unchanged } => $"Bundle {bundle?.Id} {bundle?.Version} is already installed. Nothing was changed.",
            { Command: "status", Outcome: CliOutcome.Done } => "This is a valid suite repository.",
            { Command: "status" } => "This folder has problems as a suite repository.",
            _ => "Done.",
        });

        if (result.Command == "status" && report is not null)
        {
            text.AppendLine(suite is null ? "Suite:     none that can be read" : $"Suite:     {suite.Name} ({suite.Id}), version {suite.Version}");
            text.AppendLine(bundle is null
                ? "Bundle:    none installed that can be read"
                : $"Bundle:    {bundle.Id} {bundle.Version}, {(report.BundleValid ? "valid" : "not valid")}, integrity {bundle.Integrity}");
            text.AppendLine($"Roll back: {(report.CanRollBack ? "possible, to the installation before the last upgrade" : "not possible")}");
            text.AppendLine($"Profile:   {report.Profile switch { ProfileState.SetUp => "set up", ProfileState.NotSetUp => "not set up yet", _ => "missing" }}");
        }

        foreach (var problem in result.Problems)
        {
            text.AppendLine(problem.Path is null ? $"  - {problem.Message}" : $"  - {problem.Message} ({problem.Path})");
        }

        foreach (var notice in result.Notices)
        {
            text.AppendLine($"Note: {notice}");
        }

        return text.ToString();
    }

    internal static string Json(Result result)
    {
        using var stream = new MemoryStream();
        using (var w = new Utf8JsonWriter(stream, new JsonWriterOptions { Indented = true, Encoder = System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping }))
        {
            w.WriteStartObject();
            w.WriteString("format", "cli/1");
            w.WriteString("command", result.Command);
            w.WriteString("outcome", result.Outcome switch
            {
                CliOutcome.NotAvailable => "not-available",
                _ => result.Outcome.ToString().ToLowerInvariant(),
            });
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

        return Encoding.UTF8.GetString(stream.ToArray()) + "\n";
    }

    /// <summary>What a command did, ready to write.</summary>
    internal sealed record Result(string Command, CliOutcome Outcome)
    {
        public SuiteReport? Report { get; init; }

        public string? Repository { get; init; }

        public BundleOutcome? Step { get; init; }

        public IReadOnlyList<SuiteProblem> Problems { get; init; } = [];

        public IReadOnlyList<string> Notices { get; init; } = [];
    }

    public static string Help => string.Create(CultureInfo.InvariantCulture, $"""
        quorfee {Version}: Quorfee's command line tool.

        Usage:
          quorfee [--json] [--non-interactive] <command> [flags]
          quorfee --help
          quorfee --version

        Commands:
          init       Make a folder a suite repository: install the bundle, write suite.md,
                     make the suite's folders and start the profile interview.
          status     Say what is in a suite repository, and whether it is valid. Changes nothing.
          upgrade    Move the installed bundle to a newer release, roll back the last
                     upgrade, or repair a damaged installation.
          chat       The chat way in. Not available in this version.

        Flags every command takes:
          --help, -h               Write this help and do nothing else.
          --version                Write quorfee's version and do nothing else.
          --json                   Write one JSON object (format cli/1) instead of text.
          --non-interactive        Never ask a question: use defaults, or refuse.
          --repository <folder>    The repository to work on. Default: the current folder.

        init flags:
          --name <text>            The suite's name. Default: the folder's name.
          --id <id>                The suite's id. Default: made from the name.
          --bundle <folder>        The bundle release to install. Default: the bundle
                                   folder beside quorfee.
          --app                    Make an app repository from a suite. Not available
                                   in this version.

        upgrade flags:
          --bundle <folder>        The newer release. Default: the bundle folder beside quorfee.
          --roll-back              Restore the installation from before the last upgrade.
          --reinstall              Replace a damaged installation with a fresh copy of
                                   the same release.

        Exit codes:
          0 done or nothing to change, 1 refused or problems found, 2 the command line
          isn't usable, 3 failed part-way and put back, 4 not available in this version,
          5 unexpected failure.

        """);
}
