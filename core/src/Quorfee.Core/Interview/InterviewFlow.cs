// SPDX-FileCopyrightText: 2026 David Billingham (Quorfee)
//
// SPDX-License-Identifier: MPL-2.0

using System.Text.Json;
using System.Text.RegularExpressions;

namespace Quorfee.Core.Interview;

/// <summary>What kind of answer a question takes (contracts/interview).</summary>
public enum AnswerKind
{
    /// <summary>One of the options the question lists, or several.</summary>
    Choice,

    /// <summary>The owner's own words.</summary>
    Text,

    /// <summary>An installed adapter for the question's capability.</summary>
    Adapter,

    /// <summary>An installed workflow pattern for the question's purpose.</summary>
    Workflow,
}

/// <summary>One of a choice's options.</summary>
public sealed record FlowOption(string Id, string Label);

/// <summary>
/// The advice a multiple choice gives when more than one option is chosen: what each extra one adds, a suggested
/// point to propose the others at, and the owner types that get the advice as one short confirmation (M2-01.R4).
/// </summary>
public sealed record AdviseOne(string Adds, string Suggest, IReadOnlyList<string> ShortFor);

/// <summary>A question's answer: its kind, and where its options come from.</summary>
public sealed record FlowAnswer(
    AnswerKind Kind,
    IReadOnlyList<FlowOption> Options,
    bool Multiple,
    string? Capability,
    IReadOnlyList<string> CompatibleWith,
    string? Purpose,
    AdviseOne? AdviseOne);

/// <summary>A condition on earlier answers.</summary>
public abstract record Condition;

/// <summary>The question was answered.</summary>
public sealed record AnsweredCondition(string Question) : Condition;

/// <summary>The choice's answer is, or includes, the option.</summary>
public sealed record ChoseCondition(string Question, string Option) : Condition;

/// <summary>The multiple choice has at least that many options chosen.</summary>
public sealed record ChoseAtLeastCondition(string Question, int Count) : Condition;

/// <summary>Every condition holds.</summary>
public sealed record AllCondition(IReadOnlyList<Condition> Conditions) : Condition;

/// <summary>At least one condition holds.</summary>
public sealed record AnyCondition(IReadOnlyList<Condition> Conditions) : Condition;

/// <summary>The condition doesn't hold.</summary>
public sealed record NotCondition(Condition Condition) : Condition;

/// <summary>What happens when a question is skipped.</summary>
public abstract record Default;

/// <summary>A single choice records this option.</summary>
public sealed record OptionDefault(string Option) : Default;

/// <summary>A multiple choice records these options.</summary>
public sealed record OptionsDefault(IReadOnlyList<string> Options) : Default;

/// <summary>The one installed adapter or workflow pattern with every trait is offered for the owner to confirm.</summary>
public sealed record ProposeDefault(IReadOnlyList<string> Traits) : Default;

/// <summary>Nothing is recorded now: the question is asked again when its answer is first needed.</summary>
public sealed record AskLaterDefault : Default;

/// <summary>A question of a flow.</summary>
public sealed record FlowQuestion(string Id, string Ask, FlowAnswer Answer, IReadOnlyList<string>? For, Condition? When, Default? Default);

/// <summary>
/// An interview flow (contracts/interview, format interview/1): data, never code. <see cref="Read"/> checks a flow
/// against the contract's schema and the rules its README adds, and refuses one that breaks any of them.
/// </summary>
public sealed partial record InterviewFlow(string Id, string Name, string OwnerType, IReadOnlyList<FlowQuestion> Questions)
{
    /// <summary>The format this core reads.</summary>
    public const string Format = "interview/1";

    /// <summary>The setup interview's flow in an installed bundle, relative to the suite repository's root.</summary>
    public const string SetupPath = ".quorfee/contracts/interview/setup.json";

    private const int MaxLine = 500;

    /// <summary>The question that gives the owner type.</summary>
    public FlowQuestion OwnerTypeQuestion => Questions[0];

