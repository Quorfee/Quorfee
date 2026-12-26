// SPDX-FileCopyrightText: 2026 David Billingham (Quorfee)
//
// SPDX-License-Identifier: MPL-2.0

using System.Text;
using System.Text.Json;
using Quorfee.Core.Suites;

namespace Quorfee.Core.Profiles;

/// <summary>
/// Reads and writes <c>profile.md</c>: its front matter as a <see cref="Profile"/>, within ADR 0004's safe subset
/// of YAML as the profile contract uses it (plain or double-quoted scalars, <c>true</c> and <c>false</c>, bracketed
/// lists of double-quoted strings, nested maps, and lists of maps), and its body for people. A profile is written
/// in one canonical form, so reading what was written gives the same profile back.
/// </summary>
public static class ProfileText
{
    /// <summary>The profile's file, at the suite repository's root.</summary>
    public const string FileName = "profile.md";

    /// <summary>The body of a profile that is set up, for people.</summary>
    public const string Body =
        "# Profile\n\n" +
        "The owner's suite-level choices: who the suite is for and who owns it, the adapter chosen for each capability, " +
        "the other answers to the setup interview, and who holds each gate's responsibility. Change it only through a Change.\n";

    /// <summary>
    /// Reads a profile document's front matter. Returns null, with problems in plain words, when it has no front
    /// matter, or its front matter can't be read as a profile. It checks shape only; <see cref="ProfileRules"/>
    /// checks the rest.
    /// </summary>
    public static Profile? Read(string document, List<string> problems)
    {
        var tree = Tree(document, problems);
        if (tree is null)
        {
            return null;
        }

        var before = problems.Count;
        var format = Scalar(tree, "format", problems);
        var profile = new Profile
        {
            Format = format ?? "",
            Interview = Scalar(tree, "interview", problems),
            OwnerType = Scalar(tree, "owner-type", problems),
            Owner = Scalar(tree, "owner", problems),
            Adapters = StringMap(tree, "adapters", problems),
            Answers = AnswersOf(tree, problems),
            Planned = PlannedOf(tree, problems),
            AskLater = List(tree, "ask-later", problems) ?? [],
            Gates = GatesOf(tree, problems),
            ProfileChanges = ChangesOf(tree, problems),
        };
        if (format is null)
        {
            problems.Add("The profile has no format.");
        }

        return problems.Count == before ? profile : null;
    }

    /// <summary>Renders a profile in its canonical form, with <paramref name="body"/> under the front matter.</summary>
    public static string Render(Profile profile, string? body = null)
    {
        var text = new StringBuilder("---\n");
        text.Append("format: ").Append(profile.Format).Append('\n');
        Field(text, "interview", profile.Interview);
        Field(text, "owner-type", profile.OwnerType);
        Field(text, "owner", profile.Owner);
        if (profile.Adapters.Count > 0)
        {
            text.Append("adapters:\n");
            foreach (var (capability, adapter) in profile.Adapters.OrderBy(a => a.Key, StringComparer.Ordinal))
            {
                text.Append("  ").Append(capability).Append(": ").Append(Quote(adapter)).Append('\n');
            }
        }

        if (profile.Answers.Count > 0)
        {
            text.Append("answers:\n");
            foreach (var (question, answer) in profile.Answers)
            {
                text.Append("  ").Append(question).Append(": ").Append(answer.Ids is { } ids ? ListOf(ids) : Quote(answer.Text!)).Append('\n');
            }
        }

        if (profile.Planned.Count > 0)
        {
            text.Append("planned:\n");
            foreach (var p in profile.Planned)
            {
                text.Append("  - question: ").Append(Quote(p.Question)).Append('\n');
                text.Append("    option: ").Append(Quote(p.Option)).Append('\n');
                if (p.ProposeAt is not null)
                {
                    text.Append("    propose-at: ").Append(Quote(p.ProposeAt)).Append('\n');
                }
            }
        }

        if (profile.AskLater.Count > 0)
        {
            text.Append("ask-later: ").Append(ListOf(profile.AskLater)).Append('\n');
        }

        if (profile.Gates.Count > 0)
        {
            text.Append("gates:\n");
            foreach (var (gate, holders) in profile.Gates)
            {
                text.Append("  ").Append(gate).Append(":\n");
                foreach (var h in holders)
                {
                    text.Append("    - ").Append(h.Person is not null ? "person" : "ai-role").Append(": ").Append(Quote(h.Person ?? h.AiRole!)).Append('\n');
                }
            }
        }

        if (profile.ProfileChanges is { } changes)
        {
            text.Append("profile-changes:\n");
            if (changes.Gate is not null)
            {
                text.Append("  gate: ").Append(Quote(changes.Gate)).Append('\n');
            }

            text.Append("  needs-approval: ").Append(changes.NeedsApproval ? "true" : "false").Append('\n');
        }

        return text.Append("---\n").Append(body ?? Body).ToString();
    }

