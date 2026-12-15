// SPDX-FileCopyrightText: 2026 David Billingham (Quorfee)
//
// SPDX-License-Identifier: MPL-2.0

using System.Text.Json;
using System.Text.RegularExpressions;

namespace Quorfee.Core.Roles;

/// <summary>
/// The fixed parts of the role manifest contract (contracts/role, format role/1) and the responsibility contract
/// (contracts/responsibilities, format responsibility/1), read from their schemas built into the core, so the schemas
/// stay the source of truth (ADR 0001, rule 1).
/// </summary>
public static class RoleContract
{
    private static readonly TimeSpan Timeout = TimeSpan.FromSeconds(1);
    private static readonly Lazy<Rules> Loaded = new(Load);

    /// <summary>The value of a role manifest's <c>format</c> field, <c>role/1</c>.</summary>
    public static string RoleFormat => Loaded.Value.RoleFormat;

    /// <summary>The value of a responsibility's <c>format</c> field, <c>responsibility/1</c>.</summary>
    public static string ResponsibilityFormat => Loaded.Value.ResponsibilityFormat;

    /// <summary>The groups a role may belong to.</summary>
    public static IReadOnlyList<string> Groups => Loaded.Value.Groups;

    public static bool IsId(string value) => Loaded.Value.Id.Allows(value);

    public static bool IsName(string value) => Loaded.Value.Name.Allows(value);

    private static Rules Load()
    {
        using var role = Schema("contracts/role/role.schema.json");
        using var responsibility = Schema("contracts/responsibilities/responsibility.schema.json");
        var roleProperties = role.RootElement.GetProperty("properties");
        Rule Make(JsonElement e) => new(
            new Regex(e.GetProperty("pattern").GetString()!, RegexOptions.CultureInvariant, Timeout),
            e.TryGetProperty("minLength", out var min) ? min.GetInt32() : 0,
            e.TryGetProperty("maxLength", out var max) ? max.GetInt32() : int.MaxValue);

        return new Rules(
            roleProperties.GetProperty("format").GetProperty("const").GetString()!,
            responsibility.RootElement.GetProperty("properties").GetProperty("format").GetProperty("const").GetString()!,
            [.. roleProperties.GetProperty("group").GetProperty("enum").EnumerateArray().Select(g => g.GetString()!)],
            Make(role.RootElement.GetProperty("$defs").GetProperty("id")),
            Make(roleProperties.GetProperty("name")));
    }

    private static JsonDocument Schema(string name)
    {
        using var stream = typeof(RoleContract).Assembly.GetManifestResourceStream(name)
            ?? throw new InvalidOperationException($"The schema {name} isn't built into the core.");
        return JsonDocument.Parse(stream);
    }

    private sealed record Rule(Regex Pattern, int MinLength, int MaxLength)
    {
        // JSON Schema counts a string's length in Unicode code points, not UTF-16 units. The pattern must match the
        // whole value, so .NET's "$", which matches before a final line break, can't let one through.
        public bool Allows(string value)
        {
            var length = value.EnumerateRunes().Count();
            if (length < MinLength || length > MaxLength)
            {
                return false;
            }

            var match = Pattern.Match(value);
            return match.Success && match.Index == 0 && match.Length == value.Length;
        }
    }

    private sealed record Rules(string RoleFormat, string ResponsibilityFormat, IReadOnlyList<string> Groups, Rule Id, Rule Name);
}
