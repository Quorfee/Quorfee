// SPDX-FileCopyrightText: 2026 David Billingham (Quorfee)
//
// SPDX-License-Identifier: MPL-2.0

using System.Globalization;
using System.Reflection;
using System.Text;
using System.Text.Json;
using Quorfee.Core.Apps;
using Quorfee.Core.Repositories;
using Quorfee.Core.Bundles;
using Quorfee.Core.Governance;
using Quorfee.Core.Interview;
using Quorfee.Core.Profiles;
using Quorfee.Core.Suites;
using Quorfee.Core.Tools;

namespace Quorfee.Cli;

/// <summary>Where a run of the tool reads from and writes to, so tests can give their own.</summary>
/// <param name="Out">Standard output: results, help and version.</param>
/// <param name="Error">Standard error: usage errors, questions, and where an error's log is.</param>
/// <param name="In">Standard input, for answers to questions.</param>
/// <param name="InputIsTerminal">Whether standard input is a terminal. The tool asks nothing when it isn't.</param>
/// <param name="CurrentDirectory">The folder relative paths are taken from.</param>
/// <param name="DefaultBundle">The bundle release used when no <c>--bundle</c> is given: beside the executable.</param>
/// <param name="LogDirectory">Where the log of an unexpected failure is written.</param>
internal sealed record CliEnvironment(TextWriter Out, TextWriter Error, TextReader In, bool InputIsTerminal, string CurrentDirectory, string DefaultBundle, string LogDirectory)
{
    /// <summary>Reads an environment variable, such as <c>QUORFEE_TOKEN</c> or <c>QUORFEE_HOME</c>.</summary>
    public Func<string, string?> Variable { get; init; } = Environment.GetEnvironmentVariable;

    /// <summary>Stops <c>serve --http</c>: cancelled when the person stops the tool.</summary>
    public CancellationToken Stop { get; init; }