    /// <summary>The body under a document's front matter, or null when it has none.</summary>
    public static string? BodyOf(string document)
    {
        var lines = document.Replace("\r\n", "\n", StringComparison.Ordinal).Split('\n');
        if (lines.Length == 0 || lines[0] != "---")
        {
            return null;
        }

        var end = Array.IndexOf(lines, "---", 1);
        return end < 0 ? null : string.Join('\n', lines.Skip(end + 1));
    }

    /// <summary>A value written as a double-quoted string, as JSON writes one.</summary>
    public static string Quote(string value) => FrontMatter.Quote(value);

    private static void Field(StringBuilder text, string key, string? value)
    {
        if (value is not null)
        {
            text.Append(key).Append(": ").Append(Quote(value)).Append('\n');
        }
    }

    private static string ListOf(IEnumerable<string> values) => "[" + string.Join(", ", values.Select(Quote)) + "]";

    // --- Reading -----------------------------------------------------------------------------------------------

    private abstract record Node(int Line);

    private sealed record ScalarNode(int Line, string Value, bool Quoted) : Node(Line);

    private sealed record ListNode(int Line, IReadOnlyList<Node> Items) : Node(Line);

    private sealed record MapNode(int Line, IReadOnlyList<KeyValuePair<string, Node>> Entries) : Node(Line);

    private sealed record ItemsNode(int Line, IReadOnlyList<string> Values) : Node(Line);

    private static MapNode? Tree(string document, List<string> problems)
    {
        var lines = document.Replace("\r\n", "\n", StringComparison.Ordinal).Split('\n');
        if (lines.Length == 0 || lines[0] != "---")
        {
            problems.Add("profile.md has no front matter.");
            return null;
        }

        var end = Array.IndexOf(lines, "---", 1);
        if (end < 0)
        {
            problems.Add("profile.md's front matter has no closing ---.");
            return null;
        }

        var block = new List<(int Number, int Indent, string Text)>();
        for (var i = 1; i < end; i++)
        {
            if (lines[i].Trim().Length == 0)
            {
                continue;
            }

            if (lines[i].Contains('\t', StringComparison.Ordinal))
            {
                problems.Add($"Line {i + 1} of profile.md's front matter is indented with a tab.");
                return null;
            }

            var indent = lines[i].Length - lines[i].TrimStart(' ').Length;
            block.Add((i + 1, indent, lines[i][indent..].TrimEnd()));
        }

        var position = 0;
        var tree = ParseMap(block, ref position, 0, problems);
        if (tree is not null && position < block.Count)
        {
            problems.Add($"Line {block[position].Number} of profile.md's front matter is indented where it can't be.");
            return null;
        }

        return tree;
    }

