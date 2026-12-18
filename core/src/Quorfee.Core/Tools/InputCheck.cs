// SPDX-FileCopyrightText: 2026 David Billingham (Quorfee)
//
// SPDX-License-Identifier: MPL-2.0

using System.Text.Json;
using System.Text.RegularExpressions;
using Quorfee.Core.Suites;

namespace Quorfee.Core.Tools;

/// <summary>
/// Checks a tool's input against its schema, for the keywords the contract's inputs use: an object, its required and
/// known properties, whether others are allowed, and each property's type, string length, pattern and allowed values,
/// and for a list of strings, its least number of items and each item's. Anything else in the input is refused (the
/// tool server contract's decision 8).
/// </summary>
internal static class InputCheck
{
    private static readonly TimeSpan Timeout = TimeSpan.FromSeconds(1);

    public static List<SuiteProblem> Check(JsonElement input, JsonElement schema)
    {
        var problems = new List<SuiteProblem>();
        if (input.ValueKind != JsonValueKind.Object)
        {
            problems.Add(new("input-not-object", null, "A tool's input must be a JSON object."));
            return problems;
        }

        var properties = schema.TryGetProperty("properties", out var p) ? p : default;
        var closed = schema.TryGetProperty("additionalProperties", out var extra) && extra.ValueKind == JsonValueKind.False;
        if (schema.TryGetProperty("required", out var required))
        {
            foreach (var name in required.EnumerateArray().Select(r => r.GetString()!).Where(r => !input.TryGetProperty(r, out _)))
            {
                problems.Add(new("input-missing", null, $"`{name}` is needed."));
            }
        }

        foreach (var field in input.EnumerateObject())
        {
            if (properties.ValueKind != JsonValueKind.Object || !properties.TryGetProperty(field.Name, out var rule))
            {
                if (closed)
                {
                    problems.Add(new("input-unknown", null, $"`{field.Name}` isn't part of this tool's input."));
                }

                continue;
            }

            CheckValue(field.Value, rule, $"`{field.Name}`", problems);
        }

        return problems;
    }

    private static void CheckValue(JsonElement value, JsonElement rule, string what, List<SuiteProblem> problems)
    {
        var type = rule.TryGetProperty("type", out var t) ? t.GetString() : null;
        var ok = type switch
        {
            "string" => value.ValueKind == JsonValueKind.String,
            "boolean" => value.ValueKind is JsonValueKind.True or JsonValueKind.False,
            "object" => value.ValueKind == JsonValueKind.Object,
            "array" => value.ValueKind == JsonValueKind.Array,
            null => true,
            _ => false,
        };
        if (!ok)
        {
            problems.Add(new("input-type", null, $"{what} must be {(type == "array" ? "a list" : $"a {type}")}."));
            return;
        }

        if (type == "array")
        {
            var count = value.GetArrayLength();
            if (rule.TryGetProperty("minItems", out var fewest) && count < fewest.GetInt32())
            {
                problems.Add(new("input-too-short", null, $"{what} must have at least {fewest.GetInt32()} item{(fewest.GetInt32() == 1 ? "" : "s")}."));
            }

            if (rule.TryGetProperty("items", out var items))
            {
                var n = 0;
                foreach (var item in value.EnumerateArray())
                {
                    CheckValue(item, items, $"Item {++n} of {what}", problems);
                }
            }

            return;
        }

        if (type != "string")
        {
            return;
        }

        var text = value.GetString()!;

        // JSON Schema counts a string's length in Unicode code points.
        var length = text.EnumerateRunes().Count();
        if (rule.TryGetProperty("minLength", out var min) && length < min.GetInt32())
        {
            problems.Add(new("input-too-short", null, $"{what} must have at least {min.GetInt32()} characters."));
        }

        if (rule.TryGetProperty("maxLength", out var max) && length > max.GetInt32())
        {
            problems.Add(new("input-too-long", null, $"{what} must have at most {max.GetInt32()} characters."));
        }

        if (rule.TryGetProperty("enum", out var allowed) && !allowed.EnumerateArray().Any(a => a.GetString() == text))
        {
            problems.Add(new("input-not-allowed", null, $"{what} must be one of {string.Join(", ", allowed.EnumerateArray().Select(a => a.GetString()))}."));
        }

        // The pattern must match the whole value, so .NET's "$", which matches before a final line break, can't let one through.
        if (rule.TryGetProperty("pattern", out var pattern))
        {
            var match = Regex.Match(text, pattern.GetString()!, RegexOptions.CultureInvariant, Timeout);
            if (!(match.Success && match.Index == 0 && match.Length == text.Length))
            {
                problems.Add(new("input-not-allowed", null, $"{what} isn't in the form this tool takes."));
            }
        }
    }
}
