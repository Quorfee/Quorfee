// SPDX-FileCopyrightText: 2026 David Billingham (Quorfee)
//
// SPDX-License-Identifier: MPL-2.0

using System.Security.Cryptography;
using System.Text;
using System.Text.Json;

namespace Quorfee.Core.Bundles;

/// <summary>One file a bundle holds, as its manifest lists it.</summary>
public sealed record BundleFile(string Path, string Sha256);

/// <summary>
/// A bundle's manifest, <c>bundle.json</c>, read and checked against the bundle contract (format bundle/1).
/// Fields the contract doesn't know are ignored, as its rule 8 says; the integrity hash still covers them.
/// </summary>
public sealed class BundleManifest
{
    private BundleManifest(string id, SemanticVersion version, IReadOnlyDictionary<string, int> formats, IReadOnlyList<BundleFile> files, string integrity)
    {
        Id = id;
        Version = version;
        Formats = formats;
        Files = files;
        Integrity = integrity;
    }

    public string Id { get; }

    public SemanticVersion Version { get; }

    public IReadOnlyDictionary<string, int> Formats { get; }

    public IReadOnlyList<BundleFile> Files { get; }

    /// <summary>The manifest's integrity hash, which identifies the release's exact content.</summary>
    public string Integrity { get; }

    /// <summary>Reads a manifest. Returns null, with the problems found, if it doesn't meet the contract.</summary>
    public static BundleManifest? Read(ReadOnlySpan<byte> utf8, List<BundleProblem> problems)
    {
        JsonDocument document;
        try
        {
            document = JsonDocument.Parse(utf8.ToArray());
        }
        catch (JsonException)
        {
            problems.Add(new("manifest-unreadable", BundleContract.ManifestName, "The manifest isn't valid JSON."));
            return null;
        }

        using (document)
        {
            return Read(document.RootElement, problems);
        }
    }

