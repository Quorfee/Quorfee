// SPDX-FileCopyrightText: 2026 David Billingham (Quorfee)
//
// SPDX-License-Identifier: MPL-2.0

using Quorfee.Core.Interview;

namespace Quorfee.Core.Tests.Interview;

/// <summary>Answers the interview from a script, and keeps what it was asked and told.</summary>
internal sealed class ScriptedAsker(params (string Question, Reply Reply)[] script) : IInterviewAsker
{
    private readonly Queue<(string Question, Reply Reply)> script = new(script);

    public List<Prompt> Asked { get; } = [];

    public List<string> Told { get; } = [];

    public Reply Ask(Prompt prompt)
    {
        Asked.Add(prompt);
        if (script.Count == 0)
        {
            throw new InterviewStoppedException("The script ran out.");
        }

        var (question, reply) = script.Dequeue();
        Assert.Equal(question, prompt.QuestionId);
        return reply;
    }

    public void Tell(string message) => Told.Add(message);

    public void AssertFinished() => Assert.Empty(script);
}

/// <summary>A catalogue for tests: adapters and workflow patterns with made-up ids, standing for anything installed.</summary>
internal sealed class TestCatalogue(params AdapterOption[] adapters) : IAdapterCatalogue, IWorkflowCatalogue
{
    public List<WorkflowOption> Patterns { get; } = [];

    public IReadOnlyList<AdapterOption> Installed(string capability) => adapters.Where(a => a.Capability == capability).ToList();

    IReadOnlyList<WorkflowOption> IWorkflowCatalogue.Installed(string purpose) => Patterns.Where(p => p.Purpose == purpose).ToList();

    public static AdapterOption Adapter(string id, string capability, string[]? traits = null, string[]? worksWith = null) =>
        new(id, $"Adapter {id}", capability, (traits ?? []).ToHashSet(), worksWith?.ToHashSet());
}

/// <summary>The interview engine (M2-01.R1, R2, R3, R4), run over Quorfee's default setup flow.</summary>
public sealed class InterviewEngineTests
{
    private static readonly string Setup = Path.Combine(AppContext.BaseDirectory, "Contract", "interview", "setup.json");

    internal static InterviewFlow SetupFlow()
    {
        var problems = new List<string>();
        var flow = InterviewFlow.Read(File.ReadAllText(Setup), problems);
        Assert.Empty(problems);
        return flow!;
    }

    // Two sets of adapters, standing for two different technology choices. Neither is a default.
    private static TestCatalogue Catalogue(string set) => new(
        TestCatalogue.Adapter($"{set}/repository", "repository", ["free", "runs-locally"]),
        TestCatalogue.Adapter($"{set}/hosting", "hosting"),
        TestCatalogue.Adapter($"{set}/storage", "storage", worksWith: [$"{set}/hosting"]),
        TestCatalogue.Adapter($"{set}/identity", "identity"),
        TestCatalogue.Adapter($"{set}/framework", "framework", worksWith: ["web", "desktop", "mobile"]))
    {
        Patterns =
        {
            new($"{set}-iterative", "Iterative", "project-method", new HashSet<string>()),
            new($"{set}-service-management", "Service management", "change-method", new HashSet<string>()),
        },
    };

    private static ScriptedAsker Example1(string set) => new(
        ("owner-type", Reply.Choose("individual")),
        ("app-repository", Reply.Choose($"{set}/repository")),
        ("form-factors", Reply.Choose("web", "desktop", "mobile")),
        ("form-factors", Reply.Choose(InterviewEngine.AllOfThem)),
        ("data-location", Reply.Choose($"{set}/hosting")),
        ("data-format", Reply.Choose($"{set}/storage")),
        ("authentication", Reply.Choose($"{set}/identity")),
        ("framework", Reply.Choose($"{set}/framework")),
        ("look-and-feel", Reply.Say("Frosted glass, rounded corners, teal on dark, sans typeface.")),
        ("project-method", Reply.Choose($"{set}-iterative")),
        ("change-method", Reply.Choose($"{set}-service-management")));

