// SPDX-FileCopyrightText: 2026 David Billingham (Quorfee)
//
// SPDX-License-Identifier: MPL-2.0

using System.Globalization;
using System.Text;
using System.Text.Json;

namespace Quorfee.Core.Bundles;

/// <summary>
/// Canonical JSON, RFC 8785 (the JSON Canonicalization Scheme), for the values a manifest holds
/// (ADR 0004, decision 2). Integers only: a manifest has no fractional numbers, and a number that
/// isn't an integer within ±2^53 is refused rather than guessed at.
/// </summary>
public static class CanonicalJson
{
    private const long MaxSafeInteger = 9_007_199_254_740_991;

    /// <summary>Writes <paramref name="value"/> in canonical form, leaving out any top-level property named in <paramref name="omit"/>.</summary>
    /// <exception cref="FormatException">The value holds something canonical JSON can't be made from here.</exception>
    public static byte[] Serialize(JsonElement value, string? omit = null)
    {
        var text = new StringBuilder();
        Write(value, text, omit);
        return new UTF8Encoding(encoderShouldEmitUTF8Identifier: false, throwOnInvalidBytes: true).GetBytes(text.ToString());
    }

    private static void Write(JsonElement value, StringBuilder text, string? omit)
    {
        switch (value.ValueKind)
        {
            case JsonValueKind.Object:
                var names = new HashSet<string>(StringComparer.Ordinal);
                var properties = new List<JsonProperty>();
                foreach (var property in value.EnumerateObject())
                {
                    if (!names.Add(property.Name))
                    {
                        throw new FormatException($"The name \"{property.Name}\" appears twice in one object.");
                    }

                    if (property.Name != omit)
                    {
                        properties.Add(property);
                    }
                }

                // RFC 8785 sorts names by their UTF-16 code units, which is what ordinal comparison does.
                properties.Sort((a, b) => string.CompareOrdinal(a.Name, b.Name));
                text.Append('{');
                for (var i = 0; i < properties.Count; i++)
                {
                    if (i > 0)
                    {
                        text.Append(',');
                    }

                    WriteString(properties[i].Name, text);
                    text.Append(':');
                    Write(properties[i].Value, text, omit: null);
                }

                text.Append('}');
                break;

            case JsonValueKind.Array:
                text.Append('[');
                var first = true;
                foreach (var item in value.EnumerateArray())
                {
                    if (!first)
                    {
                        text.Append(',');
                    }

                    first = false;
                    Write(item, text, omit: null);
                }

                text.Append(']');
                break;

            case JsonValueKind.String:
                WriteString(value.GetString()!, text);
                break;

            case JsonValueKind.Number:
                if (!value.TryGetInt64(out var number) || number > MaxSafeInteger || number < -MaxSafeInteger)
                {
                    throw new FormatException($"The number {value.GetRawText()} isn't a whole number a manifest can hold.");
                }

                text.Append(number.ToString(CultureInfo.InvariantCulture));
                break;

            case JsonValueKind.True:
                text.Append("true");
                break;

            case JsonValueKind.False:
                text.Append("false");
                break;

            case JsonValueKind.Null:
                text.Append("null");
                break;

            default:
                throw new FormatException("The JSON value is incomplete.");
        }
    }

    private static void WriteString(string value, StringBuilder text)
    {
        text.Append('"');
        foreach (var c in value)
        {
            switch (c)
            {
                case '"': text.Append("\\\""); break;
                case '\\': text.Append("\\\\"); break;
                case '\b': text.Append("\\b"); break;
                case '\f': text.Append("\\f"); break;
                case '\n': text.Append("\\n"); break;
                case '\r': text.Append("\\r"); break;
                case '\t': text.Append("\\t"); break;
                default:
                    if (c < 0x20)
                    {
                        text.Append("\\u").Append(((int)c).ToString("x4", CultureInfo.InvariantCulture));
                    }
                    else
                    {
                        text.Append(c);
                    }

                    break;
            }
        }

        text.Append('"');
    }
}
