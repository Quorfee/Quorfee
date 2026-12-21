// SPDX-FileCopyrightText: 2026 David Billingham (Quorfee)
//
// SPDX-License-Identifier: MPL-2.0

using Quorfee.Core.Apps;
using Quorfee.Core.Tests.Bundles;
using static Quorfee.Core.Tests.Apps.AppFixture;

namespace Quorfee.Core.Tests.Apps;

/// <summary>M2-07.R5: secrets and the owner's live data are found in a repository, by file, never repeated.</summary>
public sealed class RepositoryScanTests : IDisposable
{
    private readonly Scratch scratch = new();

    public void Dispose() => scratch.Dispose();

    [Fact]
    public void A_credential_and_a_data_export_are_each_named()
    {
        var root = scratch.Make("suite");
        Write(root, "rules/review-every-change.md", Item("review-every-change"));
        Write(root, "apps/first-app/code/settings.json", "{\n  \"database\": { \"pass" + "word\": \"Tr0ub4dor-and-3\" }\n}\n");
        Write(root, "apps/first-app/members-2026-12.csv", "name,email\nSam,sam@example.org\n");

        var problems = RepositoryScan.Scan(root);

        Assert.Equal(2, problems.Count);
        var secret = Assert.Single(problems, p => p.Code == "secret");
        Assert.Equal("apps/first-app/code/settings.json", secret.Path);
        Assert.Contains("Line 2", secret.Message, StringComparison.Ordinal);
        Assert.DoesNotContain("Tr0ub4dor", secret.Message, StringComparison.Ordinal);
        Assert.Equal("apps/first-app/members-2026-12.csv", Assert.Single(problems, p => p.Code == "live-data").Path);
    }

    [Fact]
    public void Records_about_people_saved_as_json_are_live_data()
    {
        var root = scratch.Make("suite");
        string Member(int n) => $"{{\"name\": \"Member {n}\", \"email\": \"member{n}@example.org\", \"score\": {n}}}";
        Write(root, "exports/members.json", $"[{string.Join(",", Enumerable.Range(1, 5).Select(Member))}]");
        Write(root, "exports/wrapped.json", $"{{\"members\": [{string.Join(",", Enumerable.Range(1, 6).Select(Member))}]}}");
        Write(root, "exports/members.jsonl", string.Join("\n", Enumerable.Range(1, 5).Select(Member)) + "\n");
        Write(root, "exports/four.json", $"[{string.Join(",", Enumerable.Range(1, 4).Select(Member))}]");
        Write(root, "apps/first-app/tests/members.json", $"[{string.Join(",", Enumerable.Range(1, 9).Select(Member))}]");
        Write(root, "apps/first-app/code/settings.json", "{\"Email\": \"owner@example.org\", \"items\": [1, 2, 3, 4, 5, 6]}");
        Write(root, "apps/first-app/code/broken.json", "[{\"email\": ");

        var found = RepositoryScan.Scan(root).Select(p => (p.Code, p.Path)).ToList();

        Assert.Equal([("live-data", "exports/members.json"), ("live-data", "exports/members.jsonl"), ("live-data", "exports/wrapped.json")], found.Order());
        Assert.Equal(5, RepositoryScan.PersonalRecords(File.ReadAllBytes(Path.Combine(root, "exports", "members.json")), ".json"));
    }

    [Theory]
    [InlineData("-----BEGIN OPENSSH " + "PRIVATE KEY-----")]
    [InlineData("key = AK" + "IAIOSFODNN7EXAMPLA")]
    [InlineData("token: gh" + "p_0123456789abcdefghijABCDEFGHIJ0123456789")]
    [InlineData("Authorization: Bearer ey" + "JhbGciOiJIUzI1NiJ9.ey" + "JzdWIiOiIxMjM0NTY3ODkwIn0.c2lnbmF0dXJlLWhlcmU")]
    [InlineData("API_" + "KEY=" + "notreallyakey1")]
    [InlineData("connection: https://admin:" + "hunter2hunter2@db.internal.example/app")]
    public void Each_kind_of_secret_is_found(string line) => Assert.NotNull(RepositoryScan.Secret(line));

    [Theory]
    [InlineData("password: ${SECRET_STORE_PASSWORD}")]
    [InlineData("api_key: <your-key>")]
    [InlineData("QUORFEE_TOKEN is read from the environment, never written down.")]
    [InlineData("A password must have at least twelve characters.")]
    [InlineData("secret: secret:payments/api-key")]
    [InlineData("password = changeme")]
    [InlineData("See https://example.org/docs for the rules.")]
    public void References_and_plain_words_are_not_secrets(string line) => Assert.Null(RepositoryScan.Secret(line));

    [Fact]
    public void Test_data_in_a_tests_folder_is_allowed_and_an_environment_file_is_read()
    {
        var root = scratch.Make("app");
        Write(root, "tests/fixtures/scores.csv", "a,b\n1,2\n");
        Write(root, ".env", "PASS" + "WORD=correct-horse-battery\n");
        Write(root, ".tool-state/cache.txt", "pass" + "word: not-ours-to-read-1\n");

        var problem = Assert.Single(RepositoryScan.Scan(root));
        Assert.Equal((".env", "secret"), (problem.Path, problem.Code));
    }

    [Fact]
    public void A_clean_repository_has_no_findings()
    {
        var root = Standalone(scratch.Make("app"));

        Assert.Empty(RepositoryScan.Scan(root));
    }
}