    [Fact]
    public void Example_1_is_asked_in_its_order_and_its_technology_answers_become_adapters()
    {
        var asker = Example1("first");
        var record = new InterviewEngine(Catalogue("first"), Catalogue("first")).Run(SetupFlow(), asker);

        asker.AssertFinished();
        Assert.Equal(
            ["owner-type", "app-repository", "form-factors", "data-location", "data-format", "authentication", "framework", "look-and-feel", "project-method", "change-method"],
            record.Asked);
        Assert.Equal("individual", record.OwnerType);
        Assert.Equal(
            new Dictionary<string, string>
            {
                ["repository"] = "first/repository",
                ["hosting"] = "first/hosting",
                ["storage"] = "first/storage",
                ["identity"] = "first/identity",
                ["framework"] = "first/framework",
            },
            record.Adapters);
        Assert.Equal(["web", "desktop", "mobile"], record.Answers.Single(a => a.QuestionId == "form-factors").Values);
        Assert.Empty(record.Planned);
        Assert.Empty(record.AskLater);
    }

    [Fact]
    public void A_different_technology_choice_gives_different_adapters_through_the_same_flow()
    {
        var first = new InterviewEngine(Catalogue("first"), Catalogue("first")).Run(SetupFlow(), Example1("first"));
        var asker = Example1("second");
        var second = new InterviewEngine(Catalogue("second"), Catalogue("second")).Run(SetupFlow(), asker);

        asker.AssertFinished();
        Assert.Equal(first.Asked, second.Asked);
        Assert.Equal(first.Adapters.Keys, second.Adapters.Keys);
        Assert.All(second.Adapters.Values, id => Assert.StartsWith("second/", id, StringComparison.Ordinal));
    }

    [Fact]
    public void Technology_options_come_only_from_the_installed_adapters()
    {
        var installed = Catalogue("first");
        var asker = Example1("first");
        new InterviewEngine(installed, installed).Run(SetupFlow(), asker);

        foreach (var prompt in asker.Asked.Where(p => p.QuestionId is "app-repository" or "data-location" or "data-format" or "authentication" or "framework"))
        {
            Assert.All(prompt.Options, o => Assert.StartsWith("first/", o.Id, StringComparison.Ordinal));
        }
    }

    [Fact]
    public void An_individual_is_never_asked_a_corporate_only_question()
    {
        var record = new InterviewEngine(Catalogue("first"), Catalogue("first")).Run(SetupFlow(), Example1("first"));

        Assert.DoesNotContain("directory", record.Asked);
        Assert.DoesNotContain("brand", record.Asked);
        Assert.DoesNotContain("operating-rules", record.Asked);
        Assert.DoesNotContain("process-modelling", record.Asked);
    }

    [Fact]
    public void An_organisation_is_asked_every_question_and_can_skip_all_but_the_first()
    {
        var flow = SetupFlow();
        var asker = new ScriptedAsker([("owner-type", Reply.Choose("organisation")), .. flow.Questions.Skip(1).Where(q => q.Answer.Kind is AnswerKind.Choice or AnswerKind.Text).Select(q => (q.Id, Reply.Skip))]);

        var record = new InterviewEngine(NothingInstalled.Instance, NothingInstalled.Instance).Run(flow, asker);

        asker.AssertFinished();
        Assert.Equal(flow.Questions.Select(q => q.Id), record.Asked);
        Assert.Equal("organisation", record.OwnerType);
        Assert.Empty(record.Adapters);
    }

    [Fact]
    public void With_nothing_installed_technology_questions_are_left_to_ask_later_and_the_owner_is_told()
    {
        var asker = new ScriptedAsker(
            ("owner-type", Reply.Choose("individual")),
            ("form-factors", Reply.Choose("web")),
            ("look-and-feel", Reply.Skip));

        var record = new InterviewEngine(NothingInstalled.Instance, NothingInstalled.Instance).Run(SetupFlow(), asker);

        asker.AssertFinished();
        Assert.Empty(record.Adapters);
        Assert.Equal(["app-repository", "data-location", "data-format", "authentication", "framework", "look-and-feel", "project-method", "change-method"], record.AskLater);
        Assert.Equal(7, record.Notices.Count);
        Assert.All(record.Notices, n => Assert.Contains("is installed", n, StringComparison.Ordinal));
        Assert.Equal(record.Notices, asker.Told);
    }

    [Fact]
    public void A_skipped_technology_question_proposes_the_one_free_local_adapter_for_the_owner_to_confirm()
    {
        var installed = new TestCatalogue(
            TestCatalogue.Adapter("a/paid", "repository"),
            TestCatalogue.Adapter("a/free-local", "repository", ["free", "runs-locally"]));
        var asker = new ScriptedAsker(
            ("owner-type", Reply.Choose("individual")),
            ("app-repository", Reply.Skip),
            ("app-repository", Reply.Choose("yes")),
            ("form-factors", Reply.Skip),
            ("look-and-feel", Reply.Skip));

        var record = new InterviewEngine(installed, NothingInstalled.Instance).Run(SetupFlow(), asker);

        Assert.Equal("a/free-local", record.Adapters["repository"]);
        Assert.Contains("a/free-local", asker.Asked[2].Ask, StringComparison.Ordinal);
    }

