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
        ["init"] = ["name", "id", "bundle", "app"],
        ["status"] = [],
        ["upgrade"] = ["bundle", "roll-back", "reinstall"],
        ["serve"] = ["http", "port", "bundle"],
        ["token"] = ["name", "list", "revoke"],
        ["chat"] = [],
    };

    /// <summary>Flags every command takes.</summary>
    public static readonly IReadOnlyList<string> Global = ["help", "version", "json", "non-interactive", "repository"];

    private static readonly HashSet<string> TakesValue = new(StringComparer.Ordinal) { "repository", "name", "id", "bundle", "port", "revoke" };

    private static readonly HashSet<string> Known = new(Global.Concat(Commands.Values.SelectMany(f => f)), StringComparer.Ordinal);

    private readonly Dictionary<string, string?> flags = new(StringComparer.Ordinal);

    private CommandLine()
    {
    }

    /// <summary>The command named, if any.</summary>
    public string? Command { get; private set; }

    /// <summary>Why the command line isn't usable, or null when it is.</summary>
    public string? Error { get; private set; }

    public bool Has(string flag) => flags.ContainsKey(flag);

    public string? Value(string flag) => flags.TryGetValue(flag, out var value) ? value : null;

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

            if (!line.flags.TryAdd(name, value))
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
            Fail($"`{Command}` isn't a command quorfee knows. The commands are init, status, upgrade, serve, token and chat.");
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

        if (Command == "serve" && Has("port") && !Has("http"))
        {
            Fail("`--port` is for the HTTP endpoint, so it needs `--http`.");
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
