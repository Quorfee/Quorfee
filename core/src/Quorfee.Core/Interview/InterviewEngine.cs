// SPDX-FileCopyrightText: 2026 David Billingham (Quorfee)
//
// SPDX-License-Identifier: MPL-2.0

namespace Quorfee.Core.Interview;

/// <summary>A question put to the owner.</summary>
/// <param name="QuestionId">The question's id in the flow, or the id of the question the advice follows.</param>
/// <param name="Ask">The question, in plain words.</param>
/// <param name="Kind">Choice (pick from <paramref name="Options"/>) or text (the owner's own words).</param>
/// <param name="Options">For a choice: the options, in order.</param>
/// <param name="Multiple">For a choice: whether several may be chosen.</param>
/// <param name="SkipMeans">What skipping does, in plain words. Null when it can't be skipped.</param>
public sealed record Prompt(string QuestionId, string Ask, AnswerKind Kind, IReadOnlyList<FlowOption> Options, bool Multiple, string? SkipMeans)
{
    /// <summary>Whether the owner may skip it.</summary>
    public bool CanSkip => SkipMeans is not null;
}

/// <summary>The owner's reply: skipped, the ids of the options chosen, or their own words.</summary>
public sealed record Reply(bool Skipped, IReadOnlyList<string> Chosen, string? Text)
{
    /// <summary>The owner skipped the question.</summary>
    public static readonly Reply Skip = new(true, [], null);

    /// <summary>The owner chose these options.</summary>
    public static Reply Choose(params string[] ids) => new(false, ids, null);

    /// <summary>The owner answered in their own words.</summary>
    public static Reply Say(string text) => new(false, [], text);
}

/// <summary>Whoever puts the questions to the owner: the terminal, or a test's script.</summary>
public interface IInterviewAsker
{
    /// <summary>Puts a question, and gives back a reply that fits it.</summary>
    /// <exception cref="InterviewStoppedException">The owner stopped the interview.</exception>
    Reply Ask(Prompt prompt);

    /// <summary>Tells the owner something: advice, or why a question is left to ask later.</summary>
    void Tell(string message);
}

/// <summary>The owner stopped the interview before the end. Nothing is recorded.</summary>
public sealed class InterviewStoppedException(string message) : Exception(message);

/// <summary>An answer that was given or confirmed.</summary>
/// <param name="QuestionId">The question's id.</param>
/// <param name="Kind">The question's kind of answer.</param>
/// <param name="Values">The option ids, the adapter's or pattern's id, or the owner's words.</param>
/// <param name="Capability">For an adapter answer: the capability it binds.</param>
public sealed record RecordedAnswer(string QuestionId, AnswerKind Kind, IReadOnlyList<string> Values, string? Capability);

/// <summary>An option the owner wants later, not at first, with the point at which to propose it (M2-01.R4).</summary>
/// <param name="ProposeAt">The owner's words for when to propose it, or null to ask later.</param>
public sealed record PlannedOption(string QuestionId, string Option, string? ProposeAt);

/// <summary>What an interview captured.</summary>
public sealed record InterviewRecord(
    string FlowId,
    string OwnerType,
    IReadOnlyList<RecordedAnswer> Answers,
    IReadOnlyList<PlannedOption> Planned,
    IReadOnlyList<string> AskLater,
    IReadOnlyList<string> Notices)
{
    /// <summary>The adapter chosen for each capability: the profile's capability bindings (M2-01.R3).</summary>
    public IReadOnlyDictionary<string, string> Adapters =>
        Answers.Where(a => a.Kind == AnswerKind.Adapter).ToDictionary(a => a.Capability!, a => a.Values[0], StringComparer.Ordinal);

    /// <summary>The questions that were asked, in order. The owner type is first.</summary>
    public IReadOnlyList<string> Asked { get; init; } = [];
}

/// <summary>
/// Runs an interview flow (M2-01.R1): asks its questions in order, passes over those that aren't for the owner or
/// whose condition doesn't hold, applies defaults to skipped ones, and offers technology only from the installed
/// adapters (M2-01.R3). It holds no question of its own, and names no technology.
/// </summary>
public sealed class InterviewEngine(IAdapterCatalogue adapters, IWorkflowCatalogue workflows)
{
    /// <summary>The option id for "all of them" when the owner chooses what to start with. No flow id can be it.</summary>
    public const string AllOfThem = "(all)";

