// SPDX-FileCopyrightText: 2026 David Billingham (Quorfee)
//
// SPDX-License-Identifier: MPL-2.0

using System.Text.Json;
using System.Text.Json.Nodes;

namespace Quorfee.Core.Apps;

/// <summary>
/// Takes the part of an export in the neutral history format (repository-history/1) that touched one folder, as the
/// history of a repository of its own with that folder at its root: how an app moves out of its suite with its
/// history (M2-07.R3). Who made each change, when and why are kept exactly.
/// </summary>
internal static class HistoryFilter
{
    /// <summary>
    /// Writes to <paramref name="to"/> an export holding only the changes and proposals of <paramref name="from"/> that
    /// touched <paramref name="prefix"/>, with only those paths, the prefix taken off. Returns how many changes it kept.
    /// </summary>
    /// <remarks>
    /// The kept changes follow one another in their order: where the suite's history branched and joined, the app's is
    /// one line, since a change that didn't touch the app has no place in it. A proposal is kept, from the latest
    /// kept change at or before its base, when it touched the app and some kept change came before it; an
    /// acceptance is kept only with its proposal.
    /// </remarks>
    public static int Keep(string from, string to, string prefix)
    {
        // Both folders are scratch folders the core made for the move, and the file name is fixed, so this isn't traversal.
        var index = JsonNode.Parse(File.ReadAllBytes(Path.Combine(from, "history.json")))!.AsObject(); // nosemgrep
        var order = new Dictionary<string, int>(StringComparer.Ordinal);
        var latestKept = new List<string?>();
        var changes = new JsonArray();
        string? last = null;
        foreach (var change in index["changes"]!.AsArray().OfType<JsonObject>())
        {
            var id = change["id"]!.GetValue<string>();
            order[id] = latestKept.Count;
            var files = Within(change["files"]!.AsArray(), prefix);
            if (files.Count > 0)
            {
                var kept = (JsonObject)change.DeepClone();
                kept["parents"] = last is null ? new JsonArray() : new JsonArray(last);
                kept["files"] = files;
                changes.Add((JsonNode)kept);
                last = id;
            }

            latestKept.Add(last);
        }

        var proposals = new JsonArray();
        foreach (var proposal in index["proposals"]!.AsArray().OfType<JsonObject>())
        {
            var files = Within(proposal["files"]!.AsArray(), prefix);
            var @base = proposal["base"]!.GetValue<string>();
            if (files.Count == 0 || !order.TryGetValue(@base, out var at) || latestKept[at] is not { } keptBase)
            {
                continue;
            }

            var kept = (JsonObject)proposal.DeepClone();
            kept["base"] = keptBase;
            kept["files"] = files;
            proposals.Add((JsonNode)kept);
        }

        // An acceptance and its proposal are kept together, or not at all (the format's rule 4).
        var keptProposals = proposals.OfType<JsonObject>().Select(p => p["id"]!.GetValue<string>()).ToHashSet(StringComparer.Ordinal);
        foreach (var change in changes.OfType<JsonObject>())
        {
            if (change["accepted"] is JsonObject accepted && !keptProposals.Contains(accepted["proposal"]!.GetValue<string>()))
            {
                change.Remove("accepted");
            }
        }

        var acceptedBy = changes.OfType<JsonObject>().Select(c => (c["accepted"] as JsonObject)?["proposal"]?.GetValue<string>()).OfType<string>().ToHashSet(StringComparer.Ordinal);
        foreach (var proposal in proposals.OfType<JsonObject>().Where(p => p["state"]!.GetValue<string>() == "accepted" && !acceptedBy.Contains(p["id"]!.GetValue<string>())).ToList())
        {
            proposals.Remove(proposal);
        }

        Directory.CreateDirectory(Path.Combine(to, "files"));
        foreach (var hash in changes.Concat(proposals).OfType<JsonObject>()
            .SelectMany(item => item["files"]!.AsArray().OfType<JsonObject>())
            .Select(f => f["sha256"]?.GetValue<string>())
            .OfType<string>()
            .Distinct(StringComparer.Ordinal))
        {
            File.Copy(Path.Combine(from, "files", Hash(hash)), Path.Combine(to, "files", hash));
        }

        var result = new JsonObject
        {
            ["format"] = index["format"]!.DeepClone(),
            ["exported-at"] = index["exported-at"]!.DeepClone(),
            ["changes"] = changes,
            ["proposals"] = proposals,
        };
        // A scratch folder the core made, and a fixed name, so this isn't traversal.
        File.WriteAllText(Path.Combine(to, "history.json"), result.ToJsonString(new JsonSerializerOptions { WriteIndented = true }) + "\n"); // nosemgrep
        return changes.Count;
    }

    // The files of a change or proposal under the prefix, with the prefix taken off.
    private static JsonArray Within(JsonArray files, string prefix)
    {
        var within = new JsonArray();
        foreach (var file in files.OfType<JsonObject>())
        {
            var path = file["path"]!.GetValue<string>();
            if (path.StartsWith(prefix, StringComparison.Ordinal) && path.Length > prefix.Length)
            {
                var kept = (JsonObject)file.DeepClone();
                kept["path"] = path[prefix.Length..];
                within.Add((JsonNode)kept);
            }
        }

        return within;
    }

    // A file's name in files/ is its hash, which the export's own index gives: it is checked to be one, so it can't
    // name anything outside the folder.
    private static string Hash(string value) =>
        value.Length == 64 && value.All(c => c is (>= '0' and <= '9') or (>= 'a' and <= 'f'))
            ? value
            : throw new InvalidDataException($"The export names a file by \"{value}\", which isn't a SHA-256 hash.");
}