    [Fact]
    public void A_proposal_is_never_made_between_several_matches_or_none()
    {
        foreach (var installed in new[]
        {
            new TestCatalogue(TestCatalogue.Adapter("a/one", "repository", ["free", "runs-locally"]), TestCatalogue.Adapter("a/two", "repository", ["free", "runs-locally"])),
            new TestCatalogue(TestCatalogue.Adapter("a/paid", "repository")),
        })
        {
            var asker = new ScriptedAsker(
                ("owner-type", Reply.Choose("individual")),
                ("app-repository", Reply.Skip),
                ("form-factors", Reply.Skip),
                ("look-and-feel", Reply.Skip));

            var record = new InterviewEngine(installed, NothingInstalled.Instance).Run(SetupFlow(), asker);

            asker.AssertFinished();
            Assert.False(record.Adapters.ContainsKey("repository"));
            Assert.Contains("app-repository", record.AskLater);
            Assert.Contains(asker.Told, t => t.Contains("haven't chosen one", StringComparison.Ordinal) || t.Contains("won't choose", StringComparison.Ordinal));
        }
    }

    [Fact]
    public void Options_adapt_to_earlier_answers()
    {
        var installed = new TestCatalogue(
            TestCatalogue.Adapter("a/hosting", "hosting"),
            TestCatalogue.Adapter("b/hosting", "hosting"),
            TestCatalogue.Adapter("a/storage", "storage", worksWith: ["a/hosting"]),
            TestCatalogue.Adapter("b/storage", "storage", worksWith: ["b/hosting"]),
            TestCatalogue.Adapter("any/storage", "storage"),
            TestCatalogue.Adapter("web-only", "framework", worksWith: ["web"]),
            TestCatalogue.Adapter("everywhere", "framework", worksWith: ["web", "mobile"]));
        var asker = new ScriptedAsker(
            ("owner-type", Reply.Choose("individual")),
            ("form-factors", Reply.Choose("web", "mobile")),
            ("form-factors", Reply.Choose(InterviewEngine.AllOfThem)),
            ("data-location", Reply.Choose("b/hosting")),
            ("data-format", Reply.Choose("b/storage")),
            ("framework", Reply.Choose("everywhere")),
            ("look-and-feel", Reply.Skip));

        new InterviewEngine(installed, NothingInstalled.Instance).Run(SetupFlow(), asker);

        asker.AssertFinished();
        Assert.Equal(["b/storage", "any/storage"], asker.Asked.Single(p => p.QuestionId == "data-format").Options.Select(o => o.Id));
        Assert.Equal(["everywhere"], asker.Asked.Single(p => p.QuestionId == "framework").Options.Select(o => o.Id));
    }

    // M2-01.T4: a capability the suite already binds is neither asked nor reported as having nothing installed, and
    // later questions that must be compatible with it are filtered by it.
    [Fact]
    public void A_bound_capability_is_not_asked_and_filters_later_questions()
    {
        var installed = new TestCatalogue(
            TestCatalogue.Adapter("a/hosting", "hosting"),
            TestCatalogue.Adapter("b/hosting", "hosting"),
            TestCatalogue.Adapter("a/storage", "storage", worksWith: ["a/hosting"]),
            TestCatalogue.Adapter("b/storage", "storage", worksWith: ["b/hosting"]));
        var asker = new ScriptedAsker(
            ("owner-type", Reply.Choose("individual")),
            ("form-factors", Reply.Choose("web")),
            ("data-format", Reply.Choose("b/storage")),
            ("look-and-feel", Reply.Skip));

        var record = new InterviewEngine(installed, NothingInstalled.Instance).Run(
            SetupFlow(), asker, new Dictionary<string, string> { ["repository"] = "example/local", ["hosting"] = "b/hosting" });

        asker.AssertFinished();
        Assert.DoesNotContain("app-repository", record.Asked);
        Assert.DoesNotContain("data-location", record.Asked);
        Assert.DoesNotContain("app-repository", record.AskLater);
        Assert.DoesNotContain(record.Notices, n => n.Contains("Where should I keep your apps?", StringComparison.Ordinal));
        Assert.Equal(["b/storage"], asker.Asked.Single(p => p.QuestionId == "data-format").Options.Select(o => o.Id));
    }