    /// <summary>Reads a flow. Returns null, with every problem found, when it breaks the contract.</summary>
    public static InterviewFlow? Read(string json, List<string> problems)
    {
        JsonDocument document;
        try
        {
            document = JsonDocument.Parse(json);
        }
        catch (JsonException e)
        {
            problems.Add($"The flow isn't JSON: {e.Message}");
            return null;
        }

        using (document)
        {
            var before = problems.Count;
            var root = document.RootElement;
            if (root.ValueKind != JsonValueKind.Object)
            {
                problems.Add("The flow must be a JSON object.");
                return null;
            }

            var format = ReadString(root, "format", "the flow", problems);
            if (format is not null && format != Format)
            {
                problems.Add($"The flow's format is {format}. This version of Quorfee reads {Format} only.");
                return null;
            }

            var id = ReadId(root, "id", "the flow", problems);
            var name = Line(root, "name", "the flow", problems);
            var ownerType = ReadId(root, "owner-type", "the flow", problems);
            var questions = new List<FlowQuestion>();
            if (!root.TryGetProperty("questions", out var list) || list.ValueKind != JsonValueKind.Array || list.GetArrayLength() == 0)
            {
                problems.Add("The flow needs `questions`: a list of at least one question.");
            }
            else
            {
                var index = 0;
                foreach (var item in list.EnumerateArray())
                {
                    index++;
                    var question = ReadQuestion(item, $"question {index}", problems);
                    if (question is not null)
                    {
                        questions.Add(question);
                    }
                }
            }

            if (problems.Count > before)
            {
                return null;
            }

            var flow = new InterviewFlow(id!, name!, ownerType!, questions);
            problems.AddRange(flow.RuleProblems());
            return problems.Count > before ? null : flow;
        }
    }

    /// <summary>The rules the schema can't express (the contract's README, rules 1 to 5, and the advice's own).</summary>
    public IReadOnlyList<string> RuleProblems()
    {
        var problems = new List<string>();
        var earlier = new Dictionary<string, FlowQuestion>(StringComparer.Ordinal);
        var owner = Questions[0];
        if (owner.Id != OwnerType)
        {
            problems.Add($"The owner-type question, {OwnerType}, must be the first question.");
        }
        else if (owner.Answer.Kind != AnswerKind.Choice || owner.Answer.Multiple || owner.For is not null || owner.When is not null || owner.Default is not null)
        {
            problems.Add($"The owner-type question, {OwnerType}, must be a single choice with no `for`, `when` or `default`.");
        }

        var ownerTypes = owner.Answer.Options.Select(o => o.Id).ToHashSet(StringComparer.Ordinal);
        foreach (var q in Questions)
        {
            if (earlier.ContainsKey(q.Id))
            {
                problems.Add($"Question {q.Id} is listed twice.");
                continue;
            }

            var optionIds = q.Answer.Options.Select(o => o.Id).ToList();
            if (optionIds.Distinct(StringComparer.Ordinal).Count() != optionIds.Count)
            {
                problems.Add($"Question {q.Id} lists an option twice.");
            }

            foreach (var type in q.For ?? [])
            {
                if (!ownerTypes.Contains(type))
                {
                    problems.Add($"Question {q.Id} is for {type}, which isn't an owner type.");
                }
            }

            if (q.When is not null)
            {
                CheckCondition(q.Id, q.When, earlier, problems);
            }

            foreach (var name in q.Answer.CompatibleWith)
            {
                if (!earlier.TryGetValue(name, out var other))
                {
                    problems.Add($"Question {q.Id} is compatible with {name}, which isn't an earlier question.");
                }
                else if (other.Answer.Kind is not (AnswerKind.Adapter or AnswerKind.Choice))
                {
                    problems.Add($"Question {q.Id} is compatible with {name}, which is neither an adapter question nor a choice.");
                }
            }

            switch (q.Default)
            {
                case OptionDefault d when q.Answer.Multiple || !optionIds.Contains(d.Option):
                    problems.Add($"Question {q.Id}'s default must be one of its options, as `option`, for a single choice.");
                    break;
                case OptionsDefault d when !q.Answer.Multiple || !d.Options.All(optionIds.Contains):
                    problems.Add($"Question {q.Id}'s default must be some of its options, as `options`, for a multiple choice.");
                    break;
            }

            if (q.Answer.AdviseOne is { } advice)
            {
                if (q.Answer.Kind != AnswerKind.Choice || !q.Answer.Multiple)
                {
                    problems.Add($"Question {q.Id} gives advice on choosing several, but isn't a multiple choice.");
                }

                foreach (var type in advice.ShortFor.Where(t => !ownerTypes.Contains(t)))
                {
                    problems.Add($"Question {q.Id}'s advice is short for {type}, which isn't an owner type.");
                }
            }

            earlier[q.Id] = q;
        }

        return problems;
    }

