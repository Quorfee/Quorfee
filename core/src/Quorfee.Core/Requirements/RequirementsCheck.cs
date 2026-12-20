// SPDX-FileCopyrightText: 2026 David Billingham (Quorfee)
//
// SPDX-License-Identifier: MPL-2.0

using System.Globalization;
using System.Text.RegularExpressions;

namespace Quorfee.Core.Requirements;

/// <summary>
/// Checks a requirements model against the rules contracts/requirements/README.md says the schema can't express, and
/// against M4-01.R3: each rule is defined once, in the definitions, never per screen, per person or in another rule,
/// and nothing says how a rule is done.
/// </summary>
public static partial class RequirementsCheck
{
    private static readonly IReadOnlyDictionary<string, string[]> Allowed = new Dictionary<string, string[]>(StringComparer.Ordinal)
    {
        ["text"] = [DetailRules.Required, DetailRules.Lines, DetailRules.AtMostCharacters, DetailRules.NoTwoTheSame, DetailRules.StartsAs, DetailRules.GivenByApp],
        ["whole-number"] = [DetailRules.Required, DetailRules.Between, DetailRules.NoTwoTheSame, DetailRules.StartsAs, DetailRules.GivenByApp],
        ["number"] = [DetailRules.Required, DetailRules.Between, DetailRules.DecimalPlaces, DetailRules.NoTwoTheSame, DetailRules.StartsAs],
        ["date"] = [DetailRules.Required, DetailRules.NoTwoTheSame, DetailRules.GivenByApp],
        ["date-and-time"] = [DetailRules.Required, DetailRules.GivenByApp],
        ["one-of"] = [DetailRules.Required, DetailRules.StartsAs, DetailRules.RemovedChoice],
        ["link"] = [DetailRules.Required, DetailRules.NoTwoTheSame, DetailRules.WhenLinkedRemoved],
    };

    private static readonly IReadOnlyDictionary<string, string> KindNames = new Dictionary<string, string>(StringComparer.Ordinal)
    {
        ["text"] = "text",
        ["whole-number"] = "whole number",
        ["number"] = "number",
        ["date"] = "date",
        ["date-and-time"] = "date and time",
        ["one-of"] = "one-of",
        ["link"] = "link",
    };

    /// <summary>Every problem with the model, in the order its parts are written.</summary>
    public static IReadOnlyList<RequirementsProblem> Check(RequirementsModel model)
    {
        var problems = new List<RequirementsProblem>();
        void Problem(string code, string id, string message) => problems.Add(RequirementsProblem.At(code, model.PlaceOf(id), message));

        Ids(model, Problem);
        Things(model, Problem);
        DefinedOnce(model, Problem);
        SaysHow(model, Problem);
        return problems;
    }

    // 1 and 2: ids are unique across the model, and no two things have the same name.
    private static void Ids(RequirementsModel model, Action<string, string, string> problem)
    {
        var seen = new HashSet<string>(StringComparer.Ordinal);
        var ids = model.People.Select(p => p.Id)
            .Concat(model.Things.Select(t => t.Id))
            .Concat(model.Things.SelectMany(t => t.Details).Select(d => d.Id))
            .Concat(model.Rules.Select(r => r.Id))
            .Concat(model.Needs.Select(n => n.Id))
            .Concat(model.Screens.Select(s => s.Id));
        foreach (var id in ids)
        {
            if (!seen.Add(id))
            {
                problem("id-twice", id, $"{id} is used twice: ids are unique across an app's requirements");
            }
        }

        foreach (var group in model.Things.GroupBy(t => t.Name, StringComparer.Ordinal).Where(g => g.Count() > 1))
        {
            problem("name-twice", group.Skip(1).First().Id, $"two things are called {group.Key}, so a link can't name one of them");
        }
    }

