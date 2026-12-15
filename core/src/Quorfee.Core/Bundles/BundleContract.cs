using System.Text.Json;
using System.Text.RegularExpressions;

namespace Quorfee.Core.Bundles;

/// <summary>
/// The bundle contract's fixed parts (contracts/bundle, format bundle/1). The patterns are read from the
/// contract's own schema, embedded in the core, so the schema stays the source of truth (ADR 0001, rule 1).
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

    internal static bool IsId(string value) => FullMatch(Loaded.Value.Id, value);

    internal static bool IsVersion(string value) => FullMatch(Loaded.Value.Version, value);

    internal static bool IsSha256(string value) => FullMatch(Loaded.Value.Sha256, value);

    internal static bool IsPath(string value) => FullMatch(Loaded.Value.Path, value);

    // A JSON Schema pattern is an ECMAScript pattern. Requiring the match to cover the whole value also
    // stops .NET's "$", which matches before a final line break, from letting one through.
    private static bool FullMatch(Regex pattern, string value)
    {
        var match = pattern.Match(value);
        return match.Success && match.Index == 0 && match.Length == value.Length;
    }

    private static Patterns Load()
    {
        using var stream = typeof(BundleContract).Assembly.GetManifestResourceStream("contracts/bundle/bundle.schema.json")
            ?? throw new InvalidOperationException("The bundle contract's schema isn't built into the core.");
        using var schema = JsonDocument.Parse(stream);
        var root = schema.RootElement;
        var defs = root.GetProperty("$defs");
        string Pattern(JsonElement e) => e.GetProperty("pattern").GetString()!;
        Regex Make(string p) => new(p, RegexOptions.CultureInvariant, Timeout);

        return new Patterns(
            Format: root.GetProperty("properties").GetProperty("format").GetProperty("const").GetString()!,
            Id: Make(Pattern(defs.GetProperty("id"))),
            Version: Make(Pattern(root.GetProperty("properties").GetProperty("version"))),
            Sha256: Make(Pattern(defs.GetProperty("sha256"))),
            Path: Make(Pattern(defs.GetProperty("file").GetProperty("properties").GetProperty("path"))));
    }

    private sealed record Patterns(string Format, Regex Id, Regex Version, Regex Sha256, Regex Path);
}