    private static void CheckCondition(string id, Condition condition, Dictionary<string, FlowQuestion> earlier, List<string> problems)
    {
        switch (condition)
        {
            case AllCondition all:
                all.Conditions.ToList().ForEach(c => CheckCondition(id, c, earlier, problems));
                return;
            case AnyCondition any:
                any.Conditions.ToList().ForEach(c => CheckCondition(id, c, earlier, problems));
                return;
            case NotCondition not:
                CheckCondition(id, not.Condition, earlier, problems);
                return;
        }

        var name = condition switch
        {
            AnsweredCondition a => a.Question,
            ChoseCondition c => c.Question,
            ChoseAtLeastCondition c => c.Question,
            _ => throw new InvalidOperationException("Unknown condition."),
        };
        if (!earlier.TryGetValue(name, out var other))
        {
            problems.Add($"Question {id} names {name}, which isn't an earlier question.");
            return;
        }

        if (condition is ChoseCondition or ChoseAtLeastCondition && other.Answer.Kind != AnswerKind.Choice)
        {
            problems.Add($"Question {id} looks at the options chosen for {name}, which isn't a choice.");
            return;
        }

        if (condition is ChoseCondition chose && other.Answer.Options.All(o => o.Id != chose.Option))
        {
            problems.Add($"Question {id} names option {chose.Option}, which {name} doesn't offer.");
        }

        if (condition is ChoseAtLeastCondition count && (!other.Answer.Multiple || count.Count > other.Answer.Options.Count))
        {
            problems.Add($"Question {id} counts the options chosen for {name}, which can't have {count.Count} chosen.");
        }
    }

    private static FlowQuestion? ReadQuestion(JsonElement item, string where, List<string> problems)
    {
        if (item.ValueKind != JsonValueKind.Object)
        {
            problems.Add($"The flow's {where} must be an object.");
            return null;
        }

        var before = problems.Count;
        var id = ReadId(item, "id", where, problems);
        where = id is null ? where : $"question {id}";
        var ask = Line(item, "ask", where, problems);
        FlowAnswer? answer = null;
        if (!item.TryGetProperty("answer", out var answerElement) || answerElement.ValueKind != JsonValueKind.Object)
        {
            problems.Add($"The flow's {where} needs an `answer` object.");
        }
        else
        {
            answer = ReadAnswer(answerElement, where, problems);
        }

        IReadOnlyList<string>? forTypes = item.TryGetProperty("for", out var forElement) ? Ids(forElement, $"{where}'s `for`", problems) : null;
        Condition? when = item.TryGetProperty("when", out var whenElement) ? ReadCondition(whenElement, $"{where}'s `when`", problems) : null;
        Default? fallback = item.TryGetProperty("default", out var defaultElement) ? ReadDefault(defaultElement, $"{where}'s `default`", problems) : null;
        if (answer is not null && fallback is not null)
        {
            if (answer.Kind != AnswerKind.Choice && fallback is OptionDefault or OptionsDefault)
            {
                problems.Add($"The flow's {where} can't default to a named adapter or workflow pattern: no technology is a default.");
            }

            if (answer.Kind is AnswerKind.Choice or AnswerKind.Text && fallback is ProposeDefault)
            {
                problems.Add($"The flow's {where} can only propose by traits if its options come from installed adapters or workflow patterns.");
            }
        }

        return problems.Count > before ? null : new FlowQuestion(id!, ask!, answer!, forTypes, when, fallback);
    }

