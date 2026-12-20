// SPDX-FileCopyrightText: 2026 David Billingham (Quorfee)
//
// SPDX-License-Identifier: MPL-2.0

using System.Text.Json;
using Quorfee.Core.Suites;

namespace Quorfee.Core.Repositories;

/// <summary>
/// What a repository adapter declares about the repository capability (contracts/capabilities/repository,
/// <c>repository/1</c>): the operations it offers, where it runs and its limits. Until the adapter manifest is written
/// (M4-03), it is <c>repository.json</c> at the adapter package's root (the contract's decision 2).
/// </summary>
/// <param name="Operations">Every operation it offers.</param>
/// <param name="RunsOnOwnerMachine">Whether it keeps the repository on the owner's own machine, rather than hosted.</param>
/// <param name="Access">The finest access it can grant: <c>none</c>, <c>repository</c>, <c>folder</c> or <c>file</c>.</param>
/// <param name="HistoryAlterable">Whether recorded history could be altered outside Quorfee.</param>
/// <param name="Offline">Whether every operation works with no network.</param>
/// <param name="OwnFolders">The folders at the repository's root where the adapter keeps its own data.</param>
/// <param name="Package">Who the adapter is and how to start it, until the adapter manifest holds it (M4-03); null when it doesn't say.</param>
public sealed record RepositoryDeclaration(IReadOnlySet<string> Operations, bool RunsOnOwnerMachine, string Access, bool HistoryAlterable, bool Offline, IReadOnlyList<string> OwnFolders, RepositoryPackage? Package)
{
    /// <summary>The declaration's file name, at the adapter package's root.</summary>
    public const string FileName = "repository.json";

    /// <summary>The capability contract and major version this core speaks.</summary>
    public const string Contract = "repository/1";

    /// <summary>The ten operations every adapter of this contract version offers.</summary>
    public static readonly IReadOnlyList<string> RequiredOperations = ["read", "history", "record", "propose", "proposals", "accept", "withdraw", "access", "export", "import"];

    private static readonly string[] AccessLevels = ["none", "repository", "folder", "file"];

    /// <summary>
    /// Reads a declaration, adding a problem for each way it falls short of the contract. Returns null when it
    /// can't be used.
    /// </summary>
    public static RepositoryDeclaration? Read(string json, string path, List<SuiteProblem> problems)
    {
        JsonDocument document;
        try
        {
            document = JsonDocument.Parse(json);
        }
        catch (JsonException e)
        {
            problems.Add(new("adapter-invalid", path, $"The repository adapter's declaration isn't JSON: {e.Message}"));
            return null;
        }

        using (document)
        {
            var root = document.RootElement;
            string? Text(string name) => root.ValueKind == JsonValueKind.Object && root.TryGetProperty(name, out var v) && v.ValueKind == JsonValueKind.String ? v.GetString() : null;
            if (Text("capability") != "repository")
            {
                problems.Add(new("adapter-invalid", path, "The adapter's declaration isn't for the repository capability."));
                return null;
            }

            if (Text("contract") != Contract)
            {
                problems.Add(new("adapter-contract", path, $"The adapter meets {Text("contract") ?? "no stated contract"}, and this version of quorfee speaks {Contract}."));
                return null;
            }

            var operations = new HashSet<string>(StringComparer.Ordinal);
            if (root.TryGetProperty("operations", out var ops) && ops.ValueKind == JsonValueKind.Array)
            {
                foreach (var op in ops.EnumerateArray().Where(o => o.ValueKind == JsonValueKind.String))
                {
                    operations.Add(op.GetString()!);
                }
            }

            var missing = RequiredOperations.Where(o => !operations.Contains(o)).ToList();
            if (missing.Count > 0)
            {
                problems.Add(new("adapter-invalid", path, $"The adapter doesn't offer every operation {Contract} needs: {string.Join(", ", missing)} missing."));
                return null;
            }

            var runs = Text("runs");
            if (runs is not ("owner-machine" or "hosted") || !root.TryGetProperty("limits", out var limits) || limits.ValueKind != JsonValueKind.Object)
            {
                problems.Add(new("adapter-invalid", path, "The adapter's declaration doesn't say where it runs and what its limits are."));
                return null;
            }

            bool Flag(string name) => limits.TryGetProperty(name, out var v) && v.ValueKind == JsonValueKind.True;
            var access = limits.TryGetProperty("access", out var a) && a.ValueKind == JsonValueKind.String ? a.GetString()! : "";
            if (!AccessLevels.Contains(access))
            {
                problems.Add(new("adapter-invalid", path, "The adapter's declaration doesn't say what access it can grant."));
                return null;
            }

            var own = new List<string>();
            if (root.TryGetProperty("own-folders", out var folders) && folders.ValueKind == JsonValueKind.Array)
            {
                foreach (var folder in folders.EnumerateArray())
                {
                    var name = folder.ValueKind == JsonValueKind.String ? folder.GetString()! : "";
                    if (name.Length == 0 || name is "." or ".." || name.IndexOfAny(['/', '\\']) >= 0 || name.Any(char.IsControl))
                    {
                        problems.Add(new("adapter-invalid", path, "The adapter's declaration names an own folder that isn't one folder at the repository's root."));
                        return null;
                    }

                    own.Add(name);
                }
            }

            RepositoryPackage? package = null;
            if (root.TryGetProperty("package", out var p))
            {
                package = RepositoryPackage.Read(p);
                if (package is null)
                {
                    problems.Add(new("adapter-invalid", path, "The adapter's package doesn't say its id, its name, whether it is free and how to start it."));
                    return null;
                }
            }

            return new(operations, runs == "owner-machine", access, Flag("history-alterable"), Flag("offline"), own, package);
        }
    }
}

