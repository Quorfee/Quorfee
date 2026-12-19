// SPDX-FileCopyrightText: 2026 David Billingham (Quorfee)
//
// SPDX-License-Identifier: MPL-2.0

using System.Text.Json.Nodes;
using Quorfee.Core.Interview;

namespace Quorfee.Core.Tests.Interview;

/// <summary>Reading a flow: the interview contract's schema and the rules its README adds.</summary>
public sealed class InterviewFlowTests
{
    private static readonly string Setup = Path.Combine(AppContext.BaseDirectory, "Contract", "interview", "setup.json");

    [Fact]
    public void The_default_flow_and_the_worked_example_are_read()
    {
        var flow = InterviewEngineTests.SetupFlow();
        Assert.Equal("setup", flow.Id);
        Assert.Equal(14, flow.Questions.Count);
        Assert.NotNull(flow.Questions.Single(q => q.Id == "form-factors").Answer.AdviseOne);

        var problems = new List<string>();
        Assert.NotNull(InterviewFlow.Read(File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "Contract", "interview", "short.json")), problems));
        Assert.Empty(problems);
    }

    [Fact]
    public void A_flow_that_breaks_the_contract_is_refused()
    {
        (Action<JsonObject> Change, string Expected)[] cases =
        [
            (f => f["format"] = "interview/2", "reads interview/1 only"),
            (f => f.Remove("questions"), "needs `questions`"),
            (f => Q(f, "brand")["answer"] = new JsonObject { ["kind"] = "number" }, "isn't choice, text, adapter or workflow"),
            (f => Q(f, "data-format")["default"] = new JsonObject { ["option"] = "some-adapter" }, "no technology is a default"),
            (f => Q(f, "look-and-feel")["default"] = JsonNode.Parse("""{"propose":{"traits":["free"]}}"""), "can only propose by traits"),
            (f => Q(f, "brand")["when"] = new JsonObject { ["sometimes"] = true }, "doesn't know"),
            (f => Q(f, "brand")["default"] = new JsonObject { ["guess"] = true }, "doesn't know"),
            (f => Q(f, "brand")["when"] = new JsonObject { ["answered"] = "change-method" }, "isn't an earlier question"),
            (f => Q(f, "brand")["for"] = new JsonArray("creative"), "isn't an owner type"),
            (f => Q(f, "framework")["when"] = JsonNode.Parse("""{"chose":{"question":"form-factors","option":"watch"}}"""), "doesn't offer"),
            (f => Q(f, "data-format")["answer"]!["compatible-with"] = new JsonArray("framework"), "isn't an earlier question"),
            (f => ((JsonArray)f["questions"]!).Add(Q(f, "brand").DeepClone()), "listed twice"),
            (f => Q(f, "owner-type")["default"] = new JsonObject { ["option"] = "individual" }, "must be a single choice"),
            (f => Q(f, "owner-type")["answer"]!["advise-one"] = JsonNode.Parse("""{"adds":"x","suggest":"y"}"""), "isn't a multiple choice"),
            (f => Q(f, "brand")["ask"] = "two\nlines", "one line of plain words"),
        ];

        foreach (var (change, expected) in cases)
        {
            var flow = JsonNode.Parse(File.ReadAllText(Setup))!.AsObject();
            change(flow);
            var problems = new List<string>();

            Assert.True(InterviewFlow.Read(flow.ToJsonString(), problems) is null, expected);
            Assert.Contains(problems, p => p.Contains(expected, StringComparison.Ordinal));
        }
    }

    [Fact]
    public void Text_that_isnt_json_is_refused()
    {
        var problems = new List<string>();
        Assert.Null(InterviewFlow.Read("not json", problems));
        Assert.Single(problems);
    }

    private static JsonObject Q(JsonObject flow, string id) => ((JsonArray)flow["questions"]!).Select(q => q!.AsObject()).First(q => (string?)q["id"] == id);
}