    private static MapNode? ParseMap(List<(int Number, int Indent, string Text)> block, ref int position, int indent, List<string> problems)
    {
        var entries = new List<KeyValuePair<string, Node>>();
        var first = position < block.Count ? block[position].Number : 0;
        while (position < block.Count && block[position].Indent == indent && !block[position].Text.StartsWith("- ", StringComparison.Ordinal))
        {
            var (number, _, text) = block[position];
            var colon = text.IndexOf(':', StringComparison.Ordinal);
            if (colon <= 0 || (colon + 1 < text.Length && text[colon + 1] != ' '))
            {
                problems.Add($"Line {number} of profile.md's front matter isn't a key and its value.");
                return null;
            }

            var key = text[..colon];
            if (entries.Any(e => e.Key == key))
            {
                problems.Add($"Line {number} of profile.md's front matter gives {key} twice.");
                return null;
            }

            var value = text[(colon + 1)..].Trim();
            position++;
            Node? node;
            if (value.Length > 0)
            {
                node = ScalarOf(number, value, problems);
            }
            else if (position < block.Count && block[position].Indent > indent)
            {
                var inner = block[position].Indent;
                node = block[position].Text.StartsWith("- ", StringComparison.Ordinal)
                    ? ParseList(block, ref position, inner, problems)
                    : ParseMap(block, ref position, inner, problems);
            }
            else
            {
                problems.Add($"Line {number} of profile.md's front matter gives {key} no value.");
                return null;
            }

            if (node is null)
            {
                return null;
            }

            entries.Add(new(key, node));
        }

        if (position < block.Count && block[position].Indent > indent)
        {
            problems.Add($"Line {block[position].Number} of profile.md's front matter is indented where it can't be.");
            return null;
        }

        return new MapNode(first, entries);
    }

    private static ListNode? ParseList(List<(int Number, int Indent, string Text)> block, ref int position, int indent, List<string> problems)
    {
        var items = new List<Node>();
        var first = block[position].Number;
        while (position < block.Count && block[position].Indent == indent && block[position].Text.StartsWith("- ", StringComparison.Ordinal))
        {
            // An item is a map: its first entry on the dash's line, the rest indented under it, two further in.
            var (number, _, text) = block[position];
            block[position] = (number, indent + 2, text[2..]);
            var item = ParseMap(block, ref position, indent + 2, problems);
            if (item is null)
            {
                return null;
            }

            items.Add(item);
        }

        return new ListNode(first, items);
    }

    private static Node? ScalarOf(int number, string value, List<string> problems)
    {
        try
        {
            if (value.StartsWith('"') || value.StartsWith('['))
            {
                using var json = JsonDocument.Parse(value);
                var root = json.RootElement;
                if (root.ValueKind == JsonValueKind.String)
                {
                    return new ScalarNode(number, root.GetString()!, true);
                }

                if (root.ValueKind == JsonValueKind.Array && root.EnumerateArray().All(e => e.ValueKind == JsonValueKind.String))
                {
                    return new ItemsNode(number, [.. root.EnumerateArray().Select(e => e.GetString()!)]);
                }

                throw new JsonException("Not a string or a list of strings.");
            }
        }
        catch (JsonException)
        {
            problems.Add($"Line {number} of profile.md's front matter has a value that can't be read: quote it as a JSON string, or a list of them.");
            return null;
        }

        if (value.StartsWith('\'') || value.StartsWith('{') || value.StartsWith('&') || value.StartsWith('*') || value.StartsWith('!') || value.StartsWith('|') || value.StartsWith('>'))
        {
            problems.Add($"Line {number} of profile.md's front matter uses YAML the profile doesn't: quote the value as a JSON string.");
            return null;
        }

        return new ScalarNode(number, value, false);
    }

    private static Node? Get(MapNode map, string key) => map.Entries.FirstOrDefault(e => e.Key == key).Value;

    private static string? Scalar(MapNode map, string key, List<string> problems)
    {
        switch (Get(map, key))
        {
            case null:
                return null;
            case ScalarNode s:
                return s.Value;
            case var other:
                problems.Add($"Line {other.Line}: {key} must be a single value.");
                return null;
        }
    }

    private static IReadOnlyList<string>? List(MapNode map, string key, List<string> problems)
    {
        switch (Get(map, key))
        {
            case null:
                return null;
            case ItemsNode items:
                return items.Values;
            case var other:
                problems.Add($"Line {other.Line}: {key} must be a list in brackets, such as [\"a\", \"b\"].");
                return null;
        }
    }

    private static IReadOnlyDictionary<string, string> StringMap(MapNode map, string key, List<string> problems)
    {
        var result = new SortedDictionary<string, string>(StringComparer.Ordinal);
        switch (Get(map, key))
        {
            case null:
                break;
            case MapNode inner:
                foreach (var (k, v) in inner.Entries)
                {
                    if (v is ScalarNode s)
                    {
                        result[k] = s.Value;
                    }
                    else
                    {
                        problems.Add($"Line {v.Line}: {key}'s {k} must be a single value.");
                    }
                }

                break;
            case var other:
                problems.Add($"Line {other.Line}: {key} must be a map, one entry per line.");
                break;
        }

        return result;
    }

