// SPDX-FileCopyrightText: 2026 David Billingham (Quorfee)
//
// SPDX-License-Identifier: MPL-2.0

using System.Text.Json;
using System.Text.RegularExpressions;

namespace Quorfee.Core.Bundles;

/// <summary>
/// The bundle contract's fixed parts (contracts/bundle, format bundle/1). The patterns and length limits are read
/// from the contract's own schema, and the format versions the core knows from every contract schema embedded in
/// the core, so the schemas stay the source of truth (ADR 0001, rule 1).
/// </summary>
public static class BundleContract
{
    /// <summary>The manifest's file name, at the root of a bundle and of an installation.</summary>
    public const string ManifestName = "bundle.json";

    /// <summary>The folder in a repository that holds the installed bundle (ADR 0009).</summary>
    public const string InstallFolder = ".quorfee";

    /// <summary>The only folders a bundle may hold.</summary>
    public static readonly IReadOnlyList<string> Folders = ["contracts", "roles", "skills", "workflows", "templates"];

    private static readonly TimeSpan Timeout = TimeSpan.FromSeconds(1);
    private static readonly Lazy<Patterns> Loaded = new(Load);

    /// <summary>The value of the manifest's <c>format</c> field.</summary>
    public static string Format => Loaded.Value.Format;

    /// <summary>
    /// For each kind of document whose contract this core carries, the major format version it reads, from the
    /// contract schema's <c>$id</c>, <c>urn:quorfee:contract:&lt;kind&gt;/&lt;major&gt;</c>.
    /// </summary>
    public static IReadOnlyDictionary<string, int> KnownFormats => Loaded.Value.KnownFormats;

    internal static bool IsId(string value) => Loaded.Value.Id.Allows(value);

    internal static bool IsVersion(string value) => Loaded.Value.Version.Allows(value);

    internal static bool IsSha256(string value) => Loaded.Value.Sha256.Allows(value);

    internal static bool IsPath(string value) => Loaded.Value.Path.Allows(value);

    internal static int IdMaxLength => Loaded.Value.Id.MaxLength;

    internal static int VersionMaxLength => Loaded.Value.Version.MaxLength;

    internal static int PathMaxLength => Loaded.Value.Path.MaxLength;

    private static Patterns Load()
    {
        var assembly = typeof(BundleContract).Assembly;
        using var stream = assembly.GetManifestResourceStream("contracts/bundle/bundle.schema.json")
            ?? throw new InvalidOperationException("The bundle contract's schema isn't built into the core.");
        using var schema = JsonDocument.Parse(stream);
        var root = schema.RootElement;
        var defs = root.GetProperty("$defs");
        Rule Make(JsonElement e) => new(
            new Regex(e.GetProperty("pattern").GetString()!, RegexOptions.CultureInvariant, Timeout),
            e.TryGetProperty("maxLength", out var max) ? max.GetInt32() : int.MaxValue);

        return new Patterns(
            Format: root.GetProperty("properties").GetProperty("format").GetProperty("const").GetString()!,
            Id: Make(defs.GetProperty("id")),
            Version: Make(root.GetProperty("properties").GetProperty("version")),
            Sha256: Make(defs.GetProperty("sha256")),
            Path: Make(defs.GetProperty("file").GetProperty("properties").GetProperty("path")),
            KnownFormats: LoadKnownFormats(assembly));
    }

    // Every contracts/<kind>/<kind>.schema.json in the repository is built into the core (Quorfee.Core.csproj). An
    // earlier major version kept for reading old files, such as contracts/decision/v1/, is one folder deeper, and is
    // not the version this core writes, so it isn't counted.
    private static Dictionary<string, int> LoadKnownFormats(System.Reflection.Assembly assembly)
    {
        var known = new Dictionary<string, int>(StringComparer.Ordinal);
        foreach (var name in assembly.GetManifestResourceNames().Where(n => n.StartsWith("contracts/", StringComparison.Ordinal) && n.EndsWith(".schema.json", StringComparison.Ordinal) && n.Count(c => c == '/') == 2))
        {
            using var stream = assembly.GetManifestResourceStream(name)!;
            using var schema = JsonDocument.Parse(stream);
            var id = schema.RootElement.TryGetProperty("$id", out var value) ? value.GetString() : null;
            var match = id is null ? Match.Empty : ContractId.Match(id);
            if (!match.Success || match.Length != id!.Length)
            {
                throw new InvalidOperationException($"The contract schema {name} has no $id of the form urn:quorfee:contract:<kind>/<major>.");
            }

            known[match.Groups[1].Value] = int.Parse(match.Groups[2].Value, System.Globalization.CultureInfo.InvariantCulture);
        }

        return known;
    }

    private static readonly Regex ContractId = new("^urn:quorfee:contract:([a-z][a-z0-9-]*)/([1-9][0-9]*)$", RegexOptions.CultureInvariant, Timeout);

    /// <summary>A schema's pattern and length limit for one kind of value.</summary>
    internal sealed record Rule(Regex Pattern, int MaxLength)
    {
        // A JSON Schema pattern is an ECMAScript pattern. Requiring the match to cover the whole value also
        // stops .NET's "$", which matches before a final line break, from letting one through. The patterns
        // allow only ASCII, so the length in UTF-16 units is the length in characters that maxLength counts.
        public bool Allows(string value)
        {
            if (value.Length > MaxLength)
            {
                return false;
            }

            var match = Pattern.Match(value);
            return match.Success && match.Index == 0 && match.Length == value.Length;
        }
    }

    internal sealed record Patterns(string Format, Rule Id, Rule Version, Rule Sha256, Rule Path, IReadOnlyDictionary<string, int> KnownFormats);
}