    /// <summary>The adapters used when no <c>--adapters</c> is given: beside the executable. Empty: none.</summary>
    public string DefaultAdapters { get; init; } = "";
}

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
            var message = line.Error ?? "Give a command: init, interview, status, check, export, move-app, update, purge, profile, upgrade, change, decision, log, serve, token or chat.";
            return Write(env, json, new Result(command, CliOutcome.Usage) { Problems = [new("usage", null, message)] });
        }

        try
        {
            var result = command switch
            {
                "init" => Init(line, env),
                "interview" => Interview(line, env),
                "status" => Status(line, env),
                "check" => Check(line, env),
                "export" => Export(line, env),
                "move-app" => MoveApp(line, env),
                "update" => Update(line, env),
                "move-suite" => MoveSuite(line, env),
                "purge" => Purge(line, env),
                "profile" => ProfileChange(line, env),
                "upgrade" => Upgrade(line, env),
                "change" => Change(line, env),
                "decision" => Decision(line, env),
                "log" => Log(line, env),
                "serve" => Serve(line, env),
                "token" => Token(line, env),
                _ => new Result(command, CliOutcome.NotAvailable)
                {
                    Problems = [new("not-available", null, "There's no chat in the terminal in this version of quorfee. Chat clients reach Quorfee through quorfee serve.")],
                },
            };
            if (result is null)
            {
                // serve ran, and wrote its own messages rather than a result.
                return 0;
            }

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
            return InitApp(line, env);
        }

        var notices = new List<string>();
        var installed = InstalledAdapters.Find(AdaptersOf(line, env), notices);
        var repository = new SuiteRepository(RepositoryOf(line, env), installed);
        var bundle = BundleOf(line, env, out var missing);
        if (missing is not null)
        {
            return new Result("init", CliOutcome.Refused) { Problems = [missing] };
        }

        var choiceProblems = new List<SuiteProblem>();
        var adapter = InstalledAdapters.Choose(installed, line.Value("repository-adapter"), choiceProblems, notices);
        if (choiceProblems.Count > 0)
        {
            return new Result("init", CliOutcome.Refused) { Problems = choiceProblems, Notices = notices };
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

        var by = RepositoryActor.Person(line.Value("by") ?? Environment.UserName);
        var report = repository.Init(bundle, name, id, InterviewFor(line, env, installed), adapter, by);
        return From("init", report with { Notices = report.Outcome == SuiteOutcome.Done ? [.. notices, .. report.Notices] : report.Notices }) with { Repository = repository.Root };
    }

    // An app inside the suite at --repository, or, with --suite, a standalone app repository at --repository that
    // inherits from that suite (M2-07.R3).
    private static Result InitApp(CommandLine line, CliEnvironment env)
    {
        var notices = new List<string>();
        var installed = InstalledAdapters.Find(AdaptersOf(line, env), notices);
        var here = RepositoryOf(line, env);
        var suite = new SuiteRepository(line.Value("suite") is { } given ? Path.GetFullPath(given, env.CurrentDirectory) : here, installed);
        var name = line.Value("name");
        if (name is null)
        {
            return new Result("init", CliOutcome.Refused) { Problems = [new("name-needed", null, "The app needs a name. Give one with --name.")] };
        }

        var id = line.Value("id") ?? SuiteDescription.IdFrom(name);
        if (id is null)
        {
            return new Result("init", CliOutcome.Refused)
            {
                Problems = [new("id-needed", null, $"No id can be made from the name \"{name}\". Give one with --id, such as --id my-app.")],
            };
        }

        var by = RepositoryActor.Person(line.Value("by") ?? Environment.UserName);
        var step = line.Has("suite") ? AppRepositories.MakeStandalone(suite, here, name, id, by) : AppRepositories.MakeInSuite(suite, name, id, by);
        return FromApp("init", step, notices);
    }

    private static Result MoveApp(CommandLine line, CliEnvironment env)
    {
        var notices = new List<string>();
        var suite = new SuiteRepository(RepositoryOf(line, env), InstalledAdapters.Find(AdaptersOf(line, env), notices));
        var by = RepositoryActor.Person(line.Value("by") ?? Environment.UserName);
        var step = AppRepositories.MoveOut(suite, line.Value("id")!, Path.GetFullPath(line.Value("to")!, env.CurrentDirectory), by);
        return FromApp("move-app", step, notices);
    }

    // Offers the suite's version to its apps, from the suite; or, in an app, applies an offer its gate approved.
    private static Result Update(CommandLine line, CliEnvironment env)
    {
        var notices = new List<string>();
        var installed = InstalledAdapters.Find(AdaptersOf(line, env), notices);
        var by = RepositoryActor.Person(line.Value("by") ?? Environment.UserName);
        if (line.Value("apply") is { } id)
        {
            return FromApp("update", SuiteUpdates.Apply(RepositoryOf(line, env), id, installed, by), notices);
        }

        var offered = SuiteUpdates.Offer(new SuiteRepository(RepositoryOf(line, env), installed), by);
        return new Result("update", offered.Outcome switch
        {
            SuiteOutcome.Done => CliOutcome.Done,
            SuiteOutcome.Unchanged => CliOutcome.Unchanged,
            SuiteOutcome.Problems => CliOutcome.Problems,
            _ => CliOutcome.Refused,
        })
        {
            Offers = offered.Offers,
            Problems = offered.Problems,
            Notices = [.. notices, .. offered.Notices],
        };
    }

    // Proposes moving the suite to another repository adapter, as a suite-level Change, or applies the move once approved.
    private static Result MoveSuite(CommandLine line, CliEnvironment env)
    {
        var notices = new List<string>();
        var suite = new SuiteRepository(RepositoryOf(line, env), InstalledAdapters.Find(AdaptersOf(line, env), notices));
        var by = RepositoryActor.Person(line.Value("by") ?? Environment.UserName);
        var step = line.Value("apply") is { } id
            ? SuiteMoves.Apply(suite, id, Path.GetFullPath(line.Value("to")!, env.CurrentDirectory), by)
            : SuiteMoves.Propose(suite, line.Value("repository-adapter")!, by);
        return new Result("move-suite", step.Outcome switch
        {
            SuiteOutcome.Done => CliOutcome.Done,
            SuiteOutcome.Refused => CliOutcome.Refused,
            _ => CliOutcome.Failed,
        })
        {
            Change = step.Change,
            Repository = step.Location,
            Problems = step.Problems,
            Notices = [.. notices, .. step.Notices],
        };
    }

    // Proposes purging information revealed by accident, as a suite-level Change, or applies the purge once approved.
    // The text comes on standard input, never as a flag, so it stays out of shell history and process lists, and the
    // core never keeps it (ADR 0013).
    private static Result Purge(CommandLine line, CliEnvironment env)
    {
        var notices = new List<string>();
        var installed = InstalledAdapters.Find(AdaptersOf(line, env), notices);
        var by = RepositoryActor.Person(line.Value("by") ?? Environment.UserName);
        if (env.InputIsTerminal)
        {
            env.Error.WriteLine("Paste what to purge, exactly as it was written, then end it with Ctrl-D (on Windows, Ctrl-Z then Enter). Quorfee doesn't keep it.");
        }

        var text = env.In.ReadToEnd().TrimEnd('\r', '\n');
        var step = line.Value("apply") is { } id
            ? Purges.Apply(RepositoryOf(line, env), id, text, by, installed)
            : Purges.Propose(RepositoryOf(line, env), text, line.Value("kind")!, line.Value("described")!, line.Value("why"), by, installed);
        return new Result("purge", step.Outcome switch
        {
            SuiteOutcome.Done => CliOutcome.Done,
            SuiteOutcome.Refused => CliOutcome.Refused,
            _ => CliOutcome.Failed,
        })
        {
            Change = step.Change,
            Places = step.Places,
            Problems = step.Problems,
            Notices = [.. notices, .. step.Notices],
            Informers = step.Informers,
        };
    }

    // Proposes a new profile, or the profile migrated to the latest version, as a Change; or applies one once approved.
    private static Result ProfileChange(CommandLine line, CliEnvironment env)
    {
        var notices = new List<string>();
        var suite = new SuiteRepository(RepositoryOf(line, env), InstalledAdapters.Find(AdaptersOf(line, env), notices));
        var by = RepositoryActor.Person(line.Value("by") ?? Environment.UserName);
        ProfileStep step;
        if (line.Value("apply") is { } id)
        {
            step = ProfileChanges.Apply(suite, id, by);
        }
        else
        {
            var file = line.Value("file") is { } given ? Path.GetFullPath(given, env.CurrentDirectory) : null;
            if (file is not null && !File.Exists(file))
            {
                return new Result("profile", CliOutcome.Refused) { Problems = [new("file-missing", file, $"There is no file at {file} to propose as the profile.")], Notices = notices };
            }

            // The person named the file to propose, so reading it isn't traversal.
            var document = file is null ? null : File.ReadAllText(file); // nosemgrep
            var supplied = line.Value("owner") is { } owner ? new Dictionary<string, string> { ["owner"] = owner } : [];
            step = ProfileChanges.Propose(suite, document, line.Has("migrate"), supplied, line.Value("why"), by);
        }

        return new Result("profile", step.Outcome switch
        {
            SuiteOutcome.Done => CliOutcome.Done,
            SuiteOutcome.Unchanged => CliOutcome.Unchanged,
            SuiteOutcome.Refused => CliOutcome.Refused,
            _ => CliOutcome.Failed,
        })
        {
            Change = step.Change,
            ProfileChanges = step.Outcome is SuiteOutcome.Done or SuiteOutcome.Unchanged ? step.Changes : null,
            Marked = step.Outcome == SuiteOutcome.Done ? step.Marked : null,
            Applied = step.Applied,
            Problems = step.Problems,
            Notices = [.. notices, .. step.Notices],
        };
    }

    private static Result FromApp(string command, AppStep step, List<string> notices) => new(command, step.Outcome switch
    {
        SuiteOutcome.Done => CliOutcome.Done,
        SuiteOutcome.Refused => CliOutcome.Refused,
        _ => CliOutcome.Failed,
    })
    {
        App = step.App,
        Repository = step.App?.Location,
        Problems = step.Problems,
        Notices = step.Outcome == SuiteOutcome.Done ? [.. notices, .. step.Notices] : step.Notices,
    };

    // The setup interview asks questions, so it runs only when the command may ask. Otherwise the placeholder is
    // written, and quorfee interview runs the interview later. The repository adapters installed beside quorfee are
    // offered for the repository; until the adapter manifest (M4-03.T2) and the workflow patterns (M3-03.T2) land,
    // nothing else can be installed, so those questions are left to ask later, and the person is told why
    // (interview contract, decision 11).
    private static IProfileInterview InterviewFor(CommandLine line, CliEnvironment env, IReadOnlyList<InstalledAdapter> installed) => CanAsk(line, env)
        ? new SetupInterview(new ConsoleAsker(env.In, env.Error), new InstalledRepositoryAdapters(installed), NothingInstalled.Instance, line.Value("by") ?? Environment.UserName)
        : new PlaceholderProfileInterview();

    private static Result Interview(CommandLine line, CliEnvironment env)
    {
        var found = new List<string>();
        var repository = new SuiteRepository(RepositoryOf(line, env), InstalledAdapters.Find(AdaptersOf(line, env), found));
        var status = repository.Status();
        if (status.Outcome != SuiteOutcome.Done)
        {
            return From("interview", status with { Outcome = SuiteOutcome.Refused, Notices = [] });
        }

        if (status.Profile == ProfileState.SetUp)
        {
            return From("interview", repository.Report(SuiteOutcome.Refused, null, [new("profile-set-up", PlaceholderProfileInterview.FileName, SetupInterview.AlreadySetUp)], []));
        }

        if (SetupInterview.HoldsSomethingElse(repository.Root))
        {
            return From("interview", repository.Report(SuiteOutcome.Refused, null, [new("profile-not-ours", PlaceholderProfileInterview.FileName, SetupInterview.NotOurs)], []));
        }

        if (!CanAsk(line, env))
        {
            return From("interview", repository.Report(SuiteOutcome.Refused, null, [new("needs-a-terminal", null, "The setup interview asks questions, so it needs a terminal. Run quorfee interview in a terminal, without --non-interactive.")], []));
        }

        var by = RepositoryActor.Person(line.Value("by") ?? Environment.UserName);
        var report = repository.AnswerInterview(InterviewFor(line, env, repository.Installed), by);
        return From("interview", report with { Notices = report.Outcome == SuiteOutcome.Done ? [.. found, .. report.Notices] : report.Notices });
    }

    private static Result Status(CommandLine line, CliEnvironment env)
    {
        var notices = new List<string>();
        var report = new SuiteRepository(RepositoryOf(line, env), InstalledAdapters.Find(AdaptersOf(line, env), notices)).Status();
        if (report.RepositoryAdapter is { Installed: false } bound)
        {
            notices.Add($"The profile binds the repository adapter {bound.Id}, which isn't installed here, so the repository's history can't be reached. Install it beside quorfee, or name its folder with --adapters.");
        }

        return From("status", report with { Notices = [.. report.Notices, .. notices] });
    }

    private static Result Export(CommandLine line, CliEnvironment env)
    {
        var notices = new List<string>();
        var repository = new SuiteRepository(RepositoryOf(line, env), InstalledAdapters.Find(AdaptersOf(line, env), notices));
        var status = repository.Status();
        if (status.Suite is null && File.Exists(Path.Combine(repository.Root, AppContract.FileName)))
        {
            return ExportApp(line, env, repository, notices);
        }

        if (status.Suite is null)
        {
            return From("export", status with { Outcome = SuiteOutcome.Refused, Notices = [] });
        }

        var bound = status.RepositoryAdapter;
        var adapter = bound is null ? null : repository.Installed.FirstOrDefault(a => a.Package.Id == bound.Id);
        if (adapter is null)
        {
            var why = bound is null
                ? new SuiteProblem("no-repository-adapter", PlaceholderProfileInterview.FileName, "The profile binds no repository adapter, so the suite repository has no history to export: it is a plain folder.")
                : new SuiteProblem("adapter-not-installed", null, $"The profile binds the repository adapter {bound.Id}, which isn't installed here. Install it beside quorfee, or name its folder with --adapters.");
            return From("export", repository.Report(SuiteOutcome.Refused, null, [why], notices));
        }

        var to = Path.GetFullPath(line.Value("to")!, env.CurrentDirectory);
        var (outcome, problems, exported) = repository.Export(adapter, to);
        return From("export", repository.Report(outcome, null, problems, [.. notices, .. exported]));
    }

    // An app repository is exported through the adapter it binds, which is the suite's, from its inherited copy.
    private static Result ExportApp(CommandLine line, CliEnvironment env, SuiteRepository repository, List<string> notices)
    {
        var bound = RepositoryCheck.AppBinding(repository.Root);
        var adapter = bound is null ? null : repository.Installed.FirstOrDefault(a => a.Package.Id == bound);
        if (adapter is null)
        {
            var why = bound is null
                ? new SuiteProblem("no-repository-adapter", null, "Neither the app's profile nor its inherited copy binds a repository adapter, so the app repository has no history to export.")
                : new SuiteProblem("adapter-not-installed", null, $"The app binds the repository adapter {bound}, which isn't installed here. Install it beside quorfee, or name its folder with --adapters.");
            return new Result("export", CliOutcome.Refused) { Problems = [why], Notices = notices };
        }

        var (outcome, problems, exported) = repository.Export(adapter, Path.GetFullPath(line.Value("to")!, env.CurrentDirectory));
        return new Result("export", outcome switch { SuiteOutcome.Done => CliOutcome.Done, SuiteOutcome.Refused => CliOutcome.Refused, _ => CliOutcome.Failed })
        {
            Repository = repository.Root,
            Problems = problems,
            Notices = [.. notices, .. exported],
        };
    }

    private static string AdaptersOf(CommandLine line, CliEnvironment env) =>
        line.Value("adapters") is { } given ? Path.GetFullPath(given, env.CurrentDirectory) : env.DefaultAdapters;

    private static Result Check(CommandLine line, CliEnvironment env)
    {
        var notices = new List<string>();
        var report = RepositoryCheck.Check(RepositoryOf(line, env), InstalledAdapters.Find(AdaptersOf(line, env), notices));
        return new Result("check", report.IsValid ? CliOutcome.Done : CliOutcome.Problems) { Problems = report.Problems, Notices = [.. notices, .. report.Notices], Informers = report.Informers };
    }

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

    private static Result Change(CommandLine line, CliEnvironment env)
    {
        var found = new List<string>();
        var control = StepRecorders.Control(RepositoryOf(line, env), InstalledAdapters.Find(AdaptersOf(line, env), found), out var refusal);
        if (control is null)
        {
            return new Result("change", CliOutcome.Refused) { Problems = [refusal!], Notices = found };
        }

        ChangeResult step;
        if (line.Has("propose"))
        {
            string? body = null;
            if (line.Value("body") is { } given)
            {
                var file = Path.GetFullPath(given, env.CurrentDirectory);
                if (!File.Exists(file))
                {
                    return new Result("change", CliOutcome.Refused) { Problems = [new("no-body-file", file, $"There is no file at {file} to take the Change's body from.")] };
                }

                body = File.ReadAllText(file);
            }

            step = control.Propose(new ChangeRequest(
                line.Value("title")!,
                line.Value("why")!,
                line.Values("affects"),
                line.Value("gate")!,
                line.Value("by")!,
                line.Value("drafted-by"),
                line.Values("builds-on"),
                body));
        }
        else
        {
            var (flag, @event) = line.Has("approve") ? ("approve", "approved") : line.Has("reject") ? ("reject", "rejected") : ("withdraw", "withdrawn");
            step = control.Decide(line.Value(flag)!, @event, line.Value("by")!);
        }

        return new Result("change", step.Outcome switch
        {
            SuiteOutcome.Done => CliOutcome.Done,
            SuiteOutcome.Refused => CliOutcome.Refused,
            _ => CliOutcome.Failed,
        })
        {
            Change = step.Change,
            Problems = step.Problems,
            Notices = [.. found, .. step.Notices],
        };
    }

    private static Result Decision(CommandLine line, CliEnvironment env)
    {
        var found = new List<string>();
        var control = StepRecorders.Control(RepositoryOf(line, env), InstalledAdapters.Find(AdaptersOf(line, env), found), out var refusal);
        if (control is null)
        {
            return new Result("decision", CliOutcome.Refused) { Problems = [refusal!], Notices = found };
        }

        DecisionResult step;
        if (line.Has("propose"))
        {
            string? body = null;
            if (line.Value("body") is { } given)
            {
                var file = Path.GetFullPath(given, env.CurrentDirectory);
                if (!File.Exists(file))
                {
                    return new Result("decision", CliOutcome.Refused) { Problems = [new("no-body-file", file, $"There is no file at {file} to take the decision's body from.")] };
                }

                body = File.ReadAllText(file);
            }

            step = control.ProposeDecision(new DecisionRequest(line.Value("title")!, line.Value("gate")!, line.Value("by")!, line.Value("change"), line.Values("supersedes"), body));
        }
        else
        {
            var (flag, @event) = line.Has("accept") ? ("accept", "accepted") : ("reject", "rejected");
            step = control.DecideDecision(line.Value(flag)!, @event, line.Value("by")!);
        }

        return new Result("decision", step.Outcome switch
        {
            SuiteOutcome.Done => CliOutcome.Done,
            SuiteOutcome.Refused => CliOutcome.Refused,
            _ => CliOutcome.Failed,
        })
        {
            Decision = step.Decision,
            Problems = step.Problems,
            Notices = [.. found, .. step.Notices],
        };
    }

    private static Result Log(CommandLine line, CliEnvironment env)
    {
        byte[]? earlier = null;
        if (line.Value("against") is { } given)
        {
            var file = Path.GetFullPath(given, env.CurrentDirectory);
            if (!File.Exists(file))
            {
                return new Result("log", CliOutcome.Refused) { Problems = [new("no-earlier-log", file, $"There is no earlier copy of the log at {file} to check against.")] };
            }

            earlier = File.ReadAllBytes(file);
        }

        var query = new ChangeControl(RepositoryOf(line, env)).Query(line.Value("record"), line.Value("id"), earlier);
        return new Result("log", query.Outcome == SuiteOutcome.Done ? CliOutcome.Done : CliOutcome.Problems)
        {
            Entries = query.Entries,
            Titles = query.Titles,
            Problems = query.Problems,
        };
    }

    /// <summary>Runs the tool server until it stops, and returns null; or returns why it couldn't start.</summary>
    private static Result? Serve(CommandLine line, CliEnvironment env)
    {
        var port = HttpToolServer.DefaultPort;
        if (line.Value("port") is { } given && (!int.TryParse(given, NumberStyles.None, CultureInfo.InvariantCulture, out port) || port is < 1024 or > 65535))
        {
            return new Result("serve", CliOutcome.Refused) { Problems = [new("port-not-allowed", null, $"`--port` must be a number from 1024 to 65535, not \"{given}\".")] };
        }

        var home = CallerStore.DefaultHome(env.Variable);
        var server = new ToolServer(new ToolServerSettings(RepositoryOf(line, env), BundleOf(line, env, out _), new CallerStore(home), new AccessLog(home), env.LogDirectory) { Adapters = AdaptersOf(line, env) });
        if (!line.Has("http"))
        {
            var token = env.Variable("QUORFEE_TOKEN");
            env.Error.WriteLine($"quorfee {Version} is serving {server.Settings.Repository} over the Model Context Protocol on standard input and output.");
            if (string.IsNullOrEmpty(token))
            {
                env.Error.WriteLine("QUORFEE_TOKEN isn't set, so every call will be refused. quorfee token --name <name> makes a token.");
            }

            new McpServer(server, token, Version).Run(env.In, env.Out);
            return null;
        }

        using var http = new HttpToolServer(server, port);
        try
        {
            http.Start();
        }
        catch (System.Net.HttpListenerException)
        {
            return new Result("serve", CliOutcome.Refused) { Problems = [new("port-unavailable", null, $"Port {port} can't be listened on. Another program may be using it; give another with --port.")] };
        }

        env.Error.WriteLine($"quorfee {Version} is serving {server.Settings.Repository} at http://localhost:{port}/ on this machine only. Stop it with Ctrl+C.");
        http.RunAsync(env.Stop).GetAwaiter().GetResult();
        return null;
    }

    private static Result Token(CommandLine line, CliEnvironment env)
    {
        var callers = new CallerStore(CallerStore.DefaultHome(env.Variable));
        if (line.Has("list"))
        {
            var problems = new List<SuiteProblem>();
            var list = callers.List(problems);
            return problems.Count > 0
                ? new Result("token", CliOutcome.Refused) { Problems = problems }
                : new Result("token", CliOutcome.Done) { Callers = list, Notices = list.Count == 0 ? ["There are no callers yet. quorfee token --name <name> makes the owner's token."] : [] };
        }

        var made = line.Value("name") is { } name ? callers.Create(name) : callers.Revoke(line.Value("revoke")!);
        return made.Refused
            ? new Result("token", CliOutcome.Refused) { Problems = made.Problems }
            : new Result("token", CliOutcome.Done)
            {
                Caller = made.Caller,
                Token = made.Token,
                Notices = made.Token is null ? [] : ["Keep the token secret: it is shown only now, and anyone who has it can call Quorfee's tools as this caller. quorfee token --revoke withdraws it."],
            };
    }

    private static string RepositoryOf(CommandLine line, CliEnvironment env) =>
        Path.TrimEndingDirectorySeparator(Path.GetFullPath(line.Value("repository") ?? ".", env.CurrentDirectory));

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
            { Command: "init", App: { Standalone: true } } => $"Made {result.Repository} the standalone app repository for {result.App!.Name} ({result.App.Id}), on suite version {result.App.SuiteVersion}.",
            { Command: "init", App: not null } => $"Made the app {result.App!.Name} ({result.App.Id}) inside the suite, in {result.Repository}, on suite version {result.App.SuiteVersion}.",
            { Command: "update", App: not null } => $"{result.App!.Name} ({result.App.Id}) is now on suite version {result.App.SuiteVersion}.",
            { Command: "update", Offers.Count: > 0 } => "Offered the suite's version to its apps, each as a Change through the app's own gate:",
            { Command: "update", Outcome: CliOutcome.Unchanged } => "Nothing was offered.",
            { Command: "move-suite", Repository: not null } => $"Moved the suite to {result.Repository}, with its whole history, as Change {result.Change?.Id} approved.",
            { Command: "purge", Change: { Status: "approved" } } => $"Applied the purge, Change {result.Change!.Id}, everywhere Quorfee can reach. Some copies are out of its reach; see below.",
            { Command: "purge" } => $"Proposed Change {result.Change?.Id}: {result.Change?.Title} ({result.Change?.Path}). It names where the text is, never the text.",
            { Command: "profile", Outcome: CliOutcome.Unchanged } => "Nothing in the profile changes. Nothing was proposed.",
            { Command: "profile", Applied: true } => $"Changed the profile, as Change {result.Change?.Id} approved. What changed:",
            { Command: "profile" } => $"Proposed Change {result.Change?.Id}: {result.Change?.Title} ({result.Change?.Path}). What it changes:",
            { Command: "move-suite" } => $"Proposed Change {result.Change?.Id}: {result.Change?.Title} ({result.Change?.Path}).",
            { Command: "move-app" } => $"Moved the app {result.App?.Name} ({result.App?.Id}) out to its own repository, {result.Repository}, with its history.",
            { Command: "init" } => $"Made {result.Repository} the suite repository for {suite?.Name} ({suite?.Id}), with bundle {bundle?.Id} {bundle?.Version}.",
            { Command: "upgrade", Step: BundleOutcome.Upgraded } => $"Upgraded the bundle to {bundle?.Id} {bundle?.Version}.",
            { Command: "upgrade", Step: BundleOutcome.RolledBack } => $"Rolled the bundle back to {bundle?.Id} {bundle?.Version}.",
            { Command: "upgrade", Step: BundleOutcome.Reinstalled } => $"Reinstalled bundle {bundle?.Id} {bundle?.Version}.",
            { Command: "upgrade", Outcome: CliOutcome.Unchanged } => $"Bundle {bundle?.Id} {bundle?.Version} is already installed. Nothing was changed.",
            { Command: "change", Change: { Status: "proposed" } } => $"Proposed Change {result.Change!.Id}: {result.Change.Title} ({result.Change.Path}).",
            { Command: "change", Change: { Status: "approved" } } => $"Approved Change {result.Change!.Id}: {result.Change.Title}.",
            { Command: "change", Change: { Status: "rejected" } } => $"Rejected Change {result.Change!.Id}: {result.Change.Title}.",
            { Command: "change", Change: { Status: "withdrawn" } } => $"Withdrew Change {result.Change!.Id}: {result.Change.Title}.",
            { Command: "decision", Decision: { Status: "proposed" } } => $"Proposed decision {result.Decision!.Id}: {result.Decision.Title} ({result.Decision.Path}).",
            { Command: "decision", Decision: { Status: "accepted" } } => $"Accepted decision {result.Decision!.Id}: {result.Decision.Title}.",
            { Command: "decision", Decision: { Status: "rejected" } } => $"Rejected decision {result.Decision!.Id}: {result.Decision.Title}.",
            { Command: "log", Outcome: CliOutcome.Problems } => "The decision log doesn't verify. These entries can't be trusted until it does:",
            { Command: "log", Entries.Count: 0 } => "The decision log verifies. No entries.",
            { Command: "log" } => "The decision log verifies.",
            { Command: "interview", Outcome: CliOutcome.Done } => "Saved your answers in profile.md.",
            { Command: "interview" } => "The profile isn't set up. Nothing was saved.",
            { Command: "status", Outcome: CliOutcome.Done } => "This is a valid suite repository.",
            { Command: "status" } => "This folder has problems as a suite repository.",
            { Command: "check", Outcome: CliOutcome.Done } => "quorfee check found no problems.",
            { Command: "export", Report: null } => "Exported the app repository.",
            { Command: "export" } => "Exported the suite repository.",
            { Command: "check" } => "quorfee check found problems:",
            { Command: "token", Token: not null, Caller: { Owner: true } } => $"Made a token for {result.Caller!.Name}, the owner.",
            { Command: "token", Token: not null } => $"Made a token for {result.Caller!.Name}.",
            { Command: "token", Caller: not null } => $"Withdrew the token of {result.Caller!.Name}.",
            { Command: "token", Callers: not null } => result.Callers.Count == 0 ? "No callers." : "Callers:",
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
            text.AppendLine(report.RepositoryAdapter is { } adapter
                ? $"Repository: {adapter.Name ?? adapter.Id} ({adapter.Id}), {(adapter.Installed ? "installed" : "not installed here")}"
                : "Repository: a plain folder, with no repository adapter");
            foreach (var app in report.Apps)
            {
                var version = app.SuiteVersion is null ? "suite version not known here" : $"on suite version {app.SuiteVersion}";
                text.AppendLine(app.Standalone ? $"App:       {app.Id}, standalone at {app.Location}, {version}" : $"App:       {app.Id}, inside the suite, {version}");
                if (app.Update is not null)
                {
                    text.AppendLine($"           {app.Update}");
                }
            }
        }

        foreach (var place in result.Places ?? [])
        {
            text.AppendLine($"  - {place}");
        }

        if (result.Outcome == CliOutcome.Done)
        {
            foreach (var change in result.ProfileChanges ?? [])
            {
                text.AppendLine($"  - {change}");
            }
        }

        foreach (var offer in result.Offers ?? [])
        {
            text.AppendLine($"  - {offer.App}: Change {offer.Change}, to take suite version {offer.SuiteVersion} ({offer.Path})");
        }

        foreach (var entry in result.Entries ?? [])
        {
            text.AppendLine(GovernanceJson.Text(entry, result.Titles ?? new Dictionary<string, string>()));
        }

        if (result.Token is not null)
        {
            text.AppendLine($"Token: {result.Token}");
        }

        foreach (var caller in result.Callers ?? [])
        {
            text.AppendLine(string.Create(CultureInfo.InvariantCulture, $"  - {caller.Name}{(caller.Owner ? " (owner)" : "")}, made {caller.Created:yyyy-MM-dd HH:mm} UTC"));
        }

        foreach (var problem in result.Problems)
        {
            text.AppendLine(problem.Path is null ? $"  - {problem.Message}" : $"  - {problem.Message} ({problem.Path})");
        }

        foreach (var informer in result.Informers ?? [])
        {
            text.AppendLine($"A choice is needed: {informer.Summary}");
            foreach (var option in informer.Options)
            {
                text.AppendLine($"    - {option.Choice}{(option.Choice == informer.Recommended ? " (recommended)" : "")}: {option.Consequence}");
            }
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

            if (report?.RepositoryAdapter is { } repositoryAdapter)
            {
                w.WriteStartObject("repository");
                w.WriteString("adapter", repositoryAdapter.Id);
                if (repositoryAdapter.Name is not null)
                {
                    w.WriteString("name", repositoryAdapter.Name);
                }

                w.WriteBoolean("installed", repositoryAdapter.Installed);
                w.WriteEndObject();
            }

            if (report is { Apps.Count: > 0 })
            {
                w.WriteStartArray("apps");
                foreach (var app in report.Apps)
                {
                    w.WriteStartObject();
                    w.WriteString("id", app.Id);
                    w.WriteString("where", app.Standalone ? "standalone" : "inside");
                    w.WriteString("suiteVersion", app.SuiteVersion);
                    if (app.Location is not null)
                    {
                        w.WriteString("location", app.Location);
                    }

                    if (app.Update is not null)
                    {
                        w.WriteString("update", app.Update);
                    }

                    w.WriteEndObject();
                }

                w.WriteEndArray();
            }

            if (result.Informers is { Count: > 0 } informers)
            {
                w.WriteStartArray("informers");
                foreach (var informer in informers)
                {
                    w.WriteStartObject();
                    w.WriteString("summary", informer.Summary);
                    if (informer.Path is not null)
                    {
                        w.WriteString("path", informer.Path);
                    }

                    w.WriteStartArray("options");
                    foreach (var option in informer.Options)
                    {
                        w.WriteStartObject();
                        w.WriteString("choice", option.Choice);
                        w.WriteString("consequence", option.Consequence);
                        w.WriteEndObject();
                    }

                    w.WriteEndArray();
                    w.WriteString("recommended", informer.Recommended);
                    w.WriteEndObject();
                }

                w.WriteEndArray();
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

            if (result.Marked is { } marked)
            {
                w.WriteStartArray("marked");
                foreach (var app in marked)
                {
                    w.WriteStringValue(app);
                }

                w.WriteEndArray();
            }

            if (result.Command == "profile" && result.Outcome == CliOutcome.Done)
            {
                w.WriteBoolean("applied", result.Applied);
            }

            if (result.Places is { } places)
            {
                w.WriteStartArray("places");
                foreach (var place in places)
                {
                    w.WriteStringValue(place);
                }

                w.WriteEndArray();
            }

            if (result.Offers is { } offers)
            {
                w.WriteStartArray("offers");
                foreach (var offer in offers)
                {
                    w.WriteStartObject();
                    w.WriteString("app", offer.App);
                    w.WriteString("suiteVersion", offer.SuiteVersion);
                    w.WriteString("change", offer.Change);
                    w.WriteString("path", offer.Path);
                    w.WriteEndObject();
                }

                w.WriteEndArray();
            }

            if (result.App is { } madeApp)
            {
                w.WriteStartObject("app");
                w.WriteString("id", madeApp.Id);
                w.WriteString("name", madeApp.Name);
                w.WriteString("suiteVersion", madeApp.SuiteVersion);
                w.WriteString("where", madeApp.Standalone ? "standalone" : "inside");
                w.WriteString("location", madeApp.Location);
                w.WriteEndObject();
            }

            if (result.Caller is { } made)
            {
                w.WritePropertyName("caller");
                WriteCaller(w, made);
            }

            if (result is { Command: "move-suite", Repository: { } moved })
            {
                w.WriteString("location", moved);
            }

            if (result.Change is { } change)
            {
                w.WritePropertyName("change");
                GovernanceJson.WriteChange(w, change);
            }

            if (result.Decision is { } decision)
            {
                w.WritePropertyName("decision");
                GovernanceJson.WriteDecision(w, decision);
            }

            if (result.Entries is { } entries)
            {
                w.WritePropertyName("entries");
                GovernanceJson.WriteEntries(w, entries, result.Titles ?? new Dictionary<string, string>());
            }

            if (result.Token is not null)
            {
                w.WriteString("token", result.Token);
            }

            if (result.Callers is { } callers)
            {
                w.WriteStartArray("callers");
                foreach (var caller in callers)
                {
                    WriteCaller(w, caller);
                }

                w.WriteEndArray();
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

    private static void WriteCaller(Utf8JsonWriter w, Caller caller)
    {
        w.WriteStartObject();
        w.WriteString("name", caller.Name);
        w.WriteBoolean("owner", caller.Owner);
        w.WriteString("created", caller.Created);
        w.WriteEndObject();
    }

    /// <summary>What a command did, ready to write.</summary>
    internal sealed record Result(string Command, CliOutcome Outcome)
    {
        public SuiteReport? Report { get; init; }

        public AppMade? App { get; init; }

        public IReadOnlyList<UpdateOffer>? Offers { get; init; }

        public IReadOnlyList<string>? Places { get; init; }

        public IReadOnlyList<string>? ProfileChanges { get; init; }

        public IReadOnlyList<string>? Marked { get; init; }

        public bool Applied { get; init; }

        public IReadOnlyList<SuiteInformer>? Informers { get; init; }

        public string? Repository { get; init; }

        public BundleOutcome? Step { get; init; }

        public Caller? Caller { get; init; }

        public string? Token { get; init; }

        public IReadOnlyList<Caller>? Callers { get; init; }

        public ChangeRecord? Change { get; init; }

        public DecisionRecord? Decision { get; init; }

        public IReadOnlyList<LogEntry>? Entries { get; init; }

        public IReadOnlyDictionary<string, string>? Titles { get; init; }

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
                     make the suite's folders, start the profile interview, and record
                     it all through the suite's repository adapter. With --app, make an
                     app inside the suite, or a standalone app repository with --suite.
          interview  Answer the setup interview, which writes profile.md, in a suite
                     whose profile isn't set up yet, and record it through the suite's
                     repository adapter. Needs a terminal.
          status     Say what is in a suite repository, and whether it is valid. Changes nothing.
          export     Export the whole suite repository, history included, in the neutral
                     history format. Changes nothing in the repository.
          check      Check a suite or app repository: every app against what it inherits,
                     and no secret or live data in it. Changes nothing.
          move-app   Move an app out of the suite into a repository of its own, with its
                     history, recorded through the suite's repository adapter.
          move-suite Move the suite's whole history to another repository adapter, as a
                     suite-level Change: propose it, then apply it once approved.
          purge      Purge information revealed by accident from the suite, its apps and
                     their history, as a suite-level Change: propose it, then apply it
                     once approved. Reports every copy it couldn't reach.
          profile    Change the suite's profile once it is set up, as a Change through the
                     gate the profile names: propose a new profile, or move it to the latest
                     version, then apply it once approved.
          update     Offer the suite's version to each app on an earlier one, as a Change
                     through the app's gate; or, in an app, apply an offer once approved.
          upgrade    Move the installed bundle to a newer release, roll back the last
                     upgrade, or repair a damaged installation.
          change     Propose a Change to the suite, or approve, reject or withdraw one.
                     Each step writes the Change record and adds its entry to the decision log.
          decision   Propose a governance or architecture decision, or accept or reject one.
                     Accepting one that supersedes others marks them superseded.
          log        List the decision log's entries, and verify that the log and its
                     records haven't been tampered with. Changes nothing.
          serve      Run the tool server for chat clients, bots and scripts: the Model
                     Context Protocol on standard input and output, or JSON over HTTP.
          token      Make, list or withdraw the caller tokens the tool server checks.
          chat       A chat in the terminal. Not available in this version: chat
                     clients reach Quorfee through serve.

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
          --repository-adapter <id>
                                   The repository adapter to make the suite repository
                                   with. Default: the installed one that is free and
                                   runs on your own machine.
          --adapters <folder>      Where the installed adapters are. Default: the
                                   adapters folder beside quorfee.
          --by <text>              Who makes the suite. Default: your account's name.
          --app                    Make an app instead: inside the suite at --repository,
                                   or, with --suite, a standalone app repository at
                                   --repository. --name, --id and --by are the app's.
          --suite <folder>         With --app: the suite a standalone app inherits from.

        interview flags:
          --adapters <folder>      Where the installed adapters are, as for init.
          --by <text>              Who answers, recorded as the change's author.
                                   Default: your account's name.

        export flags:
          --to <folder>            The empty folder to export into. Needed.
          --adapters <folder>      Where the installed adapters are, as for init.

        status and check flags:
          --adapters <folder>      Where the installed adapters are, as for init.

        move-suite flags (exactly one of --propose or --apply):
          --propose                Propose moving the suite, as a Change through
                                   approve-suite-change. Needs --repository-adapter.
          --repository-adapter <id>  The installed repository adapter to move to.
          --apply <id>             Move the suite as the approved Change with that id
                                   says. Needs --to.
          --to <folder>            The new or empty folder for the moved repository.
          --adapters <folder>      Where the installed adapters are, as for init.
          --by <text>              Who takes the step. Default: your account's name.

        purge flags (exactly one of --propose or --apply; the text to purge goes on
        standard input, never on the command line):
          --propose                Propose purging the text everywhere the suite holds
                                   it, history included, as a Change through
                                   approve-suite-change. Needs --kind and --described.
          --kind <kind>            credential, personal, confidential or other.
          --described "<words>"    A few plain words on what it is, never the text.
          --why "<text>"           Why it must go. Must not quote the text.
          --apply <id>             Purge as the approved Change with that id says.
          --adapters <folder>      Where the installed adapters are, as for init.
          --by <text>              Who takes the step. Default: your account's name.

        profile flags (exactly one of --propose or --apply):
          --propose                Propose a change to the profile, as a Change. Needs
                                   --file or --migrate.
          --file <profile.md>      The whole new profile, in the latest version.
          --migrate                Move the profile to the latest version.
          --owner <name>           With --migrate: who owns the suite, when it asks.
          --why "<text>"           Why the profile changes.
          --apply <id>             Write the profile the approved Change with that id
                                   proposes, marking apps for regeneration when the
                                   adapters change.
          --adapters <folder>      Where the installed adapters are, as for init.
          --by <text>              Who takes the step. Default: your account's name.

        update flags (exactly one of --offer or --apply):
          --offer                  In a suite: offer its version to every app on an
                                   earlier one, each as a Change in the app.
          --apply <id>             In an app: take the suite version the approved Change
                                   with that id offers, in one recorded change.
          --adapters <folder>      Where the installed adapters are, as for init.
          --by <text>              Who takes the step. Default: your account's name.

        move-app flags:
          --id <id>                The app inside the suite to move out. Needed.
          --to <folder>            The new or empty folder for its repository. Needed.
          --adapters <folder>      Where the installed adapters are, as for init.
          --by <text>              Who moves it. Default: your account's name.

        upgrade flags:
          --bundle <folder>        The newer release. Default: the bundle folder beside quorfee.
          --roll-back              Restore the installation from before the last upgrade.
          --reinstall              Replace a damaged installation with a fresh copy of
                                   the same release.

        change flags (exactly one of --propose, --approve, --reject or --withdraw):
          --propose                Propose a Change. Needs --title, --why, --affects,
                                   --gate and --by.
          --approve <id>           Approve a proposed Change, which applies it.
          --reject <id>            Reject a proposed Change.
          --withdraw <id>          Withdraw a proposed Change you asked for.
          --by <text>              Who takes the step, as the profile names them. With
                                   --propose, who asks for the Change.
          --title <text>           What changes, in one line.
          --why <text>             Why, in one line.
          --affects <path>         A file the Change adds, alters or removes, from the
                                   repository's root. Give it once for each file.
          --gate <id>              The responsibility whose holder decides the Change.
          --drafted-by <text>      Who wrote the record, if not whoever asks.
          --builds-on <text>       What the Change follows from. Give it once for each.
          --body <file>            A Markdown file holding the record's body. Default: a
                                   short body made from the title, why and affects.
          --adapters <folder>      Where the installed adapters are, as for init. Each step
                                   is recorded through the suite's repository adapter.

        decision flags (exactly one of --propose, --accept or --reject):
          --propose                Propose a decision. Needs --title, --gate and --by.
          --accept <id>            Accept a proposed decision. Any it supersedes become
                                   superseded in the same step.
          --reject <id>            Reject a proposed decision.
          --by <text>              Who takes the step, as the profile names them. With
                                   --propose, who drafts the decision.
          --title <text>           What is decided, in one line.
          --gate <id>              The responsibility whose holder decides it.
          --change <id>            The Change it comes through, if any.
          --supersedes <id>        An accepted decision it replaces once accepted. Give
                                   it once for each.
          --body <file>            A Markdown file holding the record's body. Default: a
                                   short body made from the title.
          --adapters <folder>      Where the installed adapters are, as for init.

        log flags:
          --record <kind>          Only entries for change or decision records.
          --id <id>                Only entries for the record with this number.
          --against <file>         An earlier copy of the log, which the log must still
                                   start with, byte for byte.

        serve flags:
          --http                   Serve JSON over HTTP on this machine, instead of the
                                   Model Context Protocol on standard input and output.
          --port <number>          With --http, the port. Default: 47100.
          --bundle <folder>        The release project.create installs. Default: the
                                   bundle folder beside quorfee.
          --adapters <folder>      Where the installed adapters are, as for init.

        token flags (exactly one):
          --name <text>            Make a token for a new caller, shown once. The first
                                   caller, when there is no owner, is the owner.
          --list                   List the callers.
          --revoke <text>          Withdraw the token of the caller with that name.

        Environment:
          QUORFEE_TOKEN            serve: the caller's token, for the Model Context Protocol.
          QUORFEE_HOME             Where callers.json and access.log are kept. Default: a
                                   quorfee folder in this account's application data.

        Exit codes:
          0 done or nothing to change, 1 refused or problems found, 2 the command line
          isn't usable, 3 failed part-way and put back, 4 not available in this version,
          5 unexpected failure.

        """);
}
