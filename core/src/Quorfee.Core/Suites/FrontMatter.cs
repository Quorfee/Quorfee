// SPDX-FileCopyrightText: 2026 David Billingham (Quorfee)
//
// SPDX-License-Identifier: MPL-2.0

using System.Globalization;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;

namespace Quorfee.Core.Suites;

/// <summary>
/// Writes and reads a flat front matter block between two <c>---</c> lines (ADR 0004, decision 1): one
/// <c>key: value</c> per field, each value a string, a list of strings or a boolean. A list is written in brackets
/// (<c>key: ["a", "b"]</c>) or as indented <c>- item</c> lines under <c>key:</c>. An indented list's items may instead
/// each be a flat map of strings (<c>- id: "a"</c>, then its other <c>key: value</c> lines indented further), as a
/// suite description's <c>apps</c> is (M2-07). That is all a suite description, a role manifest and a responsibility
/// need. Deeper nesting and the rest of the safe YAML subset come with <c>quorfee check</c> (M2), which reads every
/// kind of document.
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

    /// <summary>Reads a flat front matter block of string values only. Returns null, with the reason, when it can't.</summary>
    public static Dictionary<string, string>? Read(string document, out string? error)
    {
        var fields = ReadFields(document, typed: false, out error);
        if (fields is null)
        {
            return null;
        }

        // Read untyped, every value is a string.
        return fields.ToDictionary(field => field.Key, field => field.Value.Text!, StringComparer.Ordinal);
    }

    /// <summary>
    /// Reads a flat front matter block whose values are strings, lists of strings or booleans. Returns null, with the
    /// reason, when it can't.
    /// </summary>
    public static Dictionary<string, Value>? ReadFields(string document, out string? error) =>
        ReadFields(document, typed: true, out error);

    // With typed false, every value is read as a string, exactly as before lists and booleans could be read.
    private static Dictionary<string, Value>? ReadFields(string document, bool typed, out string? error)
    {
        error = null;
        if (!StartsWithFence(document))
        {
            error = "it doesn't start with a front matter block, a line holding only ---";
            return null;
        }

        var lines = document.Replace("\r\n", "\n", StringComparison.Ordinal).Split('\n');
        var fields = new Dictionary<string, Value>(StringComparer.Ordinal);
        for (var n = 1; n < lines.Length; n++)
        {
            var line = lines[n];
            if (line == Fence)
            {
                return fields;
            }

            if (IsBlank(line))
            {
                continue;
            }

            var match = Field().Match(line);
            if (!match.Success)
            {
                error = $"line {n + 1} of its front matter isn't a {(typed ? "" : "single ")}key: value line this version of Quorfee can read";
                return null;
            }

            var key = match.Groups[1].Value;
            if (fields.ContainsKey(key))
            {
                error = $"line {n + 1} of its front matter gives `{key}` a second time";
                return null;
            }

            var raw = match.Groups[2].Value.Trim();
            Value? value;
            if (typed && (raw.Length == 0 || raw.StartsWith('#')))
            {
                value = BlockList(lines, ref n);
            }
            else if (typed && raw.StartsWith('['))
            {
                var items = FlowList(raw);
                value = items is null ? null : new Value(null, items, n + 1);
            }
            else if (typed && Flag(raw) is { } flag)
            {
                value = new Value(null, null, n + 1, flag);
            }
            else
            {
                var text = Scalar(raw);
                value = text is null ? null : new Value(text, null, n + 1);
            }

            if (value is null)
            {
                error = $"line {n + 1} of its front matter: the value of `{key}` isn't a string{(typed ? ", a list of strings or true or false" : "")}";
                return null;
            }

            fields[key] = value;
        }

        error = "its front matter block has no closing --- line";
        return null;
    }

    /// <summary>
    /// A field's value: a string (<see cref="Text"/>), a list of strings (<see cref="Items"/>), a boolean
    /// (<see cref="Flag"/>) or a list of flat maps of strings (<see cref="Maps"/>).
    /// </summary>
    /// <param name="Line">The line of the document the field starts on, counted from 1.</param>
    public sealed record Value(string? Text, IReadOnlyList<string>? Items, int Line, bool? Flag = null, IReadOnlyList<IReadOnlyDictionary<string, string>>? Maps = null);

    // A plain true or false, in any of the forms YAML 1.2's core schema reads as a boolean, with an optional comment.
    private static bool? Flag(string raw)
    {
        var hash = raw.IndexOf(" #", StringComparison.Ordinal);
        return (hash >= 0 ? raw[..hash] : raw).Trim() switch
        {
            "true" or "True" or "TRUE" => true,
            "false" or "False" or "FALSE" => false,
            _ => null,
        };
    }

    private static bool IsBlank(string line) => line.Trim().Length == 0 || line.TrimStart().StartsWith('#');

    // The indented "- item" lines after "key:", each item a string, or each a flat map of strings: "- key: value",
    // then the map's other "key: value" lines, indented further than its dash. Moves n to the last line read. A key
    // with no item is refused, as YAML would read it as null; so is a list that mixes strings and maps.
    private static Value? BlockList(string[] lines, ref int n)
    {
        var start = n;
        var items = new List<string>();
        var maps = new List<IReadOnlyDictionary<string, string>>();
        while (n + 1 < lines.Length && lines[n + 1] != Fence)
        {
            var next = lines[n + 1];
            if (IsBlank(next))
            {
                n++;
                continue;
            }

            var item = BlockItem().Match(next);
            if (!item.Success)
            {
                break;
            }

            var raw = item.Groups[2].Value.Trim();
            var pair = Field().Match(raw);
            if (pair.Success && !raw.StartsWith('"') && !raw.StartsWith('\''))
            {
                var map = new Dictionary<string, string>(StringComparer.Ordinal);
                if (!AddPair(map, pair))
                {
                    return null;
                }

                n++;
                var dash = item.Groups[1].Value.Length;
                while (n + 1 < lines.Length && lines[n + 1] != Fence)
                {
                    var more = MapLine().Match(lines[n + 1]);
                    if (IsBlank(lines[n + 1]))
                    {
                        n++;
                        continue;
                    }

                    if (!more.Success || more.Groups[1].Value.Length <= dash)
                    {
                        break;
                    }

                    if (!AddPair(map, Field().Match(lines[n + 1].Trim())))
                    {
                        return null;
                    }

                    n++;
                }

                maps.Add(map);
                continue;
            }

            var text = Scalar(raw);
            if (text is null)
            {
                return null;
            }

            items.Add(text);
            n++;
        }

        if (items.Count > 0 && maps.Count > 0)
        {
            return null;
        }

        return items.Count > 0 ? new Value(null, items, start + 1)
            : maps.Count > 0 ? new Value(null, null, start + 1, Maps: maps)
            : null;
    }

    // One "key: value" of a map item, its value a string. Refused when the key is given twice or the value isn't a string.
    private static bool AddPair(Dictionary<string, string> map, Match pair)
    {
        if (!pair.Success || map.ContainsKey(pair.Groups[1].Value))
        {
            return false;
        }

        var text = Scalar(pair.Groups[2].Value.Trim());
        if (text is null)
        {
            return false;
        }

        map[pair.Groups[1].Value] = text;
        return true;
    }

    // A bracketed list of strings, with an optional comment after it: [], ["a", b, 'c']. Nested lists and maps are
    // refused.
    private static List<string>? FlowList(string raw)
    {
        var items = new List<string>();
        var i = 1;
        while (true)
        {
            while (i < raw.Length && raw[i] == ' ')
            {
                i++;
            }

            if (i < raw.Length && raw[i] == ']' && items.Count == 0)
            {
                return IsComment(raw[(i + 1)..]) ? items : null;
            }

            var end = i;
            if (end < raw.Length && (raw[end] == '"' || raw[end] == '\''))
            {
                var close = ClosingQuote(raw[end..]);
                if (close < 0)
                {
                    return null;
                }

                end += close + 1;
            }

            while (end < raw.Length && raw[end] != ',' && raw[end] != ']')
            {
                end++;
            }

            if (end >= raw.Length)
            {
                return null;
            }

            var item = raw[i..end].Trim();
            var text = item.Contains('[') || item.Contains('{') ? null : Scalar(item);
            if (text is null)
            {
                return null;
            }

            items.Add(text);
            if (raw[end] == ']')
            {
                return IsComment(raw[(end + 1)..]) ? items : null;
            }

            i = end + 1;
        }
    }

    // A JSON string, which YAML reads as the same double-quoted string. Only the quote, the backslash and control
    // characters are escaped, so a name in any script stays readable in the file.
    internal static string Quote(string value)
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

    [GeneratedRegex("^( +)- (.*)$", RegexOptions.CultureInvariant)]
    private static partial Regex BlockItem();

    [GeneratedRegex("^( +)[A-Za-z][A-Za-z0-9_-]*:(?: .*)?$", RegexOptions.CultureInvariant)]
    private static partial Regex MapLine();

    // YAML 1.2's core schema: null, booleans, integers and floats.
    [GeneratedRegex(@"^(?:~|null|Null|NULL|true|True|TRUE|false|False|FALSE|[-+]?[0-9]+|0o[0-7]+|0x[0-9a-fA-F]+|[-+]?(?:\.[0-9]+|[0-9]+(?:\.[0-9]*)?)(?:[eE][-+]?[0-9]+)?|[-+]?\.(?:inf|Inf|INF)|\.(?:nan|NaN|NAN))$", RegexOptions.CultureInvariant)]
    private static partial Regex NotAString();
}
