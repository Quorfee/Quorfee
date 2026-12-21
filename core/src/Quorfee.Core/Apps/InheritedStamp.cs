// SPDX-FileCopyrightText: 2026 David Billingham (Quorfee)
//
// SPDX-License-Identifier: MPL-2.0

using System.Security.Cryptography;
using System.Text.Json;
using Quorfee.Core.Bundles;
using Quorfee.Core.Suites;

namespace Quorfee.Core.Apps;

/// <summary>One file of an inherited copy: its path in the suite, which is also its path in the copy, and its hash.</summary>
public sealed record InheritedFile(string Path, string Sha256);

/// <summary>
/// A standalone app's <c>.quorfee/inherited/inherited.json</c> (contracts/app, format inherited/1): the suite and
/// suite version the pinned copy beside it was taken from, every file in it with its hash, and one integrity hash.
/// </summary>
public sealed record InheritedStamp(string Suite, string SuiteVersion, string? Source, IReadOnlyList<InheritedFile> Files, string Integrity)
{
    private const string StampPath = AppContract.InheritedFolder + "/" + AppContract.StampName;

    /// <summary>
    /// Writes the stamp for a copy of <paramref name="files"/>, by their paths in the suite, at suite version
    /// <paramref name="suiteVersion"/> of <paramref name="suite"/>, with its integrity hash (the contract's rules 2 to
    /// 4). Indented, with a final line break.
    /// </summary>
    public static byte[] Render(string suite, string suiteVersion, string? source, IReadOnlyDictionary<string, byte[]> files)
    {
        byte[] Write(string? integrity)
        {
            using var stream = new MemoryStream();
            using (var w = new Utf8JsonWriter(stream, new JsonWriterOptions { Indented = true, Encoder = System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping }))
            {
                w.WriteStartObject();
                w.WriteString("format", AppContract.StampFormat);
                w.WriteString("suite", suite);
                w.WriteString("suite-version", suiteVersion);
                if (source is not null)
                {
                    w.WriteString("source", source);
                }

                w.WriteStartArray("files");
                foreach (var path in files.Keys.OrderBy(p => p, StringComparer.Ordinal))
                {
                    w.WriteStartObject();
                    w.WriteString("path", path);
                    w.WriteString("sha256", Convert.ToHexStringLower(SHA256.HashData(files[path])));
                    w.WriteEndObject();
                }

                w.WriteEndArray();
                if (integrity is not null)
                {
                    w.WriteStartObject("integrity");
                    w.WriteString("sha256", integrity);
                    w.WriteEndObject();
                }

                w.WriteEndObject();
            }

            stream.WriteByte((byte)'\n');
            return stream.ToArray();
        }

        using var unsigned = JsonDocument.Parse(Write(null));
        return Write(Convert.ToHexStringLower(SHA256.HashData(CanonicalJson.Serialize(unsigned.RootElement, omit: "integrity"))));
    }