    // M2-01.T4: the earlier answers are named as the reason only when an adapter is installed but none works with them.
    [Fact]
    public void The_notice_names_earlier_answers_only_when_they_are_the_reason()
    {
        var none = new ScriptedAsker(("owner-type", Reply.Choose("individual")), ("form-factors", Reply.Choose("web")), ("look-and-feel", Reply.Skip));
        new InterviewEngine(NothingInstalled.Instance, NothingInstalled.Instance).Run(SetupFlow(), none);
        var format = none.Told.Single(t => t.Contains("storage", StringComparison.Ordinal));
        Assert.Contains("No adapter for storage is installed, so", format, StringComparison.Ordinal);
        Assert.DoesNotContain("earlier answers", format, StringComparison.Ordinal);

        foreach (var (installed, expected) in new[]
        {
            (new TestCatalogue(TestCatalogue.Adapter("a/storage", "storage", worksWith: ["a/hosting"])), "The installed adapter for storage doesn't work with your earlier answers"),
            (new TestCatalogue(TestCatalogue.Adapter("a/storage", "storage", worksWith: ["a/hosting"]), TestCatalogue.Adapter("c/storage", "storage", worksWith: ["c/hosting"])), "None of the 2 installed adapters for storage works with your earlier answers"),
        })
        {
            var asker = new ScriptedAsker(("owner-type", Reply.Choose("individual")), ("form-factors", Reply.Choose("web")), ("look-and-feel", Reply.Skip));
            new InterviewEngine(installed, NothingInstalled.Instance).Run(SetupFlow(), asker, new Dictionary<string, string> { ["hosting"] = "b/hosting" });
            Assert.Contains(asker.Told, t => t.Contains(expected, StringComparison.Ordinal));
        }
    }

    [Fact]
    public void Choosing_several_form_factors_advises_starting_with_one_without_picking_it()
    {
        var asker = new ScriptedAsker(
            ("owner-type", Reply.Choose("organisation")),
            ("form-factors", Reply.Choose("web", "desktop", "mobile")),
            ("form-factors", Reply.Choose(InterviewEngine.AllOfThem)));

        var record = Run(asker);

        var advice = Assert.Single(asker.Told, t => t.StartsWith("You chose 3", StringComparison.Ordinal));
        Assert.Contains("building, testing, signing, releasing and supporting", advice, StringComparison.Ordinal);
        Assert.Contains("recommend starting with one", advice, StringComparison.Ordinal);
        var which = asker.Asked.Last(p => p.QuestionId == "form-factors");
        Assert.False(which.CanSkip);
        Assert.Equal([InterviewEngine.AllOfThem, "web", "desktop", "mobile"], which.Options.Select(o => o.Id));
        Assert.Equal(["web", "desktop", "mobile"], record.Answers.Single(a => a.QuestionId == "form-factors").Values);
        Assert.Empty(record.Planned);
    }

    [Fact]
    public void Starting_with_one_records_the_others_as_planned_with_the_owners_maturity_points()
    {
        var asker = new ScriptedAsker(
            ("owner-type", Reply.Choose("organisation")),
            ("form-factors", Reply.Choose("web", "desktop", "mobile")),
            ("form-factors", Reply.Choose("desktop")),
            ("form-factors", Reply.Say("Once a hundred people use it")),
            ("form-factors", Reply.Skip));

        var record = Run(asker);

        Assert.Equal(["desktop"], record.Answers.Single(a => a.QuestionId == "form-factors").Values);
        Assert.Equal([new PlannedOption("form-factors", "web", "Once a hundred people use it"), new PlannedOption("form-factors", "mobile", null)], record.Planned);
        var when = asker.Asked.Where(p => p.Kind == AnswerKind.Text && p.QuestionId == "form-factors").ToList();
        Assert.Equal(2, when.Count);
        Assert.All(when, p => Assert.Contains("after the first release", p.Ask, StringComparison.Ordinal));
        Assert.All(when, p => Assert.True(p.CanSkip));
    }