    // 1 and 3 to 7: each detail's id, rules and links.
    private static void Things(RequirementsModel model, Action<string, string, string> problem)
    {
        var things = model.Things.ToDictionary(t => t.Id, StringComparer.Ordinal);
        var ruleIds = model.Rules.Select(r => r.Id).ToHashSet(StringComparer.Ordinal);
        foreach (var thing in model.Things)
        {
            var prefix = thing.Id["THING-".Length..] + ".";
            foreach (var detail in thing.Details)
            {
                var id = detail.Id;
                var kind = KindNames.GetValueOrDefault(detail.Kind, detail.Kind);
                if (!id.StartsWith(prefix, StringComparison.Ordinal))
                {
                    problem("detail-id", id, $"{id} is a detail of {thing.Id}, so its id starts {prefix}");
                }

                var rules = new Dictionary<string, DetailRule>(StringComparer.Ordinal);
                foreach (var rule in detail.Rules)
                {
                    // A one-of has a removed-choice rule for each choice removed, each with its own id.
                    if (!rules.TryAdd(rule.Rule == DetailRules.RemovedChoice ? rule.Id : rule.Rule, rule))
                    {
                        problem("rule-twice", rule.Id, $"{id} has its {rule.Rule} rule twice: a detail has each rule once");
                    }
                    else if (!Allowed.TryGetValue(detail.Kind, out var allowed) || !allowed.Contains(rule.Rule))
                    {
                        problem("rule-for-kind", rule.Id, $"{id}: a {kind} can't have the {rule.Rule} rule");
                    }
                }

                var given = rules.GetValueOrDefault(DetailRules.GivenByApp);
                if (detail.Kind == "text" && given is null && !rules.ContainsKey(DetailRules.Lines))
                {
                    problem("lines-missing", id, $"{id}: a text says whether it is one line or can run over several lines");
                }

                if (detail.Kind == "number" && !rules.ContainsKey(DetailRules.DecimalPlaces))
                {
                    problem("decimal-places-missing", id, $"{id}: a number says how many decimal places it keeps");
                }

                if (given is not null && (rules.ContainsKey(DetailRules.Required) || rules.ContainsKey(DetailRules.StartsAs)))
                {
                    problem("given-by-app", id, $"{id}: a detail the app gives is never required and never starts as a value people see");
                }

                switch (given?.Gives)
                {
                    case "who-added-it" when detail.Kind != "text":
                        problem("given-by-app", id, $"{id}: who added it is a text");
                        break;
                    case "when-it-was-added" when detail.Kind is not ("date" or "date-and-time"):
                        problem("given-by-app", id, $"{id}: when it was added is a date, or a date and time");
                        break;
                    case "as-rule-says" when detail.Kind is not ("text" or "whole-number" or "date"):
                        problem("given-by-app", id, $"{id}: a rule can give a text, a whole number or a date");
                        break;
                    default:
                        break;
                }

                if (given?.See is { } see && !ruleIds.Contains(see))
                {
                    problem("unknown-rule-id", id, $"{id}: is given as {see} says, but there is no rule of its own with that id");
                }

                if (rules.GetValueOrDefault(DetailRules.NoTwoTheSame) is { IgnoringCase: true } && detail.Kind != "text")
                {
                    problem("ignoring-case", id, $"{id}: only a text has upper and lower case to ignore");
                }

                if (rules.GetValueOrDefault(DetailRules.StartsAs) is { Value: { } start } && detail.Kind == "one-of" && detail.Options?.Contains(start.Text ?? "") != true)
                {
                    problem("starts-as", id, $"{id}: starts as {start}, which isn't one of its choices");
                }

                foreach (var removed in detail.Rules.Where(r => r.Rule == DetailRules.RemovedChoice && detail.Options?.Contains(r.Choice ?? "") == true))
                {
                    problem("removed-choice-offered", removed.Id, $"{id}: {removed.Choice} is removed, so it isn't one of its choices; a choice offered again has no removal sentence");
                }

                if (detail.Kind != "link")
                {
                    continue;
                }

                if (!things.TryGetValue(detail.To!, out var target))
                {
                    problem("unknown-thing", id, $"{id}: links to {detail.To}, which isn't a thing");
                    continue;
                }

                var removal = rules.GetValueOrDefault(DetailRules.WhenLinkedRemoved)?.Then;
                if (target.CanBe.Contains("removed") && removal is null)
                {
                    problem("when-linked-removed-missing", id, $"{id}: people can remove a {target.Name}, so it says what happens to this when a linked {target.Name} is removed");
                }

                if (removal == "unlink" && rules.ContainsKey(DetailRules.Required) && detail.Many != true)
                {
                    problem("required-link-unlinked", id, $"{id}: a required link to one {target.Name} can't just lose its link when the {target.Name} is removed");
                }
            }
        }

        foreach (var rule in model.Rules.Where(r => r.On is not null && !things.ContainsKey(r.On)))
        {
            problem("unknown-thing", rule.Id, $"{rule.Id}: is on {rule.On}, which isn't a thing");
        }

        foreach (var need in model.Needs)
        {
            foreach (var same in need.SameThing.Where(s => !things.ContainsKey(s.Thing)))
            {
                problem("unknown-thing", need.Id, $"{need.Id}: {same.Thing} isn't a thing");
            }

            if (need.Kind == "two-people-at-once" && need.SameThing.Count == 0)
            {
                problem("same-thing-missing", need.Id, $"{need.Id}: a need for two people at once says what counts as the same thing (M4-01.R3)");
            }
        }
    }

    // 8: each rule is defined once (M4-01.R3). A rule sentence of the language belongs in a detail's Rules cell, so one
    // on a screen or a person defines a rule there, per screen or per person. A rule of its own that names a detail and
    // says what one of that detail's rules already says repeats it.
    private static void DefinedOnce(RequirementsModel model, Action<string, string, string> problem)
    {
        var details = model.Things.SelectMany(t => t.Details).ToList();
        foreach (var screen in model.Screens)
        {
            foreach (var statement in screen.Statements)
            {
                if (RuleSentence(statement, details) is { } said)
                {
                    problem("rule-on-screen", screen.Id, $"{screen.Id}: \"{statement}\" says a rule ({said}). A rule is defined once, with its detail or as a rule of its own, never per screen (M4-01.R3)");
                }
            }
        }

        foreach (var person in model.People)
        {
            foreach (var statement in person.Can)
            {
                if (RuleSentence(statement, details) is { } said)
                {
                    problem("rule-on-person", person.Id, $"{person.Id}: \"{statement}\" says a rule ({said}). A rule is defined once, with its detail or as a rule of its own, never per person (M4-01.R3)");
                }
            }
        }

        foreach (var rule in model.Rules)
        {
            foreach (var detail in details.Where(d => Names(rule.Statement, d.Name)))
            {
                foreach (var detailRule in detail.Rules.Where(r => Repeats(rule.Statement, r)))
                {
                    problem("rule-repeated", rule.Id, $"{rule.Id}: says what {detailRule.Id} already says. A rule is defined once (M4-01.R3)");
                }
            }
        }
    }

