// SPDX-FileCopyrightText: 2026 David Billingham (Quorfee)
//
// SPDX-License-Identifier: MPL-2.0

using System.Globalization;

namespace Quorfee.Core.Requirements;

/// <summary>
/// A rule that now refuses data the app may already keep (M4-01.R5), found by comparing the requirements before and
/// after a change.
/// </summary>
/// <param name="Rule">The id of the rule as it is after the change: a detail's rule, such as <c>tool.name/at-most-characters</c>.</param>
/// <param name="What">What tightened, in plain words.</param>
/// <param name="ExistingData">What the requirements say happens to data the rule now refuses, if they say.</param>
public sealed record Tightening(string Rule, string What, ExistingData? ExistingData);

/// <summary>One of an informer's options: the choice, the sentence that makes it, and what follows from it.</summary>
/// <param name="Choice"><c>keep</c>, <c>fix-at-next-change</c> or <c>fix-on-upgrade</c>, as the model names it.</param>
/// <param name="Sentence">The sentence the writer adds after the rule to choose it.</param>
/// <param name="Consequence">What follows from choosing it, in plain words.</param>
public sealed record InformerOption(string Choice, string Sentence, string Consequence);

/// <summary>
/// An informer (INFORMERS.md): a choice someone must make before a change can be accepted, with its options and their
/// consequences. It goes through M3-09, which routes it to whoever the profile names, once M3-09 exists.
/// </summary>
/// <param name="About">The id of the rule it is about.</param>
/// <param name="Limit">What was hit, and the need it affects.</param>
/// <param name="Options">The options, each with its consequence.</param>
/// <param name="Recommendation">The option recommended, when there is one; null when the choice depends on the users' data, which only they know.</param>
public sealed record Informer(string About, string Limit, IReadOnlyList<InformerOption> Options, string? Recommendation);

/// <summary>What comparing the requirements before and after a change found.</summary>
/// <param name="Tightenings">Every rule the change tightened, with or without a clause for existing data.</param>
/// <param name="Problems">Each tightening refused: one with no clause for existing data, or one the language has no place for a clause about.</param>
/// <param name="Informers">For each tightening with no clause, the informer with the three options.</param>
/// <param name="ToJudge">
/// Rules of their own that are new or changed and say nothing about existing data. A rule of its own is a statement, so
/// the core can't tell whether it now refuses what was allowed: whoever changed it says, and adds the clause if it does.
/// </param>
public sealed record RequirementsComparison(
    IReadOnlyList<Tightening> Tightenings,
    IReadOnlyList<RequirementsProblem> Problems,
    IReadOnlyList<Informer> Informers,
    IReadOnlyList<string> ToJudge)
{
    /// <summary>Whether the change can be accepted: nothing it tightened is left without a clause.</summary>
    public bool Accepted => Problems.Count == 0;
}

/// <summary>
/// Compares an app's requirements before and after a change, finds each rule that was tightened, and refuses a
/// tightened rule that doesn't say what happens to the data it now refuses, raising an informer with the three options
/// (M4-01.R5; contracts/requirements/README.md, "When a rule is tightened").
/// </summary>
public static class RequirementsChange
{
    /// <summary>Compares two models of the same app's requirements, each read and checked.</summary>
    public static RequirementsComparison Compare(RequirementsModel before, RequirementsModel after)
    {
        var tightenings = new List<Tightening>();
        var problems = new List<RequirementsProblem>();
        var informers = new List<Informer>();
        var beforeThings = before.Things.ToDictionary(t => t.Id, StringComparer.Ordinal);

        void Tightened(RequirementsDetail detail, DetailRule rule, string what)
        {
            var tightening = new Tightening(rule.Id, what, rule.ExistingData);
            tightenings.Add(tightening);
            if (rule.ExistingData is null)
            {
                problems.Add(RequirementsProblem.At("tightened-without-clause", after.PlaceOf(rule.Id), $"{rule.Id}: {what}, so it may refuse data the app already keeps. Say what happens to that data, in a sentence after the rule (M4-01.R5)"));
                informers.Add(InformerFor(detail, rule, what));
            }
        }

        void NoPlace(RequirementsDetail detail, string what)
        {
            tightenings.Add(new Tightening(detail.Id, what, null));
            problems.Add(RequirementsProblem.At("tightened-without-place", after.PlaceOf(detail.Id), $"{detail.Id}: {what}, so it may refuse data the app already keeps, and {RequirementsContract.Format} has no place for a sentence about that data. Until a Change gives it one, make it a new detail instead (M4-01.R5)"));
        }

        foreach (var thing in after.Things)
        {
            if (!beforeThings.TryGetValue(thing.Id, out var earlier))
            {
                continue; // A new thing has no data yet.
            }

            var earlierDetails = earlier.Details.ToDictionary(d => d.Id, StringComparer.Ordinal);
            foreach (var detail in thing.Details)
            {
                var rules = detail.Rules.ToDictionary(r => r.Rule, StringComparer.Ordinal);
                if (!earlierDetails.TryGetValue(detail.Id, out var was))
                {
                    // A new detail of a thing the app already keeps: every one kept has no value for it.
                    if (rules.GetValueOrDefault(DetailRules.Required) is { } newRequired)
                    {
                        Tightened(detail, newRequired, $"is a new detail of {thing.Name} and required, and every {thing.Name} already kept has no value for it");
                    }

                    continue;
                }

                if (was.Kind != detail.Kind || was.To != detail.To)
                {
                    NoPlace(detail, $"its kind changed from {Kind(was)} to {Kind(detail)}");
                    continue;
                }

                if (was.Many == true && detail.Many == false)
                {
                    NoPlace(detail, $"links to one {Name(after, detail.To)} where it linked to many");
                }

                if (was.Options is { } options && detail.Options is { } now && options.Except(now, StringComparer.Ordinal).ToList() is { Count: > 0 } removed)
                {
                    NoPlace(detail, $"no longer has the choice{(removed.Count > 1 ? "s" : "")} {string.Join(", ", removed)}");
                }

                var old = was.Rules.ToDictionary(r => r.Rule, StringComparer.Ordinal);
                foreach (var rule in detail.Rules)
                {
                    var prior = old.GetValueOrDefault(rule.Rule);
                    if (What(rule, prior, old) is { } what)
                    {
                        Tightened(detail, rule, what);
                    }
                }
            }
        }

        var beforeRules = before.Rules.ToDictionary(r => r.Id, StringComparer.Ordinal);
        var toJudge = after.Rules
            .Where(r => r.ExistingData is null)
            .Where(r => beforeRules.TryGetValue(r.Id, out var was) ? was.Statement != r.Statement : r.On is null || beforeThings.ContainsKey(r.On))
            .Select(r => r.Id)
            .ToList();
        return new RequirementsComparison(tightenings, problems, informers, toJudge);
    }

