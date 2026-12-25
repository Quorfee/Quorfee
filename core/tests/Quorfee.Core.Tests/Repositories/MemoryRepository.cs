// SPDX-FileCopyrightText: 2026 David Billingham (Quorfee)
//
// SPDX-License-Identifier: MPL-2.0

using System.Security.Cryptography;
using System.Text;
using System.Text.Json.Nodes;
using Quorfee.Core.Repositories;
using Quorfee.Core.Suites;

namespace Quorfee.Core.Tests.Repositories;

/// <summary>
/// A repository adapter's program kept in memory, one repository per folder, for the tests: record, read, history,
/// export and import, as the repository capability says. Import writes the files into the folder, as a real adapter's
/// working copy would hold them.
/// </summary>
internal sealed class MemoryRepository : IAdapterProgram
{
    public const string Declaration = """
        {"capability":"repository","contract":"repository/1",
         "operations":["read","history","record","propose","proposals","accept","withdraw","access","export","import"],
         "runs":"owner-machine",
         "limits":{"access":"none","history-alterable":true,"largest-file-bytes":null,"binary-files":true,"offline":true},
         "own-folders":[".store"],
         "package":{"id":"example/memory","name":"Example memory","free":true,"run":[["example-runtime","./adapter"]]}}
        """;

    private readonly Dictionary<string, List<Change>> repositories = new(StringComparer.Ordinal);
    private int points;

    /// <summary>Operations to refuse, by name, each the given number of times.</summary>
    public Dictionary<string, int> Refuse { get; } = new(StringComparer.Ordinal);

    public List<(string Operation, JsonObject Input, string Folder)> Requests { get; } = [];

    /// <summary>Whether the adapter offers the optional <c>purge</c>, and so declares it.</summary>
    public bool Purges { get; init; }

    /// <summary>The installed adapter running this program.</summary>
    public InstalledAdapter Installed(string id = "example/memory")
    {
        var text = Declaration.Replace("example/memory", id, StringComparison.Ordinal);
        if (Purges)
        {
            text = text.Replace("\"import\"]", "\"import\",\"purge\"]", StringComparison.Ordinal);
        }

        var declaration = RepositoryDeclaration.Read(text, "repository.json", []) ?? throw new InvalidOperationException("The test declaration isn't valid.");
        return new InstalledAdapter("adapter", declaration) { Program = this };
    }

    /// <summary>The changes recorded in a folder's repository, oldest first.</summary>
    public IReadOnlyList<Change> History(string folder) => repositories.TryGetValue(Path.GetFullPath(folder), out var changes) ? changes : [];

    public AdapterResponse Run(string capability, string operation, JsonObject input, string workingFolder)
    {
        Requests.Add((operation, (JsonObject)input.DeepClone(), workingFolder));
        if (Refuse.TryGetValue(operation, out var left) && left > 0)
        {
            Refuse[operation] = left - 1;
            return new(AdapterStatus.Refused, new JsonObject { ["reason"] = $"The test refuses {operation}." }, []);
        }

        var folder = Path.GetFullPath(workingFolder);
        if (!repositories.TryGetValue(folder, out var changes))
        {
            repositories[folder] = changes = [];
        }

        return operation switch
        {
            "record" => Record(changes, input),
            "read" => Read(changes, input),
            "history" => HistoryOf(changes, input),
            "export" => Export(changes, input),
            "import" => Import(changes, folder, input),
            "purge" when Purges => Purge(changes, input),
            _ => new(AdapterStatus.Refused, new JsonObject { ["reason"] = $"The test adapter doesn't do {operation}." }, []),
        };
    }

    private static AdapterResponse Done(JsonObject result) => new(AdapterStatus.Done, result, []);

    private AdapterResponse Record(List<Change> changes, JsonObject input)
    {
        var state = changes.Count == 0 ? new SortedDictionary<string, byte[]>(StringComparer.Ordinal) : new SortedDictionary<string, byte[]>(changes[^1].State, StringComparer.Ordinal);
        var paths = new List<string>();
        foreach (var file in input["files"]!.AsArray().OfType<JsonObject>())
        {
            var path = file["path"]!.GetValue<string>();
            paths.Add(path);
            if (file["action"]?.GetValue<string>() == "remove")
            {
                state.Remove(path);
            }
            else
            {
                var content = file["content"]!.GetValue<string>();
                state[path] = file["encoding"]?.GetValue<string>() == "base64" ? Convert.FromBase64String(content) : Encoding.UTF8.GetBytes(content);
            }
        }

        var change = new Change($"p{++points}", changes.Count == 0 ? [] : [changes[^1].Point], input["by"]!.DeepClone().AsObject(), $"2026-12-20T10:{points:00}:00Z", input["why"]!.GetValue<string>(), paths, state);
        changes.Add(change);
        return Done(new JsonObject { ["point"] = change.Point });
    }

