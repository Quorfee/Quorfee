// SPDX-FileCopyrightText: 2026 David Billingham (Quorfee)
//
// SPDX-License-Identifier: MPL-2.0

using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using Quorfee.Core.Bundles;

namespace Quorfee.Core.Tests.Bundles;

/// <summary>A scratch folder for one test, deleted afterwards.</summary>
internal sealed class Scratch : IDisposable
{
    public Scratch()
    {
        Path = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "quorfee-tests", Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(Path);
    }

    public string Path { get; }

    public string Make(string name)
    {
        var path = System.IO.Path.Combine(Path, name);
        Directory.CreateDirectory(path);
        return path;
    }

    public void Dispose()
    {
        try
        {
            Directory.Delete(Path, recursive: true);
        }
        catch (IOException)
        {
        }
    }
}

/// <summary>Writes small, valid releases for tests, with a manifest made exactly as the bundle contract says.</summary>
internal static class TestRelease
{
    public static string Write(string directory, string version, IReadOnlyDictionary<string, string>? files = null, string id = "quorfee")
    {
        files ??= Default(version);
        foreach (var (path, content) in files)
        {
            var full = System.IO.Path.Combine(directory, path);
            Directory.CreateDirectory(System.IO.Path.GetDirectoryName(full)!);
            File.WriteAllText(full, content, new UTF8Encoding(false));
        }

        WriteManifest(directory, id, version, files.Keys);
        return directory;
    }

    /// <summary>Writes a manifest over whatever files are listed, hashing them as they are on disk.</summary>
    public static void WriteManifest(string directory, string id, string version, IEnumerable<string> paths)
    {
        var list = new JsonArray();
        foreach (var path in paths.OrderBy(p => Encoding.UTF8.GetBytes(p), ByteOrder.Instance))
        {
            list.Add(new JsonObject { ["path"] = path, ["sha256"] = BundleTree.HashFile(System.IO.Path.Combine(directory, path)) });
        }

        var manifest = new JsonObject
        {
            ["format"] = "bundle/1",
            ["id"] = id,
            ["version"] = version,
            ["formats"] = new JsonObject { ["bundle"] = 1 },
            ["files"] = list,
        };
        manifest["integrity"] = new JsonObject { ["sha256"] = Integrity(manifest) };
        File.WriteAllText(System.IO.Path.Combine(directory, BundleContract.ManifestName), manifest.ToJsonString(new JsonSerializerOptions { WriteIndented = true }) + "\n");
    }

    public static string Integrity(JsonObject manifest)
    {
        using var document = JsonDocument.Parse(manifest.ToJsonString());
        return Convert.ToHexStringLower(SHA256.HashData(CanonicalJson.Serialize(document.RootElement, omit: "integrity")));
    }

    public static Dictionary<string, string> Default(string version) => new()
    {
        ["contracts/bundle/bundle.schema.json"] = "{}\n",
        [InBundle.Roles("example-role.md")] = $"---\nformat: role/1\n---\n# Example role, as in {version}\n",
        [InBundle.Skills("example-skill/skill.md")] = "# Example skill\n",
        [InBundle.Workflows("example-workflow.md")] = "# Example workflow\n",
        [InBundle.Templates("example-template.md")] = "# Example template\n",
    };

    /// <summary>
    /// Sets every file and folder under a folder, the folder included, to one old last-written time, then takes a
    /// <see cref="Snapshot"/>. A step that rewrites a file, even with the same bytes and a copied time, or that
    /// creates or removes anything in a folder, even for a moment, then shows in the next snapshot.
    /// </summary>
    public static SortedDictionary<string, (string Hash, DateTime Written)> Freeze(string directory)
    {
        var old = new DateTime(2001, 1, 1, 0, 0, 0, DateTimeKind.Utc);
        foreach (var file in Directory.EnumerateFiles(directory, "*", SearchOption.AllDirectories))
        {
            File.SetLastWriteTimeUtc(file, old);
        }

        // Folders last, deepest first, since setting a file's time doesn't change its folder's.
        foreach (var folder in Directory.EnumerateDirectories(directory, "*", SearchOption.AllDirectories).OrderByDescending(f => f.Length).Append(directory))
        {
            Directory.SetLastWriteTimeUtc(folder, old);
        }

        return Snapshot(directory);
    }

    /// <summary>
    /// Every file and folder under a folder, the folder itself as ".", with each file's bytes and each one's
    /// last-written time, for checking that nothing changed.
    /// </summary>
    public static SortedDictionary<string, (string Hash, DateTime Written)> Snapshot(string directory)
    {
        var snapshot = new SortedDictionary<string, (string, DateTime)>(StringComparer.Ordinal)
        {
            ["."] = ("folder", Directory.GetLastWriteTimeUtc(directory)),
        };
        foreach (var folder in Directory.EnumerateDirectories(directory, "*", SearchOption.AllDirectories))
        {
            snapshot[System.IO.Path.GetRelativePath(directory, folder) + "/"] = ("folder", Directory.GetLastWriteTimeUtc(folder));
        }

        foreach (var file in Directory.EnumerateFiles(directory, "*", SearchOption.AllDirectories))
        {
            snapshot[System.IO.Path.GetRelativePath(directory, file)] = (BundleTree.HashFile(file), File.GetLastWriteTimeUtc(file));
        }

        return snapshot;
    }

    private sealed class ByteOrder : IComparer<byte[]>
    {
        public static readonly ByteOrder Instance = new();

        public int Compare(byte[]? x, byte[]? y) => x.AsSpan().SequenceCompareTo(y);
    }
}
