// SPDX-FileCopyrightText: 2026 David Billingham (Quorfee)
//
// SPDX-License-Identifier: MPL-2.0

using System.Text.Json;
using System.Text.RegularExpressions;
using Quorfee.Core.Bundles;
using Quorfee.Core.Roles;
using Quorfee.Core.Suites;

namespace Quorfee.Core.Profiles;

/// <summary>
/// The owner types a suite's profile may name: its installed bundle's owner-type catalogue,
/// <c>.quorfee/contracts/profile/owner-types.json</c> (profile contract, rule 7). The core names no owner type: a new
/// one comes with a new version of the catalogue (M2-02.R3).
/// </summary>
/// <param name="Version">The catalogue's version.</param>
/// <param name="Types">Each owner type's id, with whether it is retired.</param>
public sealed record OwnerTypes(string Version, IReadOnlyDictionary<string, bool> Types)
{
    /// <summary>Where the catalogue is installed, relative to the repository.</summary>
    public static readonly string InstalledPath = $"{BundleContract.InstallFolder}/contracts/profile/owner-types.json";

    /// <summary>The ids an interview may offer: those not retired.</summary>
    public IEnumerable<string> Offered => Types.Where(t => !t.Value).Select(t => t.Key);

    /// <summary>Reads the catalogue. Returns null, with a problem, when it can't be read; null alone when it isn't there.</summary>
    public static OwnerTypes? Read(string repository, List<string> problems)
    {
        var path = Path.Combine(repository, InstalledPath);

        // The path is fixed, inside the repository the person running Quorfee chose, so this isn't traversal.
        if (!File.Exists(path))
        {
            return null;
        }

        return Parse(File.ReadAllText(path), problems); // nosemgrep
    }

    /// <summary>Reads the catalogue's text. Returns null, with a problem, when it isn't an owner-type catalogue.</summary>
    public static OwnerTypes? Parse(string json, List<string> problems)
    {
        try
        {
            using var document = JsonDocument.Parse(json);
            var root = document.RootElement;
            if (root.ValueKind != JsonValueKind.Object || !root.TryGetProperty("format", out var format) || format.ValueKind != JsonValueKind.String || format.GetString() != "owner-types/1" ||
                !root.TryGetProperty("version", out var version) || version.ValueKind != JsonValueKind.String ||
                !root.TryGetProperty("owner-types", out var types) || types.ValueKind != JsonValueKind.Array || types.GetArrayLength() == 0)
            {
                problems.Add("The installed owner-type catalogue isn't format owner-types/1, with a version and at least one owner type.");
                return null;
            }

            var found = new Dictionary<string, bool>(StringComparer.Ordinal);
            foreach (var type in types.EnumerateArray())
            {
                if (type.ValueKind != JsonValueKind.Object || !type.TryGetProperty("id", out var id) || id.ValueKind != JsonValueKind.String || !ProfileRules.IsId(id.GetString()!) || found.ContainsKey(id.GetString()!))
                {
                    problems.Add("The installed owner-type catalogue has an owner type without a usable id, or one id twice.");
                    return null;
                }

                found[id.GetString()!] = type.TryGetProperty("retired", out var retired) && retired.ValueKind == JsonValueKind.True;
            }

            return new(version.GetString()!, found);
        }
        catch (JsonException e)
        {
            problems.Add($"The installed owner-type catalogue isn't JSON: {e.Message}");
            return null;
        }
    }
}

/// <summary>
/// Checks a profile against the profile contract: the shape its schema gives, and the rules it can't express
/// (contracts/profile). The catalogues are those of the suite the profile is in.
/// </summary>
public static partial class ProfileRules
{
    private const int MaxLine = 500;

    /// <summary>Whether a value is an id: lower-case kebab case, at most 64 characters.</summary>
    public static bool IsId(string value) => value.Length <= 64 && IdPattern().IsMatch(value);