    private static BundleManifest? Read(JsonElement root, List<BundleProblem> problems)
    {
        var count = problems.Count;
        void Problem(string code, string message) => problems.Add(new(code, BundleContract.ManifestName, message));

        if (root.ValueKind != JsonValueKind.Object)
        {
            Problem("manifest-invalid", "The manifest must be a JSON object.");
            return null;
        }

        var format = String(root, "format");
        if (format is null)
        {
            Problem("manifest-invalid", "The manifest has no \"format\".");
            return null;
        }

        if (format != BundleContract.Format)
        {
            // A format this core doesn't know is refused, never guessed at (ADR 0004, decision 5).
            Problem("format-unknown", $"The manifest's format is \"{format}\", and this version of Quorfee reads only \"{BundleContract.Format}\".");
            return null;
        }

        var id = String(root, "id");
        if (id is null || !BundleContract.IsId(id))
        {
            Problem("manifest-invalid", $"The manifest's \"id\" is missing, or isn't a lower-case id such as \"quorfee\" of at most {BundleContract.IdMaxLength} characters.");
        }

        SemanticVersion? version = null;
        var versionText = String(root, "version");
        if (versionText is null || !SemanticVersion.TryParse(versionText, out version))
        {
            Problem("manifest-invalid", $"The manifest's \"version\" is missing, or isn't a semantic version such as \"1.2.0\" of at most {BundleContract.VersionMaxLength} characters.");
        }

        var formats = new Dictionary<string, int>(StringComparer.Ordinal);
        if (!root.TryGetProperty("formats", out var formatsElement) || formatsElement.ValueKind != JsonValueKind.Object)
        {
            Problem("manifest-invalid", "The manifest's \"formats\" is missing, or isn't an object.");
        }
        else
        {
            foreach (var entry in formatsElement.EnumerateObject())
            {
                if (!BundleContract.IsId(entry.Name) || entry.Value.ValueKind != JsonValueKind.Number
                    || !entry.Value.TryGetInt32(out var major) || major < 1)
                {
                    Problem("manifest-invalid", $"The format version for \"{entry.Name}\" must be a whole number from 1.");
                }
                else if (!BundleContract.KnownFormats.TryGetValue(entry.Name, out var known) || known != major)
                {
                    // A format version this core doesn't know is refused, never guessed at (the bundle contract's
                    // rule 7, ADR 0004, decision 5).
                    Problem("format-unknown", known == 0
                        ? $"The bundle carries the \"{entry.Name}\" format, version {major}, and this version of Quorfee doesn't know that format."
                        : $"The bundle carries the \"{entry.Name}\" format, version {major}, and this version of Quorfee reads only version {known}.");
                }
                else
                {
                    formats[entry.Name] = major;
                }
            }
        }

        var files = new List<BundleFile>();
        if (!root.TryGetProperty("files", out var filesElement) || filesElement.ValueKind != JsonValueKind.Array)
        {
            Problem("manifest-invalid", "The manifest's \"files\" is missing, or isn't a list.");
        }
        else
        {
            foreach (var item in filesElement.EnumerateArray())
            {
                var path = item.ValueKind == JsonValueKind.Object ? String(item, "path") : null;
                var sha256 = item.ValueKind == JsonValueKind.Object ? String(item, "sha256") : null;
                if (path is null || !BundleContract.IsPath(path))
                {
                    Problem("path-invalid", $"\"{path}\" isn't a path a bundle may hold: it must start with one of {string.Join(", ", BundleContract.Folders)}, use \"/\", have no empty, \".\" or \"..\" part, and be at most {BundleContract.PathMaxLength} characters.");
                }
                else if (sha256 is null || !BundleContract.IsSha256(sha256))
                {
                    problems.Add(new("manifest-invalid", path, "The file's \"sha256\" is missing, or isn't 64 lower-case hexadecimal characters."));
                }
                else
                {
                    files.Add(new(path, sha256));
                }
            }

            CheckOrder(files, problems);
        }

        string? integrity = null;
        if (!root.TryGetProperty("integrity", out var integrityElement) || integrityElement.ValueKind != JsonValueKind.Object
            || (integrity = String(integrityElement, "sha256")) is null || !BundleContract.IsSha256(integrity))
        {
            Problem("manifest-invalid", "The manifest's \"integrity\" is missing, or has no valid \"sha256\".");
        }
        else
        {
            string actual;
            try
            {
                actual = Convert.ToHexStringLower(SHA256.HashData(CanonicalJson.Serialize(root, omit: "integrity")));
            }
            catch (Exception e) when (e is FormatException or EncoderFallbackException)
            {
                Problem("manifest-invalid", $"The manifest can't be put in canonical form: {e.Message}");
                return null;
            }

            if (actual != integrity)
            {
                Problem("integrity-mismatch", "The manifest has been changed since it was made: its integrity hash doesn't match its content.");
            }
        }

        return problems.Count == count ? new BundleManifest(id!, version!, formats, files, integrity!) : null;
    }

    private static void CheckOrder(List<BundleFile> files, List<BundleProblem> problems)
    {
        var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        byte[]? previous = null;
        foreach (var file in files)
        {
            if (!seen.Add(file.Path))
            {
                problems.Add(new("path-clash", file.Path, "Another file has the same path, apart from letter case, so the bundle wouldn't install the same on every operating system."));
            }

            var bytes = Encoding.UTF8.GetBytes(file.Path);
            if (previous is not null && previous.AsSpan().SequenceCompareTo(bytes) >= 0)
            {
                problems.Add(new("files-unsorted", file.Path, "The manifest's files must be sorted by path, comparing UTF-8 bytes."));
            }

            previous = bytes;
        }
    }

    private static string? String(JsonElement element, string name) =>
        element.TryGetProperty(name, out var value) && value.ValueKind == JsonValueKind.String ? value.GetString() : null;
}