    // The rule a statement says, in the language's own words, when it says one.
    private static string? RuleSentence(string statement, IReadOnlyList<RequirementsDetail> details)
    {
        foreach (var pattern in (Regex[])[AtMost(), BetweenWords(), Places(), NoTwo(), StartsAsWords()])
        {
            if (pattern.Match(statement) is { Success: true } m)
            {
                return m.Value;
            }
        }

        foreach (var detail in details)
        {
            if (Names(statement, detail.Name) && IsRequired().Match(statement) is { Success: true } required)
            {
                return $"{detail.Name} {required.Value}";
            }
        }

        return null;
    }

    private static bool Names(string statement, string name) =>
        Regex.IsMatch(statement, $@"\b{Regex.Escape(name)}\b", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant, TimeSpan.FromSeconds(1));

    // Whether a statement that names the detail says the same as one of its rules.
    private static bool Repeats(string statement, DetailRule rule)
    {
        static decimal Value(Group group) => decimal.Parse(group.Value, NumberStyles.AllowLeadingSign | NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture);

        return rule.Rule switch
        {
            DetailRules.Required => IsRequired().IsMatch(statement),
            DetailRules.AtMostCharacters => AtMost().Match(statement) is { Success: true } a && Value(a.Groups[1]) == rule.Characters,
            DetailRules.Between => BetweenWords().Match(statement) is { Success: true } b && Value(b.Groups[1]) == rule.From && Value(b.Groups[2]) == rule.To,
            DetailRules.DecimalPlaces => Places().Match(statement) is { Success: true } p && Value(p.Groups[1]) == rule.Places,
            DetailRules.NoTwoTheSame => NoTwo().IsMatch(statement),
            DetailRules.StartsAs => StartsAsWords().Match(statement) is { Success: true } s && s.Value.Contains(rule.Value?.ToString() ?? "\0", StringComparison.OrdinalIgnoreCase),
            _ => false,
        };
    }

    // Nothing says how a rule is done (M4-01.R3; contracts/requirements, "What the language never holds"). These are
    // the words that say where or by what mechanism something is done. Technology terms in general are `quorfee
    // check`'s (M2-04), with the owner's list of open standards.
    private static void SaysHow(RequirementsModel model, Action<string, string, string> problem)
    {
        void Look(string id, string? text)
        {
            if (text is not null && How().Match(text) is { Success: true } m)
            {
                problem("says-how", id, $"{id}: \"{m.Value}\" says how something is done. Requirements say what must be true, never how, so any adapter can meet them unchanged (M4-01.R3)");
            }
        }

        Look("the app", model.App.Description);
        foreach (var person in model.People)
        {
            Look(person.Id, person.Description);
            person.Can.ToList().ForEach(s => Look(person.Id, s));
        }

        foreach (var thing in model.Things)
        {
            Look(thing.Id, thing.Description);
        }

        foreach (var rule in model.Rules)
        {
            Look(rule.Id, rule.Statement);
        }

        foreach (var need in model.Needs)
        {
            Look(need.Id, need.Statement);
        }

        foreach (var screen in model.Screens)
        {
            Look(screen.Id, screen.Description);
            screen.Statements.ToList().ForEach(s => Look(screen.Id, s));
        }
    }

    [GeneratedRegex(@"\bat most ([1-9][0-9]*) characters?\b", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex AtMost();

    [GeneratedRegex(@"\bbetween (-?[0-9]+(?:\.[0-9]+)?) and (-?[0-9]+(?:\.[0-9]+)?)\b", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex BetweenWords();

    [GeneratedRegex(@"\bup to ([1-9][0-9]*) decimal places?\b", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex Places();

    [GeneratedRegex(@"\bno two\b[^.]*\bthe same\b", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex NoTwo();

    [GeneratedRegex(@"\bstarts as [^.]+", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex StartsAsWords();

    [GeneratedRegex(@"\b(?:is|are) required\b", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex IsRequired();

    [GeneratedRegex(
        @"\b(?:(?:enforced|validated|implemented) (?:by|in|on|at|with|using|through)|(?:client|server)[- ]side|on the (?:server|client)|in the (?:database|browser|front end|back end|user interface code)|(?:a)?synchronously|in (?:a |the )?(?:background )?(?:threads?|queues?|background jobs?)|from (?:a|the) cache|stored procedures?|foreign keys?|unique (?:index|indexes|constraints?)|database triggers?|regular expressions?)\b",
        RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex How();
}