    /// <summary>
    /// Reads and checks a stamp: its fields, its list's order and its integrity hash (the contract's rules 1, 2 and
    /// 4). Returns null, with the problems, when it isn't valid. The copy itself is checked by <see cref="CheckCopy"/>.
    /// </summary>
    public static InheritedStamp? Read(byte[] bytes, List<SuiteProblem> problems)
    {
        JsonDocument document;
        try
        {
            document = JsonDocument.Parse(bytes);
        }
        catch (JsonException e)
        {
            problems.Add(new("stamp-unreadable", StampPath, $"The inherited copy's stamp isn't JSON: {e.Message}"));
            return null;
        }

        using (document)
        {
            var root = document.RootElement;
            if (root.ValueKind != JsonValueKind.Object)
            {
                problems.Add(new("stamp-invalid", StampPath, "The inherited copy's stamp isn't a JSON object."));
                return null;
            }

            var format = Text(root, "format");
            if (format != AppContract.StampFormat)
            {
                problems.Add(new(format is null ? "format-missing" : "format-unknown", StampPath, format is null
                    ? "The inherited copy's stamp has no `format`, so there is no telling which contract it follows."
                    : $"The inherited copy's stamp is in format `{format}`, and this version of Quorfee reads only `{AppContract.StampFormat}`. It isn't guessed at."));
                return null;
            }

            var before = problems.Count;
            var suite = Text(root, "suite");
            if (suite is null || !AppContract.IsId(suite))
            {
                problems.Add(new("stamp-invalid", StampPath, "The inherited copy's stamp has no `suite`, or it isn't a suite id."));
            }

            var version = Text(root, "suite-version");
            if (version is null || !AppContract.IsVersion(version))
            {
                problems.Add(new("stamp-invalid", StampPath, "The inherited copy's stamp has no `suite-version`, or it isn't a semantic version."));
            }

            string? source = null;
            if (root.TryGetProperty("source", out var sourceElement))
            {
                source = sourceElement.ValueKind == JsonValueKind.String ? sourceElement.GetString() : null;
                if (source is null || !AppContract.IsSource(source))
                {
                    problems.Add(new("stamp-invalid", StampPath, "The inherited copy's stamp's `source` isn't one line of text."));
                }
            }

            var files = new List<InheritedFile>();
            if (!root.TryGetProperty("files", out var filesElement) || filesElement.ValueKind != JsonValueKind.Array)
            {
                problems.Add(new("stamp-invalid", StampPath, "The inherited copy's stamp has no `files` list."));
            }
            else
            {
                foreach (var item in filesElement.EnumerateArray())
                {
                    var path = item.ValueKind == JsonValueKind.Object ? Text(item, "path") : null;
                    var sha = item.ValueKind == JsonValueKind.Object ? Text(item, "sha256") : null;
                    if (path is null || sha is null || !AppContract.IsInheritedPath(path) || !AppContract.IsSha256(sha))
                    {
                        problems.Add(new("stamp-invalid", StampPath, $"A file in the stamp's `files` isn't a path an app inherits with its SHA-256 hash{(path is null ? "" : $": {path}")}."));
                        continue;
                    }

                    files.Add(new(path, sha));
                }

                var paths = files.Select(f => f.Path).ToList();
                if (!paths.SequenceEqual(paths.Order(StringComparer.Ordinal)))
                {
                    problems.Add(new("stamp-unsorted", StampPath, "The stamp's `files` isn't sorted by path."));
                }

                var clash = paths.GroupBy(p => p.ToUpperInvariant()).FirstOrDefault(g => g.Count() > 1);
                if (clash is not null)
                {
                    problems.Add(new("stamp-invalid", StampPath, $"The stamp lists {clash.First()} more than once, or with paths that differ only in letter case."));
                }
            }

            var integrity = root.TryGetProperty("integrity", out var integrityElement) && integrityElement.ValueKind == JsonValueKind.Object
                ? Text(integrityElement, "sha256")
                : null;
            if (integrity is null || !AppContract.IsSha256(integrity))
            {
                problems.Add(new("stamp-invalid", StampPath, "The inherited copy's stamp has no integrity hash."));
            }
            else if (problems.Count == before)
            {
                string actual;
                try
                {
                    actual = Convert.ToHexStringLower(SHA256.HashData(CanonicalJson.Serialize(root, omit: "integrity")));
                }
                catch (FormatException e)
                {
                    problems.Add(new("stamp-invalid", StampPath, $"The inherited copy's stamp can't be hashed: {e.Message}"));
                    return null;
                }

                if (actual != integrity)
                {
                    problems.Add(new("stamp-tampered", StampPath, "The inherited copy's stamp doesn't match its integrity hash: it was changed after it was made."));
                }
            }

            return problems.Count == before ? new InheritedStamp(suite!, version!, source, files, integrity!) : null;
        }
    }

    /// <summary>
    /// Checks the copy in <paramref name="copyRoot"/> against the stamp: every listed file is there with its hash,
    /// and nothing else is (the contract's rules 2 and 3). Problems name each file, from the app's root.
    /// </summary>
    public void CheckCopy(string copyRoot, List<SuiteProblem> problems)
    {
        var listed = Files.ToDictionary(f => f.Path, f => f.Sha256, StringComparer.Ordinal);
        foreach (var file in Directory.EnumerateFiles(copyRoot, "*", SearchOption.AllDirectories))
        {
            var path = Path.GetRelativePath(copyRoot, file).Replace('\\', '/');
            if (path == AppContract.StampName)
            {
                continue;
            }

            if (!listed.Remove(path, out var expected))
            {
                problems.Add(new("copy-unlisted", $"{AppContract.InheritedFolder}/{path}", $"{path} is in the inherited copy but not in its stamp. The copy is never edited by hand: take the suite version again through a Change."));
                continue;
            }

            var actual = Convert.ToHexStringLower(SHA256.HashData(File.ReadAllBytes(file)));
            if (actual != expected)
            {
                problems.Add(new("copy-changed", $"{AppContract.InheritedFolder}/{path}", $"{path} in the inherited copy doesn't match its hash in the stamp. The copy is never edited by hand: take the suite version again through a Change."));
            }
        }

        foreach (var missing in listed.Keys)
        {
            problems.Add(new("copy-missing", $"{AppContract.InheritedFolder}/{missing}", $"{missing} is in the inherited copy's stamp but not in the copy."));
        }
    }

    private static string? Text(JsonElement element, string name) =>
        element.TryGetProperty(name, out var value) && value.ValueKind == JsonValueKind.String ? value.GetString() : null;
}