    private const string AskLaterMeans = "I'll ask again when the answer is needed.";

    /// <summary>Runs the flow with the owner, and gives back what was captured.</summary>
    /// <param name="flow">The flow.</param>
    /// <param name="asker">Whoever puts the questions to the owner.</param>
    /// <param name="bound">
    /// The adapters the suite already binds, by capability, such as the repository adapter <c>quorfee init</c>
    /// provisioned with. A question for one of their capabilities isn't asked, and isn't reported as having nothing
    /// installed: its binding stands, and later questions that must be compatible with it are filtered by it.
    /// </param>
    /// <exception cref="InterviewStoppedException">The owner stopped the interview.</exception>
    public InterviewRecord Run(InterviewFlow flow, IInterviewAsker asker, IReadOnlyDictionary<string, string>? bound = null)
    {
        var run = new RunState(flow, asker);
        foreach (var question in flow.Questions)
        {
            if (run.OwnerType is { } type && question.For is not null && !question.For.Contains(type))
            {
                continue;
            }

            if (question.When is not null && !Holds(question.When, run))
            {
                continue;
            }

            // Already bound: changing it is a Change, so it isn't asked again (the profile contract's rule 5).
            if (question.Answer is { Kind: AnswerKind.Adapter, Capability: { } capability } && bound is not null && bound.TryGetValue(capability, out var keep))
            {
                run.AllChosen[question.Id] = [keep];
                continue;
            }

            run.Asked.Add(question.Id);
            switch (question.Answer.Kind)
            {
                case AnswerKind.Choice:
                    AskChoice(question, run);
                    break;
                case AnswerKind.Text:
                    AskText(question, run);
                    break;
                default:
                    AskInstalled(question, run);
                    break;
            }
        }

        return new InterviewRecord(flow.Id, run.OwnerType!, run.Answers, run.Planned, run.AskLater, run.Notices) { Asked = run.Asked };
    }

