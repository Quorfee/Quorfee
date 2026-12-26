// SPDX-FileCopyrightText: 2026 David Billingham (Quorfee)
//
// SPDX-License-Identifier: MPL-2.0

using System.Text.Json;
using Quorfee.Core.Bundles;

namespace Quorfee.Core.Profiles;

/// <summary>One step of a profile migration (contracts/profile, rule 10).</summary>
/// <param name="Kind"><c>set</c>, <c>rename</c>, <c>remove</c> or <c>supply</c>.</param>
/// <param name="Field">The top-level field it acts on.</param>
/// <param name="Value">For <c>set</c>: the value, as JSON.</param>
/// <param name="To">For <c>rename</c>: the new name.</param>
/// <param name="Ask">For <c>supply</c>: the question for the person.</param>
/// <param name="When">For <c>supply</c>: the field that must be present.</param>
public sealed record MigrationStep(string Kind, string Field, JsonElement? Value = null, string? To = null, string? Ask = null, string? When = null);

/// <summary>A migration of a profile from one major version to the next, as data (<c>profile-migration/1</c>).</summary>
public sealed record ProfileMigration(string From, string To, IReadOnlyList<MigrationStep> Steps)
{
    /// <summary>The values a <c>supply</c> step needs that whoever migrates must give, with the question for each.</summary>
    public IEnumerable<MigrationStep> Supplies => Steps.Where(s => s.Kind == "supply");

    /// <summary>Reads a migration. Returns null, with a problem, when it isn't one.</summary>
    public static ProfileMigration? Parse(string json, List<string> problems)
    {
        try
        {
            using var document = JsonDocument.Parse(json);
            var root = document.RootElement;
            string? Text(JsonElement e, string name) => e.TryGetProperty(name, out var v) && v.ValueKind == JsonValueKind.String ? v.GetString() : null;
            if (Text(root, "format") != "profile-migration/1" || Text(root, "from") is not { } from || Text(root, "to") is not { } to ||
                !root.TryGetProperty("steps", out var steps) || steps.ValueKind != JsonValueKind.Array || steps.GetArrayLength() == 0)
            {
                problems.Add("A profile migration must be format profile-migration/1, with from, to and at least one step.");
                return null;
            }

            var read = new List<MigrationStep>();
            foreach (var step in steps.EnumerateArray())
            {
                MigrationStep? one = step switch
                {
                    _ when Text(step, "set") is { } f && step.TryGetProperty("value", out var v) => new("set", f, v.Clone()),
                    _ when Text(step, "rename") is { } f && Text(step, "to") is { } t => new("rename", f, To: t),
                    _ when Text(step, "remove") is { } f => new("remove", f),
                    _ when Text(step, "supply") is { } f && Text(step, "ask") is { } a => new("supply", f, Ask: a, When: Text(step, "when")),
                    _ => null,
                };
                if (one is null || !ProfileRules.IsId(one.Field))
                {
                    problems.Add($"The migration from {from} has a step that isn't set, rename, remove or supply, with what each needs.");
                    return null;
                }

                read.Add(one);
            }

            return new(from, to, read);
        }
        catch (JsonException e)
        {
            problems.Add($"A profile migration isn't JSON: {e.Message}");
            return null;
        }
    }
}

/// <summary>
/// Migrates a profile document to the latest format, one major version at a time, by the migrations installed with
/// the suite's bundle (contracts/profile, rule 10). Each step acts on the front matter's top-level fields; the result
/// is read as a profile and written in its canonical form, keeping the body.
/// </summary>
public static class ProfileMigrations
{
    /// <summary>Where the migrations are installed, relative to the repository.</summary>
    public static readonly string InstalledFolder = $"{BundleContract.InstallFolder}/contracts/profile/migrations";

    /// <summary>The migrations installed in a repository, by the format each migrates from.</summary>
    public static IReadOnlyDictionary<string, ProfileMigration> Installed(string repository, List<string> problems)
    {
        var found = new Dictionary<string, ProfileMigration>(StringComparer.Ordinal);
        var folder = Path.Combine(repository, InstalledFolder);
        if (!Directory.Exists(folder))
        {
            return found;
        }

        // The folder is fixed, inside the repository the person running Quorfee chose, so this isn't traversal.
        foreach (var file in Directory.EnumerateFiles(folder, "profile-*-to-*.json").Order(StringComparer.Ordinal))
        {
            if (ProfileMigration.Parse(File.ReadAllText(file), problems) is { } migration) // nosemgrep
            {
                found[migration.From] = migration;
            }
        }

        return found;
    }

    /// <summary>
    /// The values a document needs supplied to migrate to <paramref name="target"/>: each field, with the question for
    /// the person. Empty when it needs none, or is already at the target.
    /// </summary>
    public static IReadOnlyList<MigrationStep> Needs(string document, IReadOnlyDictionary<string, ProfileMigration> migrations, string target = Profile.Format2)
    {
        var fields = TopLevel(document)?.Select(f => f.Key).ToHashSet(StringComparer.Ordinal);
        var format = FormatOf(document);
        var needs = new List<MigrationStep>();
        while (fields is not null && format is not null && format != target && migrations.TryGetValue(format, out var migration))
        {
            foreach (var step in migration.Steps)
            {
                if (step.Kind == "supply" && !fields.Contains(step.Field) && (step.When is null || fields.Contains(step.When)))
                {
                    needs.Add(step);
                }

                Apply(step, fields);
            }

            format = migration.To;
        }

        return needs;
    }

