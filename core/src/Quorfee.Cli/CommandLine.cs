// SPDX-FileCopyrightText: 2026 David Billingham (Quorfee)
//
// SPDX-License-Identifier: MPL-2.0

namespace Quorfee.Cli;

/// <summary>
/// A <c>quorfee</c> command line, read as the command line contract (contracts/cli) says: global flags anywhere,
/// one command, and the command's own flags. A value follows its flag as the next word or after <c>=</c>.
/// </summary>
internal sealed class CommandLine
{
    /// <summary>The commands, each with the flags it takes besides those every command takes.</summary>
    public static readonly IReadOnlyDictionary<string, string[]> Commands = new Dictionary<string, string[]>(StringComparer.Ordinal)
    {
        ["init"] = ["name", "id", "bundle", "app", "suite", "repository-adapter", "adapters", "by"],
        ["interview"] = ["adapters", "by"],
        ["status"] = ["adapters"],
        ["check"] = ["adapters"],
        ["export"] = ["to", "adapters"],
        ["move-app"] = ["id", "to", "adapters", "by"],
        ["update"] = ["offer", "apply", "adapters", "by"],
        ["move-suite"] = ["propose", "repository-adapter", "apply", "to", "adapters", "by"],
        ["purge"] = ["propose", "kind", "described", "why", "apply", "adapters", "by"],
        ["profile"] = ["propose", "file", "migrate", "owner", "why", "apply", "adapters", "by"],
        ["upgrade"] = ["bundle", "roll-back", "reinstall"],
        ["change"] = ["propose", "approve", "reject", "withdraw", "title", "why", "affects", "gate", "by", "drafted-by", "builds-on", "body", "adapters"],
        ["decision"] = ["propose", "accept", "reject", "title", "gate", "by", "change", "supersedes", "body", "adapters"],
        ["log"] = ["record", "id", "against"],
        ["serve"] = ["http", "port", "bundle", "adapters"],
        ["token"] = ["name", "list", "revoke"],
        ["chat"] = [],
    };

    /// <summary>Flags every command takes.</summary>
    public static readonly IReadOnlyList<string> Global = ["help", "version", "json", "non-interactive", "repository"];

    private static readonly HashSet<string> TakesValue = new(StringComparer.Ordinal)
    {
        "repository", "name", "id", "bundle", "suite", "port", "revoke", "repository-adapter", "adapters", "to", "kind", "described", "file", "owner",
        "approve", "reject", "withdraw", "accept", "apply", "change", "supersedes", "title", "why", "affects", "gate", "by", "drafted-by", "builds-on", "body", "record", "against",
    };

    /// <summary>Flags that may be given more than once, each time adding a value.</summary>
    private static readonly HashSet<string> Repeatable = new(StringComparer.Ordinal) { "affects", "builds-on", "supersedes" };

    /// <summary>The flags that say which step <c>change</c> takes.</summary>
    private static readonly string[] ChangeSteps = ["propose", "approve", "reject", "withdraw"];

    /// <summary>The flags that describe a Change being proposed.</summary>
    private static readonly string[] ChangeFields = ["title", "why", "affects", "gate", "drafted-by", "builds-on", "body"];

    private static readonly HashSet<string> Known = new(Global.Concat(Commands.Values.SelectMany(f => f)), StringComparer.Ordinal);

    private readonly Dictionary<string, string?> flags = new(StringComparer.Ordinal);
    private readonly Dictionary<string, List<string>> repeated = new(StringComparer.Ordinal);

    private CommandLine()
    {
    }

    /// <summary>The command named, if any.</summary>
    public string? Command { get; private set; }

    /// <summary>Why the command line isn't usable, or null when it is.</summary>
    public string? Error { get; private set; }

    public bool Has(string flag) => flags.ContainsKey(flag);

    public string? Value(string flag) => flags.TryGetValue(flag, out var value) ? value : null;

    /// <summary>Every value given to a flag that may be repeated, in the order given.</summary>
    public IReadOnlyList<string> Values(string flag) => repeated.TryGetValue(flag, out var values) ? values : [];

