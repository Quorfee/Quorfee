// SPDX-FileCopyrightText: 2026 David Billingham (Quorfee)
//
// SPDX-License-Identifier: MPL-2.0

using System.Text;
using System.Text.Json.Nodes;

namespace Quorfee.Core.Repositories;

/// <summary>Who made, proposed, accepted or withdrew a change: a person, or an AI role with its provider and model.</summary>
public sealed record RepositoryActor(string Kind, string Name, string? Provider = null, string? Model = null)
{
    /// <summary>A person, as the profile names them.</summary>
    public static RepositoryActor Person(string name) => new("person", name);

    /// <summary>The actor as the contract writes it.</summary>
    public JsonObject ToJson() => Kind == "person"
        ? new JsonObject { ["kind"] = "person", ["name"] = Name }
        : new JsonObject { ["kind"] = "ai-role", ["role"] = Name, ["provider"] = Provider, ["model"] = Model };
}

/// <summary>One file a change writes, with its whole new content, or removes (<paramref name="Content"/> null).</summary>
public sealed record RepositoryFileChange(string Path, byte[]? Content)
{
    public JsonObject ToJson()
    {
        if (Content is null)
        {
            return new JsonObject { ["path"] = Path, ["action"] = "remove" };
        }

        string? text = null;
        try
        {
            text = new UTF8Encoding(false, throwOnInvalidBytes: true).GetString(Content);
        }
        catch (DecoderFallbackException)
        {
        }

        return text is not null
            ? new JsonObject { ["path"] = Path, ["action"] = "write", ["encoding"] = "utf-8", ["content"] = text }
            : new JsonObject { ["path"] = Path, ["action"] = "write", ["encoding"] = "base64", ["content"] = Convert.ToBase64String(Content) };
    }
}

/// <summary>One recorded change, as history lists it.</summary>
public sealed record RepositoryChange(string Point, IReadOnlyList<string> Parents, string Why, IReadOnlyList<string> Paths);

/// <summary>A proposal the repository keeps: its why, the why it was withdrawn with, and, when asked for by id, the files it writes.</summary>
public sealed record RepositoryProposal(string Id, string State, string Why, string? WithdrawnWhy, IReadOnlyDictionary<string, byte[]> Files);

/// <summary>A place a purge couldn't reach, in plain words, and what can be done about it.</summary>
public sealed record RepositoryUnreached(string Place, IReadOnlyList<string> Options);

/// <summary>What a purge did: the latest point after it, how many changes, proposals and paths held a text, and what it couldn't reach.</summary>
public sealed record RepositoryPurge(string Point, int Changes, int Proposals, int Paths, IReadOnlyList<RepositoryUnreached> Unreached);

/// <summary>The outcome of one operation: done with its value, or why not, with any informers.</summary>
public sealed record RepositoryOutcome<T>(AdapterStatus Status, T? Value, string? Reason, IReadOnlyList<AdapterInformer> Informers)
{
    public bool Done => Status == AdapterStatus.Done;
}

/// <summary>
/// A repository adapter, reached only through the repository capability's operations (ADR 0010) and the adapter
/// protocol (ADR 0003). The core binds to this capability and never to a technology: what an adapter does inside is
/// its own. Points and proposal ids are the adapter's, passed back as they came and never written into a file
/// Quorfee keeps (the contract's rule 2).
/// </summary>
public sealed class RepositoryAdapter(string id, RepositoryDeclaration declaration, IAdapterProgram program)
{
    /// <summary>The adapter's id, <c>&lt;publisher&gt;/&lt;name&gt;</c>, as the profile binds it.</summary>
    public string Id { get; } = id;

    /// <summary>What the adapter declares.</summary>
    public RepositoryDeclaration Declaration { get; } = declaration;