    private static void AskChoice(FlowQuestion question, RunState run)
    {
        var answer = question.Answer;
        var skipMeans = question.Default switch
        {
            OptionDefault d => $"I'll take \"{Label(answer, d.Option)}\".",
            OptionsDefault d => $"I'll take {string.Join(", ", d.Options.Select(o => $"\"{Label(answer, o)}\""))}.",
            AskLaterDefault => AskLaterMeans,
            _ => null,
        };
        var reply = Checked(run.Asker.Ask(new Prompt(question.Id, question.Ask, AnswerKind.Choice, answer.Options, answer.Multiple, skipMeans)), answer.Options, answer.Multiple, skipMeans);
        IReadOnlyList<string> chosen;
        if (reply.Skipped)
        {
            switch (question.Default)
            {
                case OptionDefault d:
                    chosen = [d.Option];
                    break;
                case OptionsDefault d:
                    chosen = d.Options;
                    break;
                default:
                    run.AskLater.Add(question.Id);
                    return;
            }
        }
        else
        {
            // Kept in the flow's order, whatever order they were given in.
            chosen = answer.Options.Select(o => o.Id).Where(reply.Chosen.Contains).ToList();
        }

        if (question.Id == run.Flow.OwnerType)
        {
            run.OwnerType = chosen[0];
            run.Answers.Add(new(question.Id, AnswerKind.Choice, chosen, null));
            return;
        }

        run.AllChosen[question.Id] = chosen;
        var active = answer.AdviseOne is { } advice && chosen.Count > 1 ? AdviseStartingWithOne(question, advice, chosen, run) : chosen;
        run.Answers.Add(new(question.Id, AnswerKind.Choice, active, null));
    }

    // M2-01.R4: says what each extra option adds and recommends starting with one, never picking it. Whatever the
    // owner chooses stands. The others are recorded as planned, each with the point at which to propose it.
    private static IReadOnlyList<string> AdviseStartingWithOne(FlowQuestion question, AdviseOne advice, IReadOnlyList<string> chosen, RunState run)
    {
        var labels = chosen.Select(o => Label(question.Answer, o)).ToList();
        run.Asker.Tell(
            $"You chose {chosen.Count}: {Join(labels)}. Each one beyond the first adds {advice.Adds}. " +
            "I recommend starting with one and adding the others later, but it's your choice, and whatever you choose stands.");
        var shortForm = advice.ShortFor.Contains(run.OwnerType!);
        FlowOption[] options = [new(AllOfThem, $"All {chosen.Count} from the start"), .. chosen.Select((o, i) => new FlowOption(o, $"Start with {labels[i]}"))];
        var ask = shortForm
            ? "Start with all of them, or with one? I'll ask when to propose the others later on."
            : "Which do you want to start with?";
        var reply = Checked(run.Asker.Ask(new Prompt(question.Id, ask, AnswerKind.Choice, options, false, null)), options, false, null);
        var first = reply.Chosen[0];
        if (first == AllOfThem)
        {
            return chosen;
        }

        foreach (var later in chosen.Where(o => o != first))
        {
            string? proposeAt = null;
            if (!shortForm)
            {
                var when = $"When should I propose {Label(question.Answer, later)}? For example, {advice.Suggest}.";
                var answer = Checked(run.Asker.Ask(new Prompt(question.Id, when, AnswerKind.Text, [], false, AskLaterMeans)), [], false, AskLaterMeans);
                proposeAt = answer.Skipped ? null : answer.Text;
            }

            run.Planned.Add(new(question.Id, later, proposeAt));
        }

        return [first];
    }

    private static void AskText(FlowQuestion question, RunState run)
    {
        var skipMeans = question.Default is AskLaterDefault ? AskLaterMeans : null;
        var reply = Checked(run.Asker.Ask(new Prompt(question.Id, question.Ask, AnswerKind.Text, [], false, skipMeans)), [], false, skipMeans);
        if (reply.Skipped)
        {
            run.AskLater.Add(question.Id);
            return;
        }

        run.Answers.Add(new(question.Id, AnswerKind.Text, [reply.Text!], null));
    }

    private void AskInstalled(FlowQuestion question, RunState run)
    {
        var answer = question.Answer;
        var isAdapter = answer.Kind == AnswerKind.Adapter;
        var what = isAdapter ? $"adapter for {answer.Capability}" : $"workflow pattern for {answer.Purpose}";
        var any = isAdapter ? adapters.Installed(answer.Capability!) : [];
        List<(string Id, string Name, IReadOnlySet<string> Traits)> installed = isAdapter
            ? any.Where(a => WorksWithEarlierAnswers(a, answer, run)).Select(a => (a.Id, a.Name, a.Traits)).ToList()
            : workflows.Installed(answer.Purpose!).Select(w => (w.Id, w.Name, w.Traits)).ToList();
        if (installed.Count == 0)
        {
            // Never quietly: the owner is told, and nothing is chosen for them. The earlier answers are named as the
            // reason only when some are installed but none works with them.
            var message = any.Count > 0
                ? $"\"{question.Ask}\" {(any.Count == 1 ? "The installed adapter" : $"None of the {any.Count} installed adapters")} for {answer.Capability} {(any.Count == 1 ? "doesn't work" : "works")} with your earlier answers, so I've left it to ask later. Installing one that does lets you answer it."
                : $"\"{question.Ask}\" No {what} is installed, so I've left it to ask later. Installing one lets you answer it.";
            run.Asker.Tell(message);
            run.Notices.Add(message);
            run.AskLater.Add(question.Id);
            return;
        }

        var options = installed.Select(i => new FlowOption(i.Id, i.Name)).ToList();
        var skipMeans = question.Default switch
        {
            ProposeDefault p => $"I'll propose the installed one that is {Join(p.Traits.ToList())}, for you to confirm.",
            AskLaterDefault => AskLaterMeans,
            _ => null,
        };
        var reply = Checked(run.Asker.Ask(new Prompt(question.Id, question.Ask, AnswerKind.Choice, options, false, skipMeans)), options, false, skipMeans);
        var choice = reply.Skipped ? null : reply.Chosen[0];
        if (reply.Skipped && question.Default is ProposeDefault propose)
        {
            var matches = installed.Where(i => propose.Traits.All(i.Traits.Contains)).ToList();
            if (matches.Count == 1)
            {
                FlowOption[] yesNo = [new("yes", $"Yes, use {matches[0].Name}"), new("no", "No, ask me later")];
                var confirm = Checked(run.Asker.Ask(new Prompt(question.Id, $"I propose {matches[0].Name}. Shall I use it?", AnswerKind.Choice, yesNo, false, null)), yesNo, false, null);
                choice = confirm.Chosen[0] == "yes" ? matches[0].Id : null;
            }
            else
            {
                var message = matches.Count == 0
                    ? $"\"{question.Ask}\" No installed {what} is {Join(propose.Traits.ToList())}, so I haven't chosen one for you. I've left it to ask later."
                    : $"\"{question.Ask}\" {matches.Count} installed choices are {Join(propose.Traits.ToList())}: {Join(matches.Select(m => m.Name).ToList())}. I won't choose between them for you, so I've left it to ask later.";
                run.Asker.Tell(message);
                run.Notices.Add(message);
            }
        }

        if (choice is null)
        {
            run.AskLater.Add(question.Id);
            return;
        }

        run.AllChosen[question.Id] = [choice];
        run.Answers.Add(new(question.Id, answer.Kind, [choice], answer.Capability));
    }

    // An adapter is offered only if it works with every answer given to the questions it must be compatible with.
    // A question that was passed over, or left to ask later, is passed over here too.
    private static bool WorksWithEarlierAnswers(AdapterOption adapter, FlowAnswer answer, RunState run) =>
        adapter.WorksWith is null ||
        answer.CompatibleWith.All(q => !run.AllChosen.TryGetValue(q, out var given) || given.All(adapter.WorksWith.Contains));

    private static bool Holds(Condition condition, RunState run) => condition switch
    {
        AnsweredCondition a => run.Answers.Any(x => x.QuestionId == a.Question),
        ChoseCondition c => Chosen(run, c.Question).Contains(c.Option),
        ChoseAtLeastCondition c => Chosen(run, c.Question).Count >= c.Count,
        AllCondition all => all.Conditions.All(x => Holds(x, run)),
        AnyCondition any => any.Conditions.Any(x => Holds(x, run)),
        NotCondition not => !Holds(not.Condition, run),
        _ => throw new InvalidOperationException("Unknown condition."),
    };

    // What the owner chose for a question, including options planned for later.
    private static IReadOnlyList<string> Chosen(RunState run, string question) =>
        question == run.Flow.OwnerType && run.OwnerType is not null ? [run.OwnerType]
        : run.AllChosen.TryGetValue(question, out var chosen) ? chosen : [];

    private static Reply Checked(Reply reply, IReadOnlyList<FlowOption> options, bool multiple, string? skipMeans)
    {
        var fits = reply.Skipped
            ? skipMeans is not null
            : options.Count == 0
                ? !string.IsNullOrWhiteSpace(reply.Text) && !reply.Text.Any(char.IsControl)
                : reply.Chosen.Count >= 1 && (multiple || reply.Chosen.Count == 1) &&
                  reply.Chosen.Distinct(StringComparer.Ordinal).Count() == reply.Chosen.Count &&
                  reply.Chosen.All(c => options.Any(o => o.Id == c));
        return fits ? reply : throw new InvalidOperationException("The reply doesn't fit the question it answers.");
    }

    private static string Label(FlowAnswer answer, string option) => answer.Options.FirstOrDefault(o => o.Id == option)?.Label ?? option;

    private static string Join(IReadOnlyList<string> items) => items.Count switch
    {
        0 => "",
        1 => items[0],
        _ => string.Join(", ", items.Take(items.Count - 1)) + " and " + items[^1],
    };

    private sealed class RunState(InterviewFlow flow, IInterviewAsker asker)
    {
        public InterviewFlow Flow { get; } = flow;

        public IInterviewAsker Asker { get; } = asker;

        public string? OwnerType { get; set; }

        public List<string> Asked { get; } = [];

        public List<RecordedAnswer> Answers { get; } = [];

        public Dictionary<string, IReadOnlyList<string>> AllChosen { get; } = new(StringComparer.Ordinal);

        public List<PlannedOption> Planned { get; } = [];

        public List<string> AskLater { get; } = [];

        public List<string> Notices { get; } = [];
    }
}