    /// <summary>Checks a profile in a suite repository, against its owner types, responsibilities and roles.</summary>
    public static List<SuiteProblem> Check(Profile profile, string repository, string path = PlaceholderProfileInterview.FileName)
    {
        var problems = new List<string>();
        var ownerTypes = OwnerTypes.Read(repository, problems);
        var registry = RoleRegistry.Load(repository, []);
        var found = Check(profile, ownerTypes, registry.Responsibilities.Where(r => !r.Value.Retired).Select(r => r.Key).ToHashSet(StringComparer.Ordinal), registry.Roles.Keys.ToHashSet(StringComparer.Ordinal));
        return [.. problems.Concat(found).Select(p => new SuiteProblem("profile-not-valid", path, p))];
    }

    /// <summary>
    /// Checks a profile, in plain words. With no <paramref name="ownerTypes"/>, any owner type that is an id is
    /// allowed; with no <paramref name="responsibilities"/> or <paramref name="roles"/>, gates aren't checked against them.
    /// </summary>
    public static List<string> Check(Profile profile, OwnerTypes? ownerTypes, IReadOnlySet<string>? responsibilities, IReadOnlySet<string>? roles)
    {
        var problems = new List<string>();
        var two = profile.Format == Profile.Format2;
        if (!two && profile.Format != Profile.Format1)
        {
            problems.Add($"The profile's format is {profile.Format}, which isn't one this version of Quorfee reads: profile/1 or profile/2.");
            return problems;
        }

        if (!two && (profile.Owner is not null || profile.Gates.Count > 0 || profile.ProfileChanges is not null))
        {
            problems.Add("A profile/1 profile has no owner, gates or profile-changes. Migrate it to profile/2 first.");
        }

        if (!profile.IsSetUp)
        {
            // Rule 5: before the interview, only the bindings init provisioned with.
            if (profile.OwnerType is not null || profile.Owner is not null || profile.Answers.Count > 0 || profile.Planned.Count > 0 || profile.AskLater.Count > 0 || profile.Gates.Count > 0 || profile.ProfileChanges is not null)
            {
                problems.Add("A profile the setup interview hasn't written holds only its format and the adapters quorfee init provisioned with.");
            }
        }
        else
        {
            Id(profile.Interview!, "interview", problems);
            if (profile.OwnerType is null)
            {
                problems.Add("A profile that is set up names its owner type.");
            }
            else if (Id(profile.OwnerType, "owner-type", problems) && ownerTypes is not null && !ownerTypes.Types.ContainsKey(profile.OwnerType))
            {
                problems.Add($"The owner type {profile.OwnerType} isn't in the suite's owner-type catalogue, version {ownerTypes.Version}: {string.Join(", ", ownerTypes.Types.Keys)}.");
            }

            if (two && profile.Owner is null)
            {
                problems.Add("A profile that is set up names its owner, who holds every gate's responsibility gates doesn't give to someone else.");
            }
        }

        if (profile.Owner is not null)
        {
            Line(profile.Owner, "owner", problems);
        }

        foreach (var (capability, adapter) in profile.Adapters)
        {
            Id(capability, "a capability under adapters", problems);
            if (!AdapterId().IsMatch(adapter) || adapter.Length > 129)
            {
                problems.Add($"The adapter for {capability}, {adapter}, isn't an adapter's id: <publisher>/<name>, each lower-case kebab case.");
            }
        }

        var answered = new HashSet<string>(StringComparer.Ordinal);
        foreach (var (question, answer) in profile.Answers)
        {
            Id(question, "a question under answers", problems);
            answered.Add(question);
            if (answer.Ids is { } ids)
            {
                if (ids.Count == 0 || ids.Distinct(StringComparer.Ordinal).Count() != ids.Count)
                {
                    problems.Add($"The answer to {question} must list at least one id, each once.");
                }

                foreach (var id in ids)
                {
                    // Rule 1: technology only under adapters.
                    if (id.Contains('/', StringComparison.Ordinal))
                    {
                        problems.Add($"The answer to {question} names an adapter, {id}. Technology is recorded only under adapters.");
                    }
                    else
                    {
                        Id(id, $"the answer to {question}", problems);
                    }
                }
            }
            else
            {
                Line(answer.Text!, $"the answer to {question}", problems);
            }
        }

        foreach (var p in profile.Planned)
        {
            Id(p.Question, "a planned option's question", problems);
            Id(p.Option, "a planned option", problems);
            if (p.ProposeAt is not null)
            {
                Line(p.ProposeAt, "when to propose a planned option", problems);
            }

            // Rule 2: an option is started with or planned, never both.
            if (profile.Answers.FirstOrDefault(a => a.Key == p.Question).Value?.Ids?.Contains(p.Option) == true)
            {
                problems.Add($"{p.Option} is both started with and planned for {p.Question}.");
            }
        }

        if (profile.AskLater.Distinct(StringComparer.Ordinal).Count() != profile.AskLater.Count)
        {
            problems.Add("ask-later lists a question twice.");
        }

        foreach (var question in profile.AskLater)
        {
            Id(question, "a question to ask later", problems);
            if (answered.Contains(question))
            {
                problems.Add($"{question} is both answered and left to ask later.");
            }
        }

        foreach (var (gate, holders) in profile.Gates)
        {
            // Rule 8: each gate is a responsibility in the suite's catalogue, and each AI role a role there.
            if (Id(gate, "a gate", problems) && responsibilities is not null && !responsibilities.Contains(gate))
            {
                problems.Add($"The gate {gate} isn't a responsibility in the suite's catalogue.");
            }

            if (holders.Count == 0 || holders.Distinct().Count() != holders.Count)
            {
                problems.Add($"The gate {gate} lists at least one holder, each once.");
            }

            foreach (var h in holders)
            {
                if (h.Person is not null)
                {
                    Line(h.Person, $"a holder of {gate}", problems);
                }
                else if (Id(h.AiRole!, $"an AI role holding {gate}", problems) && roles is not null && !roles.Contains(h.AiRole!))
                {
                    problems.Add($"The AI role {h.AiRole} holding {gate} isn't a role in the suite.");
                }
            }
        }

        if (profile.Gates.Select(g => g.Key).Distinct(StringComparer.Ordinal).Count() != profile.Gates.Count)
        {
            problems.Add("gates lists a responsibility twice.");
        }

        if (profile.ProfileChanges?.Gate is { } changeGate && Id(changeGate, "profile-changes' gate", problems) && responsibilities is not null && !responsibilities.Contains(changeGate))
        {
            problems.Add($"profile-changes' gate {changeGate} isn't a responsibility in the suite's catalogue.");
        }

        return problems;
    }

    private static bool Id(string value, string what, List<string> problems)
    {
        if (IsId(value))
        {
            return true;
        }

        problems.Add($"{Capital(what)}, \"{value}\", isn't an id: lower-case kebab case, at most 64 characters.");
        return false;
    }

    private static void Line(string value, string what, List<string> problems)
    {
        if (value.Length is 0 or > MaxLine || value.Any(char.IsControl) || value.All(char.IsWhiteSpace))
        {
            problems.Add($"{Capital(what)} must be one line of 1 to {MaxLine} characters.");
        }
    }

    private static string Capital(string text) => char.ToUpperInvariant(text[0]) + text[1..];

    [GeneratedRegex("^[a-z](?:[a-z0-9]|-(?=[a-z0-9]))*\\z", RegexOptions.CultureInvariant)]
    private static partial Regex IdPattern();

    [GeneratedRegex("^[a-z](?:[a-z0-9]|-(?=[a-z0-9]))*/[a-z](?:[a-z0-9]|-(?=[a-z0-9]))*\\z", RegexOptions.CultureInvariant)]
    private static partial Regex AdapterId();
}