    private static FlowAnswer? ReadAnswer(JsonElement element, string where, List<string> problems)
    {
        var kindText = ReadString(element, "kind", $"{where}'s answer", problems);
        switch (kindText)
        {
            case null:
                return null;
            case "choice":
                {
                    var options = new List<FlowOption>();
                    if (!element.TryGetProperty("options", out var list) || list.ValueKind != JsonValueKind.Array || list.GetArrayLength() < 2)
                    {
                        problems.Add($"The flow's {where} is a choice, so it needs `options`: at least two.");
                    }
                    else
                    {
                        foreach (var option in list.EnumerateArray())
                        {
                            if (option.ValueKind != JsonValueKind.Object)
                            {
                                problems.Add($"The flow's {where} has an option that isn't an object.");
                                continue;
                            }

                            var optionId = ReadId(option, "id", $"{where}'s option", problems);
                            var label = Line(option, "label", $"{where}'s option", problems);
                            if (optionId is not null && label is not null)
                            {
                                options.Add(new(optionId, label));
                            }
                        }
                    }

                    var multiple = false;
                    if (element.TryGetProperty("multiple", out var multipleElement))
                    {
                        if (multipleElement.ValueKind is not (JsonValueKind.True or JsonValueKind.False))
                        {
                            problems.Add($"The flow's {where} has a `multiple` that isn't true or false.");
                        }
                        else
                        {
                            multiple = multipleElement.GetBoolean();
                        }
                    }

                    AdviseOne? advice = null;
                    if (element.TryGetProperty("advise-one", out var adviceElement))
                    {
                        if (adviceElement.ValueKind != JsonValueKind.Object)
                        {
                            problems.Add($"The flow's {where} has an `advise-one` that isn't an object.");
                        }
                        else
                        {
                            var adds = Line(adviceElement, "adds", $"{where}'s advice", problems);
                            var suggest = Line(adviceElement, "suggest", $"{where}'s advice", problems);
                            var shortFor = adviceElement.TryGetProperty("short-for", out var s) ? Ids(s, $"{where}'s advice's `short-for`", problems) : [];
                            if (adds is not null && suggest is not null && shortFor is not null)
                            {
                                advice = new(adds, suggest, shortFor);
                            }
                        }
                    }

                    return new(AnswerKind.Choice, options, multiple, null, [], null, advice);
                }

            case "text":
                return new(AnswerKind.Text, [], false, null, [], null, null);
            case "adapter":
                {
                    var capability = ReadId(element, "capability", $"{where}'s answer", problems);
                    var compatible = element.TryGetProperty("compatible-with", out var c) ? Ids(c, $"{where}'s `compatible-with`", problems) : [];
                    return capability is null || compatible is null ? null : new(AnswerKind.Adapter, [], false, capability, compatible, null, null);
                }

            case "workflow":
                {
                    var purpose = ReadId(element, "purpose", $"{where}'s answer", problems);
                    return purpose is null ? null : new(AnswerKind.Workflow, [], false, null, [], purpose, null);
                }

            default:
                problems.Add($"The flow's {where} has an answer of kind {kindText}, which isn't choice, text, adapter or workflow.");
                return null;
        }
    }

    private static Condition? ReadCondition(JsonElement element, string where, List<string> problems)
    {
        if (element.ValueKind != JsonValueKind.Object || element.EnumerateObject().Count() != 1)
        {
            problems.Add($"The flow's {where} must be an object with exactly one condition.");
            return null;
        }

        var property = element.EnumerateObject().First();
        var value = property.Value;
        switch (property.Name)
        {
            case "answered":
                return value.ValueKind == JsonValueKind.String && IsId(value.GetString()!) ? new AnsweredCondition(value.GetString()!) : Bad();
            case "chose":
                {
                    if (value.ValueKind != JsonValueKind.Object || value.EnumerateObject().Count() != 2)
                    {
                        return Bad();
                    }

                    var question = ReadId(value, "question", where, problems);
                    var option = ReadId(value, "option", where, problems);
                    return question is null || option is null ? null : new ChoseCondition(question, option);
                }

            case "chose-at-least":
                {
                    if (value.ValueKind != JsonValueKind.Object || value.EnumerateObject().Count() != 2)
                    {
                        return Bad();
                    }

                    var question = ReadId(value, "question", where, problems);
                    if (!value.TryGetProperty("count", out var count) || count.ValueKind != JsonValueKind.Number || !count.TryGetInt32(out var n) || n < 1)
                    {
                        return Bad();
                    }

                    return question is null ? null : new ChoseAtLeastCondition(question, n);
                }

            case "all" or "any":
                {
                    if (value.ValueKind != JsonValueKind.Array || value.GetArrayLength() == 0)
                    {
                        return Bad();
                    }

                    var inner = value.EnumerateArray().Select(v => ReadCondition(v, where, problems)).ToList();
                    if (inner.Any(c => c is null))
                    {
                        return null;
                    }

                    return property.Name == "all" ? new AllCondition(inner!) : new AnyCondition(inner!);
                }

            case "not":
                {
                    var inner = ReadCondition(value, where, problems);
                    return inner is null ? null : new NotCondition(inner);
                }

            default:
                problems.Add($"The flow's {where} uses {property.Name}, a condition this version of Quorfee doesn't know, so it can't tell who to ask.");
                return null;
        }

        Condition? Bad()
        {
            problems.Add($"The flow's {where} has a `{property.Name}` condition that isn't written as the contract says.");
            return null;
        }
    }