    public static CommandLine Parse(IReadOnlyList<string> args)
    {
        var line = new CommandLine();
        for (var i = 0; i < args.Count; i++)
        {
            var arg = args[i];
            if (arg == "-h")
            {
                arg = "--help";
            }

            if (!arg.StartsWith("--", StringComparison.Ordinal) || arg == "--")
            {
                if (arg.StartsWith('-'))
                {
                    line.Fail($"`{arg}` isn't a flag quorfee knows.");
                }
                else if (line.Command is null)
                {
                    line.Command = arg;
                }
                else
                {
                    line.Fail($"`{arg}` would be a second command, after `{line.Command}`. Give one command at a time.");
                }

                continue;
            }

            var equals = arg.IndexOf('=', StringComparison.Ordinal);
            var name = equals < 0 ? arg[2..] : arg[2..equals];
            string? value = equals < 0 ? null : arg[(equals + 1)..];
            if (!Known.Contains(name))
            {
                line.Fail($"`--{name}` isn't a flag quorfee knows.");
                continue;
            }

            if (TakesValue.Contains(name))
            {
                if (value is null)
                {
                    if (i + 1 >= args.Count || args[i + 1].StartsWith("--", StringComparison.Ordinal))
                    {
                        line.Fail($"`--{name}` needs a value, as in `--{name} <value>`.");
                        continue;
                    }

                    value = args[++i];
                }

                if (value.Length == 0)
                {
                    line.Fail($"`--{name}` needs a value that isn't empty.");
                    continue;
                }
            }
            else if (value is not null)
            {
                line.Fail($"`--{name}` takes no value.");
                continue;
            }

            if (Repeatable.Contains(name))
            {
                line.flags[name] = value;
                if (!line.repeated.TryGetValue(name, out var values))
                {
                    line.repeated[name] = values = [];
                }

                values.Add(value!);
            }
            else if (!line.flags.TryAdd(name, value))
            {
                line.Fail($"`--{name}` is given more than once.");
            }
        }

        if (line.Error is null && line.Command is not null && !line.Has("help") && !line.Has("version"))
        {
            line.CheckCommand();
        }

        return line;
    }

