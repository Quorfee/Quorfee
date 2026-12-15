// SPDX-FileCopyrightText: 2026 David Billingham (Quorfee)
//
// SPDX-License-Identifier: MPL-2.0

using System.Globalization;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;

namespace Quorfee.Core.Suites;

/// <summary>
/// Writes and reads a flat front matter block: one <c>key: value</c> per line, between two <c>---</c> lines, with
/// string values only (ADR 0004, decision 1). This is all a suite description needs. Nested values, lists and the
/// rest of the safe YAML subset come with <c>quorfee check</c> (M2), which reads every kind of document.
/// </summary>
internal static partial class FrontMatter
{
    private const string Fence = "---";

    /// <summary>Renders a front matter block. A value is double-quoted, as a JSON string, unless told not to be.</summary>
    public static string Render(IEnumerable<(string Key, string Value, bool Quote)> fields)
    {
        var text = new StringBuilder().Append(Fence).Append('\n');
        foreach (var (key, value, quote) in fields)
        {
            text.Append(key).Append(": ").Append(quote ? Quote(value) : value).Append('\n');
        }

        return text.Append(Fence).Append('\n').ToString();
    }

    /// <summary>Whether a document starts with a front matter block at all.</summary>
    public static bool StartsWithFence(string document) =>
        document.StartsWith(Fence + "\n", StringComparison.Ordinal) || document.StartsWith(Fence + "\r\n", StringComparison.Ordinal);

    /// <summary>Reads a flat front matter block. Returns null, with the reason, when it can't.</summary>
    public static Dictionary<string, string>? Read(string document, out string? error)
    {
        error = null;
        if (!StartsWithFence(document))
        {
            error = "it doesn't start with a front matter block, a line holding only ---";
            return null;
        }

        var lines = document.Replace("\r\n", "\n", StringComparison.Ordinal).Split('\n');
        var fields = new Dictionary<string, string>(StringComparer.Ordinal);
        for (var n = 1; n < lines.Length; n++)
        {
            var line = lines[n];
            if (line == Fence)
            {
                return fields;
            }

            if (line.Trim().Length == 0 || line.TrimStart().StartsWith('#'))
            {
                continue;
            }

            var match = Field().Match(line);
            if (!match.Success)
            {
                error = $"line {n + 1} of its front matter isn't a single key: value line this version of Quorfee can read";
                return null;
            }

            var key = match.Groups[1].Value;
            if (fields.ContainsKey(key))
            {
                error = $"line {n + 1} of its front matter gives `{key}` a second time";
                return null;
            }

            var value = Scalar(match.Groups[2].Value.Trim());
            if (value is null)
            {
                error = $"line {n + 1} of its front matter: the value of `{key}` isn't a string";
                return null;
            }

            fields[key] = value;
        }

        error = "its front matter block has no closing --- line";
        return null;
    }

    // A JSON string, which YAML reads as the same double-quoted string. Only the quote, the backslash and control
    // characters are escaped, so a name in any script stays readable in the file.
    private static string Quote(string value)
    {
        var text = new StringBuilder(value.Length + 2).Append('"');
        foreach (var c in value)
        {
            _ = c switch
            {
                '"' => text.Append("\\\""),
                '\\' => text.Append("\\\\"),
                '\n' => text.Append("\\n"),
                '\t' => text.Append("\\t"),
                _ when char.IsControl(c) => text.Append(CultureInfo.InvariantCulture, $"\\u{(int)c:x4}"),
                _ => text.Append(c),
            };
        }

        return text.Append('"').ToString();
    }

    // A string value: double-quoted (read as a JSON string, which YAML reads the same way), single-quoted, or plain,
    // each with an optional comment after it. A plain value YAML would read as something other than a string (null,
    // true, a number) isn't a string.
    private static string? Scalar(string raw)
    {
        if (raw.StartsWith('"') || raw.StartsWith('\''))
        {
            var end = ClosingQuote(raw);
            if (end < 0 || !IsComment(raw[(end + 1)..]))
            {
                return null;
            }

            if (raw[0] == '\'')
            {
                return raw[1..end].Replace("''", "'", StringComparison.Ordinal);
            }

            try
            {
                using var json = JsonDocument.Parse(raw[..(end + 1)]);
                return json.RootElement.GetString();
            }
            catch (JsonException)
            {
                return null;
            }
        }

        var hash = raw.IndexOf(" #", StringComparison.Ordinal);
        var plain = (hash >= 0 ? raw[..hash] : raw).Trim();
        return plain.Length == 0 || NotAString().IsMatch(plain) || "[]{}&*!|>%@`\"'#".Contains(plain[0]) ? null : plain;
    }

    // Where a quoted value ends: a double-quoted one at the first quote not escaped by a backslash, a single-quoted
    // one at the first quote not doubled. Returns -1 when it doesn't end.
    private static int ClosingQuote(string raw)
    {
        for (var i = 1; i < raw.Length; i++)
        {
            if (raw[0] == '"' && raw[i] == '\\')
            {
                i++;
            }
            else if (raw[i] == raw[0])
            {
                if (raw[0] == '\'' && i + 1 < raw.Length && raw[i + 1] == '\'')
                {
                    i++;
                    continue;
                }

                return i;
            }
        }

        return -1;
    }

    private static bool IsComment(string rest) => rest.Length == 0 || (char.IsWhiteSpace(rest[0]) && (rest.Trim().Length == 0 || rest.TrimStart().StartsWith('#')));

    [GeneratedRegex("^([A-Za-z][A-Za-z0-9_-]*):(?: (.*))?$", RegexOptions.CultureInvariant)]
    private static partial Regex Field();

    // YAML 1.2's core schema: null, booleans, integers and floats.
    [GeneratedRegex(@"^(?:~|null|Null|NULL|true|True|TRUE|false|False|FALSE|[-+]?[0-9]+|0o[0-7]+|0x[0-9a-fA-F]+|[-+]?(?:\.[0-9]+|[0-9]+(?:\.[0-9]*)?)(?:[eE][-+]?[0-9]+)?|[-+]?\.(?:inf|Inf|INF)|\.(?:nan|NaN|NAN))$", RegexOptions.CultureInvariant)]
    private static partial Regex NotAString();
}