    /// <summary>
    /// Migrates a document to <paramref name="target"/>. Returns the migrated document, or null with problems when a
    /// migration is missing, a value it needs isn't supplied, or the result isn't a valid profile of the target format.
    /// </summary>
    public static string? Migrate(string document, IReadOnlyDictionary<string, ProfileMigration> migrations, IReadOnlyDictionary<string, string> supplied, List<string> problems, string target = Profile.Format2)
    {
        var fields = TopLevel(document);
        if (fields is null)
        {
            problems.Add("profile.md has no front matter to migrate.");
            return null;
        }

        var format = FormatOf(document);
        while (format != target)
        {
            if (format is null || !migrations.TryGetValue(format, out var migration))
            {
                problems.Add($"There is no migration from {format ?? "a profile with no format"} towards {target} installed.");
                return null;
            }

            foreach (var step in migration.Steps)
            {
                Run(step, fields, supplied, problems);
            }

            if (problems.Count > 0)
            {
                return null;
            }

            format = migration.To;
        }

        var text = "---\n" + string.Concat(fields.Select(f => string.Concat(f.Lines.Select(l => l + "\n")))) + "---\n" + ProfileText.BodyOf(document);
        var profile = ProfileText.Read(text, problems);
        if (profile is null)
        {
            return null;
        }

        if (profile.Format != target)
        {
            problems.Add($"The migration ended at {profile.Format}, not {target}.");
            return null;
        }

        var found = ProfileRules.Check(profile, null, null, null);
        if (found.Count > 0)
        {
            problems.AddRange(found.Select(p => $"After migrating: {p}"));
            return null;
        }

        return ProfileText.Render(profile, ProfileText.BodyOf(document));
    }

    // What a step does to the set of fields, without their values: for working out what must be supplied.
    private static void Apply(MigrationStep step, HashSet<string> fields)
    {
        switch (step.Kind)
        {
            case "set":
                fields.Add(step.Field);
                break;
            case "rename" when fields.Remove(step.Field):
                fields.Add(step.To!);
                break;
            case "remove":
                fields.Remove(step.Field);
                break;
            case "supply" when step.When is null || fields.Contains(step.When):
                fields.Add(step.Field);
                break;
        }
    }

    private static void Run(MigrationStep step, List<(string Key, List<string> Lines)> fields, IReadOnlyDictionary<string, string> supplied, List<string> problems)
    {
        var at = fields.FindIndex(f => f.Key == step.Field);
        switch (step.Kind)
        {
            case "set":
                var line = (step.Field, new List<string> { $"{step.Field}: {Value(step.Value!.Value)}" });
                if (at < 0)
                {
                    fields.Add(line);
                }
                else
                {
                    fields[at] = line;
                }

                break;
            case "rename" when at >= 0:
                var lines = fields[at].Lines;
                lines[0] = step.To + lines[0][step.Field.Length..];
                fields[at] = (step.To!, lines);
                break;
            case "remove" when at >= 0:
                fields.RemoveAt(at);
                break;
            case "supply" when at < 0 && (step.When is null || fields.Any(f => f.Key == step.When)):
                if (!supplied.TryGetValue(step.Field, out var value) || string.IsNullOrWhiteSpace(value))
                {
                    problems.Add($"Migrating the profile needs {step.Field}: {step.Ask}");
                    return;
                }

                fields.Add((step.Field, [$"{step.Field}: {ProfileText.Quote(value)}"]));
                break;
        }
    }

    private static string Value(JsonElement value) => value.ValueKind switch
    {
        JsonValueKind.String => ProfileText.Quote(value.GetString()!),
        JsonValueKind.True => "true",
        JsonValueKind.False => "false",
        _ => value.GetRawText(),
    };

    private static string? FormatOf(string document) =>
        TopLevel(document)?.FirstOrDefault(f => f.Key == "format").Lines?[0]["format:".Length..].Trim().Trim('"');

    // The front matter's top-level fields, each with its lines: its own, and those indented under it.
    private static List<(string Key, List<string> Lines)>? TopLevel(string document)
    {
        var lines = document.Replace("\r\n", "\n", StringComparison.Ordinal).Split('\n');
        if (lines.Length == 0 || lines[0] != "---")
        {
            return null;
        }

        var end = Array.IndexOf(lines, "---", 1);
        if (end < 0)
        {
            return null;
        }

        var fields = new List<(string Key, List<string> Lines)>();
        foreach (var line in lines[1..end].Where(l => l.Trim().Length > 0))
        {
            if (!line.StartsWith(' ') && line.Contains(':', StringComparison.Ordinal))
            {
                fields.Add((line[..line.IndexOf(':', StringComparison.Ordinal)], [line]));
            }
            else if (fields.Count > 0)
            {
                fields[^1].Lines.Add(line);
            }
        }

        return fields;
    }
}