    [Fact]
    public void An_individual_gets_the_advice_as_one_confirmation_and_no_other_question()
    {
        var asker = new ScriptedAsker(
            ("owner-type", Reply.Choose("individual")),
            ("form-factors", Reply.Choose("web", "desktop", "mobile")),
            ("form-factors", Reply.Choose("web")));

        var record = Run(asker);

        Assert.Equal(2, asker.Asked.Count(p => p.QuestionId == "form-factors"));
        Assert.Single(asker.Told, t => t.StartsWith("You chose 3", StringComparison.Ordinal));
        Assert.Equal(["web"], record.Answers.Single(a => a.QuestionId == "form-factors").Values);
        Assert.Equal([new PlannedOption("form-factors", "desktop", null), new PlannedOption("form-factors", "mobile", null)], record.Planned);
    }

    [Fact]
    public void One_form_factor_gets_no_advice()
    {
        var asker = new ScriptedAsker(("owner-type", Reply.Choose("individual")), ("form-factors", Reply.Choose("mobile")));

        var record = Run(asker);

        Assert.DoesNotContain(asker.Told, t => t.StartsWith("You chose", StringComparison.Ordinal));
        Assert.Equal(["mobile"], record.Answers.Single(a => a.QuestionId == "form-factors").Values);
    }

    [Fact]
    public void Stopping_part_way_stops_the_interview()
    {
        var asker = new ScriptedAsker(("owner-type", Reply.Choose("individual")));

        Assert.Throws<InterviewStoppedException>(() => new InterviewEngine(NothingInstalled.Instance, NothingInstalled.Instance).Run(SetupFlow(), asker));
    }

    [Fact]
    public void A_reply_that_doesnt_fit_its_question_is_refused()
    {
        foreach (var reply in new[] { Reply.Skip, Reply.Choose("creative"), Reply.Choose("organisation", "individual"), Reply.Say("individual") })
        {
            var asker = new ScriptedAsker(("owner-type", reply));
            Assert.Throws<InvalidOperationException>(() => new InterviewEngine(NothingInstalled.Instance, NothingInstalled.Instance).Run(SetupFlow(), asker));
        }
    }

    [Fact]
    public void Conditions_ask_only_when_they_hold()
    {
        var flow = InterviewFlow.Read(File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "Contract", "interview", "short.json")), [])!;
        var patterns = new TestCatalogue { Patterns = { new("light", "Light review", "review-method", new HashSet<string> { "free" }) } };

        var individual = new ScriptedAsker(
            ("owner-type", Reply.Choose("individual")),
            ("reminder-times", Reply.Skip),
            ("reminder-wording", Reply.Say("Short")),
            ("review-method", Reply.Skip),
            ("review-method", Reply.Choose("yes")));
        var one = new InterviewEngine(patterns, patterns).Run(flow, individual);
        individual.AssertFinished();
        Assert.Equal(["morning"], one.Answers.Single(a => a.QuestionId == "reminder-times").Values);
        Assert.Equal(["light"], one.Answers.Single(a => a.QuestionId == "review-method").Values);

        var organisation = new ScriptedAsker(
            ("owner-type", Reply.Choose("organisation")),
            ("reminder-times", Reply.Choose("morning", "evening")),
            ("combine-reminders", Reply.Skip),
            ("reminder-wording", Reply.Say("Short")),
            ("wording-approval", Reply.Say("The secretary")),
            ("review-method", Reply.Choose("light")));
        var two = new InterviewEngine(patterns, patterns).Run(flow, organisation);
        organisation.AssertFinished();
        Assert.Equal(["no"], two.Answers.Single(a => a.QuestionId == "combine-reminders").Values);
    }

    private static InterviewRecord Run(ScriptedAsker asker)
    {
        var flow = SetupFlow();
        var record = new InterviewEngine(NothingInstalled.Instance, NothingInstalled.Instance).Run(flow, new SkipTheRest(asker));
        asker.AssertFinished();
        return record;
    }

    // Plays the script, then skips whatever else is asked.
    private sealed class SkipTheRest(ScriptedAsker script) : IInterviewAsker
    {
        private bool done;

        public Reply Ask(Prompt prompt)
        {
            if (!done)
            {
                try
                {
                    return script.Ask(prompt);
                }
                catch (InterviewStoppedException)
                {
                    script.Asked.RemoveAt(script.Asked.Count - 1);
                    done = true;
                }
            }

            return prompt.CanSkip ? Reply.Skip : throw new InterviewStoppedException("Can't skip " + prompt.QuestionId);
        }

        public void Tell(string message) => script.Tell(message);
    }
}