    private static Default? ReadDefault(JsonElement element, string where, List<string> problems)
    {
        if (element.ValueKind != JsonValueKind.Object || element.EnumerateObject().Count() != 1)
        {
            problems.Add($"The flow's {where} must be an object with exactly one form.");
            return null;
        }

        var property = element.EnumerateObject().First();
        var value = property.Value;
        switch (property.Name)
        {
            case "option":
                if (value.ValueKind == JsonValueKind.String && IsId(value.GetString()!))
                {
                    return new OptionDefault(value.GetString()!);
                }

                break;
            case "options":
                var ids = Ids(value, where, problems);
                return ids is null ? null : new OptionsDefault(ids);
            case "propose":
                if (value.ValueKind == JsonValueKind.Object && value.EnumerateObject().Count() == 1 && value.TryGetProperty("traits", out var traits))
                {
                    var list = Ids(traits, where, problems);
                    return list is null ? null : new ProposeDefault(list);
                }

                break;
            case "ask-later":
                if (value.ValueKind == JsonValueKind.True)
                {
                    return new AskLaterDefault();
                }

                break;
            default:
                problems.Add($"The flow's {where} uses {property.Name}, a default this version of Quorfee doesn't know.");
                return null;
        }

        problems.Add($"The flow's {where} has a `{property.Name}` default that isn't written as the contract says.");
        return null;
    }

    private static string? ReadString(JsonElement element, string name, string where, List<string> problems)
    {
        if (element.TryGetProperty(name, out var value) && value.ValueKind == JsonValueKind.String)
        {
            return value.GetString();
        }

        problems.Add($"The flow's {where} needs `{name}`, as text.");
        return null;
    }

    private static string? ReadId(JsonElement element, string name, string where, List<string> problems)
    {
        var value = ReadString(element, name, where, problems);
        if (value is not null && !IsId(value))
        {
            problems.Add($"The flow's {where} has `{name}` \"{value}\", which isn't an id: lower-case kebab case, at most 64 characters.");
            return null;
        }

        return value;
    }

    private static string? Line(JsonElement element, string name, string where, List<string> problems)
    {
        var value = ReadString(element, name, where, problems);
        if (value is not null && !IsLine(value))
        {
            problems.Add($"The flow's {where} has a `{name}` that isn't one line of plain words, of at most {MaxLine} characters.");
            return null;
        }

        return value;
    }

    private static IReadOnlyList<string>? Ids(JsonElement element, string where, List<string> problems)
    {
        if (element.ValueKind != JsonValueKind.Array || element.GetArrayLength() == 0)
        {
            problems.Add($"The flow's {where} must be a list of at least one id.");
            return null;
        }

        var ids = new List<string>();
        foreach (var item in element.EnumerateArray())
        {
            if (item.ValueKind != JsonValueKind.String || !IsId(item.GetString()!))
            {
                problems.Add($"The flow's {where} holds something that isn't an id.");
                return null;
            }

            ids.Add(item.GetString()!);
        }

        if (ids.Distinct(StringComparer.Ordinal).Count() != ids.Count)
        {
            problems.Add($"The flow's {where} lists an id twice.");
            return null;
        }

        return ids;
    }

    internal static bool IsId(string value) => value.Length <= 64 && IdPattern().IsMatch(value);

    private static bool IsLine(string value) =>
        value.Length is > 0 and <= MaxLine && !value.Any(char.IsControl) && value.Any(c => !char.IsWhiteSpace(c));

    [GeneratedRegex("^[a-z](?:[a-z0-9]|-(?=[a-z0-9]))*\\z", RegexOptions.CultureInvariant)]
    private static partial Regex IdPattern();
}