    // How a rule tightened since its earlier form, or null if it didn't.
    private static string? What(DetailRule rule, DetailRule? prior, IReadOnlyDictionary<string, DetailRule> old)
    {
        static string N(decimal? n) => n?.ToString(CultureInfo.InvariantCulture) ?? "";
        switch (rule.Rule)
        {
            case DetailRules.Required when prior is null && !old.ContainsKey(DetailRules.GivenByApp):
                return "is now required";
            case DetailRules.Lines when rule.Lines == "one" && prior?.Lines != "one" && !old.ContainsKey(DetailRules.GivenByApp):
                return "is now one line, where it could run over several";
            case DetailRules.AtMostCharacters when prior is null:
                return $"now has at most {rule.Characters} characters, where it had no limit";
            case DetailRules.AtMostCharacters when rule.Characters < prior?.Characters:
                return $"now has at most {rule.Characters} characters, where it had {prior?.Characters}";
            case DetailRules.Between when prior is null:
                return $"is now between {N(rule.From)} and {N(rule.To)}, where it had no range";
            case DetailRules.Between when rule.From > prior?.From || rule.To < prior?.To:
                return $"is now between {N(rule.From)} and {N(rule.To)}, where it was between {N(prior?.From)} and {N(prior?.To)}";
            case DetailRules.DecimalPlaces when prior is null:
                return $"now keeps up to {rule.Places} decimal places, where it said none";
            case DetailRules.DecimalPlaces when rule.Places < prior?.Places:
                return $"now keeps up to {rule.Places} decimal places, where it kept {prior?.Places}";
            case DetailRules.NoTwoTheSame when prior is null:
                return rule.IgnoringCase == true ? "now has no two the same, ignoring upper and lower case" : "now has no two the same";
            case DetailRules.NoTwoTheSame when rule.IgnoringCase == true && prior?.IgnoringCase != true:
                return "now has no two the same ignoring upper and lower case, where case counted";
            default:
                return null;
        }
    }

    private static Informer InformerFor(RequirementsDetail detail, DetailRule rule, string what)
    {
        var limit = $"{rule.Id}, a rule of {detail.Name} ({detail.Id}), {what}. Data the app already keeps may break it, and the requirements don't say what happens to that data (M4-01.R5).";
        return new Informer(
            rule.Id,
            limit,
            [
                new InformerOption(
                    "keep",
                    "Existing data it refuses is kept as it is.",
                    "Nothing already kept changes, and people can go on saving it as it is; only new data must meet the rule. Data that breaks the rule stays in the app for good."),
                new InformerOption(
                    "fix-at-next-change",
                    "Existing data it refuses is kept, and must be fixed when it is next changed.",
                    "Nothing already kept changes at the upgrade, but the next person to change it must make it meet the rule before it can be saved. Data nobody changes keeps breaking the rule."),
                new InformerOption(
                    "fix-on-upgrade",
                    "Existing data it refuses is fixed during the upgrade: <how, in the users' words>.",
                    "The upgrade changes every item that breaks the rule, as the sentence says, so all data meets it afterwards. Data changes without anyone choosing each change, which may need checking first."),
            ],
            null);
    }

    private static string Kind(RequirementsDetail detail) => detail.Kind switch
    {
        "link" => $"a link to {(detail.Many == true ? "many of " : "")}{detail.To}",
        "one-of" => "one of a list of choices",
        _ => detail.Kind.Replace('-', ' '),
    };

    private static string Name(RequirementsModel model, string? thingId) =>
        model.Things.FirstOrDefault(t => t.Id == thingId)?.Name ?? thingId ?? "";
}
