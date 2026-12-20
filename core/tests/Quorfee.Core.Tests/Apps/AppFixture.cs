// SPDX-FileCopyrightText: 2026 David Billingham (Quorfee)
//
// SPDX-License-Identifier: MPL-2.0

using System.Security.Cryptography;
using System.Text.Json;
using Quorfee.Core.Apps;
using Quorfee.Core.Bundles;

namespace Quorfee.Core.Tests.Apps;

/// <summary>Writes suites, apps and inherited copies for the app tests.</summary>
internal static class AppFixture
{
    public static void Write(string root, string path, string text)
    {
        var file = Path.Combine(root, path);
        Directory.CreateDirectory(Path.GetDirectoryName(file)!);
        File.WriteAllText(file, text);
    }

    public static string Suite(string id, string version) =>
        $"---\nformat: suite/1\nid: \"{id}\"\nname: \"Example Suite\"\nversion: \"{version}\"\n---\n# Example Suite\n";

    public static string App(string id, string suite, string version) =>
        new AppDescription(id, "First App", "Sam Example", suite, version).Render();

    public static string Item(string id) => $"---\nid: \"{id}\"\n---\n# {id}\n";

    public static string Profile(params (string Capability, string Adapter)[] bindings) =>
        "---\nformat: profile/1\nadapters:\n" + string.Concat(bindings.Select(b => $"  {b.Capability}: \"{b.Adapter}\"\n")) + "---\n# Profile\n";

    /// <summary>Writes the stamp for every file now in the copy at <paramref name="copy"/>.</summary>
    public static void Stamp(string copy, string suite, string version, string? source = null)
    {
        var files = Directory.EnumerateFiles(copy, "*", SearchOption.AllDirectories)
            .Select(f => Path.GetRelativePath(copy, f).Replace('\\', '/'))
            .Where(p => p != AppContract.StampName)
            .Order(StringComparer.Ordinal)
            .Select(p => new Dictionary<string, string> { ["path"] = p, ["sha256"] = Convert.ToHexStringLower(SHA256.HashData(File.ReadAllBytes(Path.Combine(copy, p)))) })
            .ToList();
        var stamp = new Dictionary<string, object> { ["format"] = "inherited/1", ["suite"] = suite, ["suite-version"] = version, ["files"] = files };
        if (source is not null)
        {
            stamp["source"] = source;
        }

        using var document = JsonDocument.Parse(JsonSerializer.Serialize(stamp));
        stamp["integrity"] = new Dictionary<string, string> { ["sha256"] = Convert.ToHexStringLower(SHA256.HashData(CanonicalJson.Serialize(document.RootElement))) };
        File.WriteAllText(Path.Combine(copy, AppContract.StampName), JsonSerializer.Serialize(stamp, new JsonSerializerOptions { WriteIndented = true }));
    }

    /// <summary>A standalone app on <c>example-suite</c> 0.2.0, whose copy holds a profile, a rule and a bundle default.</summary>
    public static string Standalone(string root)
    {
        Write(root, AppContract.FileName, App("first-app", "example-suite", "0.2.0"));
        var copy = Path.Combine(root, AppContract.InheritedFolder);
        Write(copy, "profile.md", Profile(("repository", "example/local-folder")));
        Write(copy, "rules/review-every-change.md", Item("review-every-change"));
        Write(copy, ".quorfee/responsibilities/plain-summary.md", Item("plain-summary"));
        Stamp(copy, "example-suite", "0.2.0", "../example-suite");
        return root;
    }
}
