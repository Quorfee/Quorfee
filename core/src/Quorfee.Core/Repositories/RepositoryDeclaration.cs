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
public sealed record RepositoryDeclaration(IReadOnlySet<string> Operations, bool RunsOnOwnerMachine, string Access, bool HistoryAlterable, bool Offline)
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

            return new(operations, runs == "owner-machine", access, Flag("history-alterable"), Flag("offline"));
        }
    }
}