    /// <summary>Records a change to the accepted state, from <paramref name="base"/> if given. Returns the new point.</summary>
    public RepositoryOutcome<string> Record(string folder, RepositoryActor by, string why, IReadOnlyList<RepositoryFileChange> files, string? @base = null)
    {
        var input = new JsonObject { ["by"] = by.ToJson(), ["why"] = why, ["files"] = new JsonArray([.. files.Select(f => (JsonNode)f.ToJson())]) };
        if (@base is not null)
        {
            input["base"] = @base;
        }

        return Call(folder, "record", input, r => Text(r["point"]));
    }

    /// <summary>Reads files and folders at a point, or as accepted now. Returns each file's path and bytes.</summary>
    public RepositoryOutcome<IReadOnlyDictionary<string, byte[]>> Read(string folder, IReadOnlyList<string> paths, string? at = null)
    {
        var input = new JsonObject { ["paths"] = new JsonArray([.. paths.Select(p => (JsonNode)p)]) };
        if (at is not null)
        {
            input["at"] = at;
        }

        return Call<IReadOnlyDictionary<string, byte[]>>(folder, "read", input, r =>
        {
            var files = new SortedDictionary<string, byte[]>(StringComparer.Ordinal);
            foreach (var file in (r["files"] as JsonArray ?? []).OfType<JsonObject>())
            {
                var path = Text(file["path"]);
                var content = Text(file["content"]);
                if (path is null || content is null)
                {
                    return null;
                }

                files[path] = Text(file["encoding"]) == "base64" ? Convert.FromBase64String(content) : Encoding.UTF8.GetBytes(content);
            }

            return files;
        });
    }

    /// <summary>The recorded changes, newest first: those touching <paramref name="path"/>, if given, up to <paramref name="limit"/>.</summary>
    public RepositoryOutcome<IReadOnlyList<RepositoryChange>> History(string folder, string? path = null, int? limit = null)
    {
        var input = new JsonObject();
        if (path is not null)
        {
            input["path"] = path;
        }

        if (limit is not null)
        {
            input["limit"] = limit.Value;
        }

        return Call<IReadOnlyList<RepositoryChange>>(folder, "history", input, r =>
        {
            var changes = new List<RepositoryChange>();
            foreach (var change in (r["changes"] as JsonArray ?? []).OfType<JsonObject>())
            {
                var point = Text(change["id"]);
                if (point is null)
                {
                    return null;
                }

                var parents = (change["parents"] as JsonArray ?? []).Select(Text).OfType<string>().ToList();
                var paths = (change["files"] as JsonArray ?? []).OfType<JsonObject>().Select(f => Text(f["path"])).OfType<string>().ToList();
                changes.Add(new(point, parents, Text(change["why"]) ?? "", paths));
            }

            return changes;
        });
    }

    /// <summary>
    /// The proposals the repository keeps, open, accepted and withdrawn, each with the files it writes: listed, then each
    /// asked for by its id, since the list gives no files.
    /// </summary>
    public RepositoryOutcome<IReadOnlyList<RepositoryProposal>> Proposals(string folder)
    {
        var listed = Call<IReadOnlyList<string>>(folder, "proposals", [], r => (r["proposals"] as JsonArray)?.OfType<JsonObject>().Select(p => Text(p["id"])).OfType<string>().ToList());
        if (!listed.Done)
        {
            return new(listed.Status, null, listed.Reason, listed.Informers);
        }

        var proposals = new List<RepositoryProposal>();
        foreach (var id in listed.Value!)
        {
            var one = Call(folder, "proposals", new JsonObject { ["id"] = id }, r =>
            {
                if ((r["proposals"] as JsonArray)?.OfType<JsonObject>().FirstOrDefault() is not { } p)
                {
                    return null;
                }

                var files = new SortedDictionary<string, byte[]>(StringComparer.Ordinal);
                foreach (var file in (p["files"] as JsonArray ?? []).OfType<JsonObject>())
                {
                    if (Text(file["path"]) is { } path && Text(file["content"]) is { } content)
                    {
                        files[path] = Text(file["encoding"]) == "base64" ? Convert.FromBase64String(content) : Encoding.UTF8.GetBytes(content);
                    }
                }

                return new RepositoryProposal(id, Text(p["state"]) ?? "", Text(p["why"]) ?? "", Text(p["withdrawn"]?["why"]), files);
            });
            if (!one.Done)
            {
                return new(one.Status, null, one.Reason, one.Informers);
            }

            proposals.Add(one.Value!);
        }

        return new(AdapterStatus.Done, proposals, null, []);
    }