    // Replaces each text with the placeholder in every change's files, paths and reason, keeping every change's point,
    // parents, actor and time (repository capability, purge rules 1 and 4). Renaming collisions aren't checked here.
    private static AdapterResponse Purge(List<Change> changes, JsonObject input)
    {
        var texts = input["texts"]!.AsArray().Select(t => t!.GetValue<string>()).Where(t => t.Length > 0).OrderByDescending(t => t.Length).ToList();
        string Clean(string value, string placeholder) => texts.Aggregate(value, (v, t) => v.Replace(t, placeholder, StringComparison.Ordinal));
        byte[] CleanBytes(byte[] bytes)
        {
            foreach (var t in texts.Select(Encoding.UTF8.GetBytes))
            {
                var found = bytes.AsSpan().IndexOf(t);
                while (found >= 0)
                {
                    bytes = [.. bytes[..found], .. "[purged]"u8.ToArray(), .. bytes[(found + t.Length)..]];
                    found = bytes.AsSpan().IndexOf(t);
                }
            }

            return bytes;
        }

        var rewritten = 0;
        var renamed = new HashSet<string>(StringComparer.Ordinal);
        for (var i = 0; i < changes.Count; i++)
        {
            var c = changes[i];
            var state = new SortedDictionary<string, byte[]>(StringComparer.Ordinal);
            foreach (var (path, bytes) in c.State)
            {
                var newPath = Clean(path, "purged");
                if (newPath != path)
                {
                    renamed.Add(path);
                }

                state[newPath] = CleanBytes(bytes);
            }

            var purged = c with { Why = Clean(c.Why, "[purged]"), Paths = [.. c.Paths.Select(p => Clean(p, "purged"))], State = state };
            if (purged.Why != c.Why || !purged.Paths.SequenceEqual(c.Paths) || c.State.Any(f => !state.TryGetValue(Clean(f.Key, "purged"), out var b) || !b.AsSpan().SequenceEqual(f.Value)))
            {
                rewritten++;
            }

            changes[i] = purged;
        }

        return Done(new JsonObject
        {
            ["point"] = changes.Count == 0 ? null : changes[^1].Point,
            ["found"] = new JsonObject { ["files"] = new JsonArray(), ["changes"] = rewritten, ["proposals"] = 0, ["paths"] = renamed.Count },
            ["unreached"] = new JsonArray(),
        });
    }

    private static AdapterResponse Read(List<Change> changes, JsonObject input)
    {
        var at = input["at"]?.GetValue<string>();
        var change = at is null ? changes.LastOrDefault() : changes.FirstOrDefault(c => c.Point == at);
        if (change is null)
        {
            return new(AdapterStatus.Refused, new JsonObject { ["reason"] = "Nothing recorded there." }, []);
        }

        var files = new JsonArray();
        var missing = new JsonArray();
        foreach (var path in input["paths"]!.AsArray().Select(p => p!.GetValue<string>()))
        {
            var found = change.State.Where(f => f.Key == path || f.Key.StartsWith(path + "/", StringComparison.Ordinal)).ToList();
            if (found.Count == 0)
            {
                missing.Add((JsonNode)path);
            }

            foreach (var (p, bytes) in found)
            {
                files.Add((JsonNode)new JsonObject { ["path"] = p, ["encoding"] = "base64", ["content"] = Convert.ToBase64String(bytes) });
            }
        }

        return Done(new JsonObject { ["at"] = change.Point, ["files"] = files, ["missing"] = missing });
    }

    private static AdapterResponse HistoryOf(List<Change> changes, JsonObject input)
    {
        var path = input["path"]?.GetValue<string>();
        var listed = new JsonArray();
        foreach (var change in Enumerable.Reverse(changes).Where(c => path is null || c.Paths.Any(p => p == path || p.StartsWith(path + "/", StringComparison.Ordinal))))
        {
            listed.Add((JsonNode)new JsonObject
            {
                ["id"] = change.Point,
                ["parents"] = new JsonArray([.. change.Parents.Select(p => (JsonNode)p)]),
                ["by"] = change.By.DeepClone(),
                ["time"] = change.Time,
                ["why"] = change.Why,
                ["files"] = new JsonArray([.. change.Paths.Select(p => (JsonNode)new JsonObject { ["path"] = p, ["action"] = change.State.ContainsKey(p) ? "write" : "remove" })]),
            });
        }

        return Done(new JsonObject { ["changes"] = listed });
    }