/// <summary>
/// Who a repository adapter is and how its program is started, from its declaration's interim <c>package</c>, until
/// the adapter manifest holds it (M4-03; the owner's choice, 20 December 2026).
/// </summary>
/// <param name="Id">Its id, <c>&lt;publisher&gt;/&lt;name&gt;</c>, as the profile binds it.</param>
/// <param name="Name">Its name, in plain words.</param>
/// <param name="Free">Whether it, and what it wraps, cost nothing to buy or subscribe to.</param>
/// <param name="Run">Ways to start its program, tried in order: each a program and its arguments.</param>
public sealed partial record RepositoryPackage(string Id, string Name, bool Free, IReadOnlyList<IReadOnlyList<string>> Run)
{
    internal static RepositoryPackage? Read(JsonElement p)
    {
        if (p.ValueKind != JsonValueKind.Object)
        {
            return null;
        }

        string? Text(string name) => p.TryGetProperty(name, out var v) && v.ValueKind == JsonValueKind.String ? v.GetString() : null;
        var id = Text("id");
        var name = Text("name");
        if (id is null || !AdapterId().IsMatch(id) || string.IsNullOrWhiteSpace(name) || !p.TryGetProperty("free", out var free) || free.ValueKind is not (JsonValueKind.True or JsonValueKind.False))
        {
            return null;
        }

        var run = new List<IReadOnlyList<string>>();
        if (p.TryGetProperty("run", out var ways) && ways.ValueKind == JsonValueKind.Array)
        {
            foreach (var way in ways.EnumerateArray())
            {
                if (way.ValueKind != JsonValueKind.Array)
                {
                    return null;
                }

                var command = way.EnumerateArray().Select(a => a.ValueKind == JsonValueKind.String ? a.GetString() : null).ToList();
                if (command.Count == 0 || command.Any(string.IsNullOrEmpty))
                {
                    return null;
                }

                run.Add(command!);
            }
        }

        return run.Count == 0 ? null : new(id, name, free.ValueKind == JsonValueKind.True, run);
    }

    [System.Text.RegularExpressions.GeneratedRegex("^[a-z](?:[a-z0-9]|-(?=[a-z0-9]))*/[a-z](?:[a-z0-9]|-(?=[a-z0-9]))*$", System.Text.RegularExpressions.RegexOptions.CultureInvariant, matchTimeoutMilliseconds: 1000)]
    private static partial System.Text.RegularExpressions.Regex AdapterId();
}