    /// <summary>Whether the adapter offers the optional purge operation (repository/1, ADR 0013).</summary>
    public bool Purges => Declaration.Operations.Contains("purge");

    /// <summary>
    /// Purges every text from everything the repository keeps, history included, once the purge's Change has passed its
    /// gate (the optional purge operation, ADR 0013). Returns how much held a text, and the places the adapter knows may
    /// still hold one, never the texts.
    /// </summary>
    public RepositoryOutcome<RepositoryPurge> Purge(string folder, IReadOnlyList<string> texts, RepositoryActor by, string gate, string change)
    {
        var input = new JsonObject
        {
            ["texts"] = new JsonArray([.. texts.Select(x => (JsonNode)x)]),
            ["by"] = by.ToJson(),
            ["gate"] = gate,
            ["change"] = change,
        };
        return Call(folder, "purge", input, r =>
        {
            var point = Text(r["point"]);
            if (point is null || r["found"] is not JsonObject found || r["unreached"] is not JsonArray unreached)
            {
                return null;
            }

            var places = new List<RepositoryUnreached>();
            foreach (var place in unreached.OfType<JsonObject>())
            {
                var where = Text(place["place"]);
                var options = (place["options"] as JsonArray ?? []).Select(Text).OfType<string>().ToList();
                if (where is null || options.Count == 0)
                {
                    return null;
                }

                places.Add(new(where, options));
            }

            return new RepositoryPurge(point, Number(found["changes"]), Number(found["proposals"]), Number(found["paths"]), places);
        });
    }

    /// <summary>Exports the whole repository, history included, in the neutral history format, into an empty folder.</summary>
    public RepositoryOutcome<(int Changes, int Proposals)> Export(string folder, string to) =>
        Call<(int, int)>(folder, "export", new JsonObject { ["to"] = to }, r => (Number(r["changes"]), Number(r["proposals"])));

    /// <summary>Builds the repository from an export in the neutral history format.</summary>
    public RepositoryOutcome<(int Changes, int Proposals)> Import(string folder, string from) =>
        Call<(int, int)>(folder, "import", new JsonObject { ["from"] = from }, r => (Number(r["changes"]), Number(r["proposals"])));

    private RepositoryOutcome<T> Call<T>(string folder, string operation, JsonObject input, Func<JsonObject, T?> read)
    {
        if (!Declaration.Operations.Contains(operation))
        {
            return new(AdapterStatus.Refused, default, $"The repository adapter {Id} doesn't offer {operation}.", []);
        }

        var response = program.Run("repository", operation, input, folder);
        if (response.Status != AdapterStatus.Done)
        {
            return new(response.Status, default, response.Status == AdapterStatus.NeedsChoice ? null : response.Reason, response.Informers);
        }

        T? value;
        bool allowed;
        try
        {
            value = read(response.Result);
            allowed = value is not null;
        }
        catch (Exception e) when (e is FormatException or InvalidOperationException)
        {
            value = default;
            allowed = false;
        }

        return !allowed
            ? new(AdapterStatus.Failed, default, $"The repository adapter {Id} answered {operation} with a result the repository contract doesn't allow.", response.Informers)
            : new(AdapterStatus.Done, value, null, response.Informers);
    }

    private static string? Text(JsonNode? node) => node is JsonValue v && v.TryGetValue<string>(out var s) ? s : null;

    private static int Number(JsonNode? node) => node is JsonValue v && v.TryGetValue<int>(out var n) && n >= 0 ? n : throw new FormatException("not a count");
}