    private static AdapterResponse Export(List<Change> changes, JsonObject input)
    {
        var to = input["to"]!.GetValue<string>();
        Directory.CreateDirectory(Path.Combine(to, "files"));
        var listed = new JsonArray();
        foreach (var change in changes)
        {
            var files = new JsonArray();
            foreach (var path in change.Paths)
            {
                if (change.State.TryGetValue(path, out var bytes))
                {
                    var hash = Convert.ToHexStringLower(SHA256.HashData(bytes));
                    File.WriteAllBytes(Path.Combine(to, "files", hash), bytes);
                    files.Add((JsonNode)new JsonObject { ["path"] = path, ["action"] = "write", ["sha256"] = hash });
                }
                else
                {
                    files.Add((JsonNode)new JsonObject { ["path"] = path, ["action"] = "remove" });
                }
            }

            listed.Add((JsonNode)new JsonObject
            {
                ["id"] = change.Point,
                ["parents"] = new JsonArray([.. change.Parents.Select(p => (JsonNode)p)]),
                ["by"] = change.By.DeepClone(),
                ["time"] = change.Time,
                ["why"] = change.Why,
                ["files"] = files,
            });
        }

        var index = new JsonObject { ["format"] = "repository-history/1", ["exported-at"] = "2026-12-20T12:00:00Z", ["changes"] = listed, ["proposals"] = new JsonArray() };
        File.WriteAllText(Path.Combine(to, "history.json"), index.ToJsonString());
        return Done(new JsonObject { ["changes"] = changes.Count, ["proposals"] = 0 });
    }

    private AdapterResponse Import(List<Change> changes, string folder, JsonObject input)
    {
        if (changes.Count > 0)
        {
            return new(AdapterStatus.Refused, new JsonObject { ["reason"] = "This repository already has history." }, []);
        }

        var from = input["from"]!.GetValue<string>();
        var index = JsonNode.Parse(File.ReadAllText(Path.Combine(from, "history.json")))!.AsObject();
        var ids = new JsonObject();
        foreach (var change in index["changes"]!.AsArray().OfType<JsonObject>())
        {
            var state = changes.Count == 0 ? new SortedDictionary<string, byte[]>(StringComparer.Ordinal) : new SortedDictionary<string, byte[]>(changes[^1].State, StringComparer.Ordinal);
            var paths = new List<string>();
            foreach (var file in change["files"]!.AsArray().OfType<JsonObject>())
            {
                var path = file["path"]!.GetValue<string>();
                paths.Add(path);
                if (file["action"]!.GetValue<string>() == "remove")
                {
                    state.Remove(path);
                }
                else
                {
                    state[path] = File.ReadAllBytes(Path.Combine(from, "files", file["sha256"]!.GetValue<string>()));
                }
            }

            var parents = change["parents"]!.AsArray().Select(p => ids[p!.GetValue<string>()]!.GetValue<string>()).ToList();
            var made = new Change($"p{++points}", parents, change["by"]!.DeepClone().AsObject(), change["time"]!.GetValue<string>(), change["why"]!.GetValue<string>(), paths, state);
            ids[change["id"]!.GetValue<string>()] = made.Point;
            changes.Add(made);
        }

        foreach (var (path, bytes) in changes.LastOrDefault()?.State ?? [])
        {
            var file = Path.Combine(folder, path);
            Directory.CreateDirectory(Path.GetDirectoryName(file)!);
            File.WriteAllBytes(file, bytes);
        }

        return Done(new JsonObject { ["changes"] = changes.Count, ["proposals"] = 0, ["ids"] = ids });
    }

    /// <summary>One recorded change, with the whole state it leaves.</summary>
    public sealed record Change(string Point, IReadOnlyList<string> Parents, JsonObject By, string Time, string Why, IReadOnlyList<string> Paths, SortedDictionary<string, byte[]> State);
}

/// <summary>Helpers for the tests that make suites through a repository adapter.</summary>
internal static class Provisioned
{
    /// <summary>Makes a suite at <paramref name="root"/> through the adapter, as quorfee init does.</summary>
    public static SuiteRepository Suite(string root, string release, InstalledAdapter adapter)
    {
        var suite = new SuiteRepository(root, [adapter]);
        var report = suite.Init(release, "Example Suite", "example-suite", new PlaceholderProfileInterview(), adapter, RepositoryActor.Person("Sam Example"));
        if (report.Outcome != SuiteOutcome.Done)
        {
            throw new InvalidOperationException(string.Join("; ", report.Problems));
        }

        return suite;
    }

    /// <summary>Writes files into a suite and records them through the adapter.</summary>
    public static void Record(SuiteRepository suite, InstalledAdapter adapter, string why, params (string Path, string? Text)[] files)
    {
        foreach (var (path, text) in files)
        {
            var file = Path.Combine(suite.Root, path);
            if (text is null)
            {
                File.Delete(file);
                continue;
            }

            Directory.CreateDirectory(Path.GetDirectoryName(file)!);
            File.WriteAllText(file, text);
        }

        var recorded = adapter.Open().Record(suite.Root, RepositoryActor.Person("Sam Example"), why, [.. files.Select(f => new RepositoryFileChange(f.Path, f.Text is null ? null : Encoding.UTF8.GetBytes(f.Text)))]);
        if (!recorded.Done)
        {
            throw new InvalidOperationException(recorded.Reason);
        }
    }
}
