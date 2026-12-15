// SPDX-FileCopyrightText: 2026 David Billingham (Quorfee)
//
// SPDX-License-Identifier: MPL-2.0

using System.Text.Json;
using Quorfee.Core.Suites;

namespace Quorfee.Core.Tools;

/// <summary>
/// Checks a tool's input against its schema, for the keywords the contract's inputs use: an object, its properties,
/// whether others are allowed, and each property's type and string length. Anything else in the input is refused
/// (the tool server contract's decision 8).
/// </summary>
internal static class InputCheck
{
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

            var type = rule.TryGetProperty("type", out var t) ? t.GetString() : null;
            var ok = type switch
            {
                "string" => field.Value.ValueKind == JsonValueKind.String,
                "boolean" => field.Value.ValueKind is JsonValueKind.True or JsonValueKind.False,
                "object" => field.Value.ValueKind == JsonValueKind.Object,
                null => true,
                _ => false,
            };
            if (!ok)
            {
                problems.Add(new("input-type", null, $"`{field.Name}` must be a {type}."));
                continue;
            }

            if (type == "string")
            {
                // JSON Schema counts a string's length in Unicode code points.
                var length = field.Value.GetString()!.EnumerateRunes().Count();
                if (rule.TryGetProperty("minLength", out var min) && length < min.GetInt32())
                {
                    problems.Add(new("input-too-short", null, $"`{field.Name}` must have at least {min.GetInt32()} characters."));
                }

                if (rule.TryGetProperty("maxLength", out var max) && length > max.GetInt32())
                {
                    problems.Add(new("input-too-long", null, $"`{field.Name}` must have at most {max.GetInt32()} characters."));
                }
            }
        }

        return problems;
    }
}