    private static List<KeyValuePair<string, ProfileAnswer>> AnswersOf(MapNode map, List<string> problems)
    {
        var result = new List<KeyValuePair<string, ProfileAnswer>>();
        switch (Get(map, "answers"))
        {
            case null:
                break;
            case MapNode inner:
                foreach (var (k, v) in inner.Entries)
                {
                    switch (v)
                    {
                        case ItemsNode items:
                            result.Add(new(k, new ProfileAnswer(items.Values, null)));
                            break;
                        case ScalarNode s:
                            result.Add(new(k, ProfileAnswer.Words(s.Value)));
                            break;
                        default:
                            problems.Add($"Line {v.Line}: the answer to {k} must be a list of ids or the owner's own words.");
                            break;
                    }
                }

                break;
            case var other:
                problems.Add($"Line {other.Line}: answers must be a map, one answer per line.");
                break;
        }

        return result;
    }

    private static List<ProfilePlanned> PlannedOf(MapNode map, List<string> problems)
    {
        var result = new List<ProfilePlanned>();
        switch (Get(map, "planned"))
        {
            case null:
                break;
            case ListNode list:
                foreach (var item in list.Items.Cast<MapNode>())
                {
                    var question = Scalar(item, "question", problems);
                    var option = Scalar(item, "option", problems);
                    if (question is null || option is null)
                    {
                        problems.Add($"Line {item.Line}: a planned option needs its question and its option.");
                        continue;
                    }

                    result.Add(new(question, option, Scalar(item, "propose-at", problems)));
                }

                break;
            case var other:
                problems.Add($"Line {other.Line}: planned must be a list of options, each starting with -.");
                break;
        }

        return result;
    }

    private static List<KeyValuePair<string, IReadOnlyList<GateHolder>>> GatesOf(MapNode map, List<string> problems)
    {
        var result = new List<KeyValuePair<string, IReadOnlyList<GateHolder>>>();
        switch (Get(map, "gates"))
        {
            case null:
                break;
            case MapNode inner:
                foreach (var (gate, v) in inner.Entries)
                {
                    if (v is not ListNode list)
                    {
                        problems.Add($"Line {v.Line}: the holders of {gate} must be a list, each starting with -.");
                        continue;
                    }

                    var holders = new List<GateHolder>();
                    foreach (var item in list.Items.Cast<MapNode>())
                    {
                        if (item.Entries.Count != 1 || item.Entries[0].Value is not ScalarNode s || item.Entries[0].Key is not ("person" or "ai-role"))
                        {
                            problems.Add($"Line {item.Line}: a holder of {gate} is either person: <name> or ai-role: <role id>.");
                            continue;
                        }

                        holders.Add(item.Entries[0].Key == "person" ? GateHolder.PersonNamed(s.Value) : GateHolder.Role(s.Value));
                    }

                    result.Add(new(gate, holders));
                }

                break;
            case var other:
                problems.Add($"Line {other.Line}: gates must be a map of responsibilities to their holders.");
                break;
        }

        return result;
    }

    private static ProfileChangeApproval? ChangesOf(MapNode map, List<string> problems)
    {
        switch (Get(map, "profile-changes"))
        {
            case null:
                return null;
            case MapNode inner:
                var gate = Scalar(inner, "gate", problems);
                var needs = Scalar(inner, "needs-approval", problems);
                if (inner.Entries.Any(e => e.Key is not ("gate" or "needs-approval")))
                {
                    problems.Add($"Line {inner.Line}: profile-changes holds only gate and needs-approval.");
                    return null;
                }

                if (Get(inner, "needs-approval") is not ScalarNode { Quoted: false } || needs is not ("true" or "false"))
                {
                    problems.Add($"Line {inner.Line}: profile-changes needs needs-approval, true or false.");
                    return null;
                }

                return new(gate, needs == "true");
            case var other:
                problems.Add($"Line {other.Line}: profile-changes must be a map.");
                return null;
        }
    }
}