    private void CheckCommand()
    {
        if (!Commands.TryGetValue(Command!, out var own))
        {
            Fail($"`{Command}` isn't a command quorfee knows. The commands are init, interview, status, check, export, move-app, move-suite, purge, update, upgrade, change, decision, log, serve, token and chat.");
            return;
        }

        foreach (var flag in flags.Keys.Where(f => !Global.Contains(f) && !own.Contains(f)))
        {
            Fail($"`--{flag}` isn't a flag of `{Command}`.");
        }

        if (Has("roll-back") && Has("reinstall"))
        {
            Fail("`--roll-back` and `--reinstall` can't be given together.");
        }

        if (Has("roll-back") && Has("bundle"))
        {
            Fail("`--roll-back` restores the installation kept by the last upgrade, so it takes no `--bundle`.");
        }

        if (Command == "update" && Has("offer") == Has("apply"))
        {
            Fail("`update` needs exactly one of `--offer`, in a suite, or `--apply <id>`, in an app.");
        }

        if (Command == "move-suite" && (Has("propose") == Has("apply") || Has("propose") != Has("repository-adapter") || Has("apply") != Has("to")))
        {
            Fail("`move-suite` needs exactly one of `--propose` with `--repository-adapter <id>`, the adapter to move to, or `--apply <id>` with `--to <folder>`, the new or empty folder for the moved repository.");
        }

        if (Command == "purge" && (Has("propose") == Has("apply") || Has("propose") != Has("kind") || Has("propose") != Has("described") || (Has("apply") && Has("why"))))
        {
            Fail("`purge` needs exactly one of `--propose` with `--kind <credential, personal, confidential or other>` and `--described \"<a few plain words>\"`, or `--apply <id>`, the purge's approved Change. Either way, the text to purge goes on standard input, never on the command line.");
        }

        if (Command == "profile" && (Has("propose") == Has("apply") || (Has("propose") && Has("file") == Has("migrate")) || (Has("apply") && (Has("file") || Has("migrate") || Has("why"))) || (Has("owner") && !Has("migrate"))))
        {
            Fail("`profile` needs exactly one of `--propose` with `--file <profile.md>`, the whole new profile, or `--migrate`, to move it to the latest version (with `--owner <name>` when it asks who owns the suite); or `--apply <id>`, the profile's approved Change.");
        }

        if (Command == "move-app" && (!Has("id") || !Has("to")))
        {
            Fail("`move-app` needs `--id <app id>`, the app inside the suite to move out, and `--to <folder>`, the new or empty folder for its own repository.");
        }

        if (Command == "init" && Has("suite") && !Has("app"))
        {
            Fail("`--suite` goes with `--app`: it names the suite a standalone app repository inherits from.");
        }

        if (Command == "export" && !Has("to"))
        {
            Fail("`export` needs `--to <folder>`: the empty folder to export into.");
        }

        if (Command == "serve" && Has("port") && !Has("http"))
        {
            Fail("`--port` is for the HTTP endpoint, so it needs `--http`.");
        }

        if (Command == "change")
        {
            var step = ChangeSteps.Where(Has).ToList();
            if (step.Count != 1)
            {
                Fail("`change` needs exactly one of `--propose`, `--approve <id>`, `--reject <id>` or `--withdraw <id>`.");
            }
            else if (step[0] == "propose")
            {
                var missing = new[] { "title", "why", "affects", "gate", "by" }.Where(f => !Has(f)).Select(f => $"`--{f}`").ToList();
                if (missing.Count > 0)
                {
                    Fail($"`change --propose` needs {string.Join(", ", missing)}.");
                }
            }
            else
            {
                if (!Has("by"))
                {
                    Fail($"`change --{step[0]}` needs `--by <name>`: who takes the step.");
                }

                foreach (var field in ChangeFields.Where(Has))
                {
                    Fail($"`--{field}` describes a Change being proposed, so it goes with `--propose`, not `--{step[0]}`.");
                }
            }
        }

        if (Command == "decision")
        {
            var step = new[] { "propose", "accept", "reject" }.Where(Has).ToList();
            if (step.Count != 1)
            {
                Fail("`decision` needs exactly one of `--propose`, `--accept <id>` or `--reject <id>`.");
            }
            else if (step[0] == "propose")
            {
                var missing = new[] { "title", "gate", "by" }.Where(f => !Has(f)).Select(f => $"`--{f}`").ToList();
                if (missing.Count > 0)
                {
                    Fail($"`decision --propose` needs {string.Join(", ", missing)}.");
                }
            }
            else
            {
                if (!Has("by"))
                {
                    Fail($"`decision --{step[0]}` needs `--by <name>`: who takes the step.");
                }

                foreach (var field in new[] { "title", "gate", "change", "supersedes", "body" }.Where(Has))
                {
                    Fail($"`--{field}` describes a decision being proposed, so it goes with `--propose`, not `--{step[0]}`.");
                }
            }
        }

        if (Command == "log" && Value("record") is { } record && record is not ("change" or "decision"))
        {
            Fail("`--record` is `change` or `decision`.");
        }

        if (Command == "log" && Value("id") is { } id && !Quorfee.Core.Governance.GovernanceContract.IsNumber(id))
        {
            Fail("`--id` is a record's number, of at least four digits, such as `--id 0001`.");
        }

        if (Command == "token")
        {
            if (new[] { "name", "list", "revoke" }.Count(Has) != 1)
            {
                Fail("`token` needs exactly one of `--name <name>`, `--list` or `--revoke <name>`.");
            }

            if (Has("repository"))
            {
                Fail("`token` works in Quorfee's folder for this account, not in a repository, so it takes no `--repository`.");
            }
        }
    }

    private void Fail(string message) => Error ??= message;
}
