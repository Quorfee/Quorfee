// SPDX-FileCopyrightText: 2026 David Billingham (Quorfee)
//
// SPDX-License-Identifier: MPL-2.0

using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using Quorfee.Core.Bundles;

namespace Quorfee.Core.Tests.Bundles;

public sealed class BundleManifestTests
{
    private static readonly string Example = Path.Combine(AppContext.BaseDirectory, "Contract", "bundle.example.json");

    [Fact]
    public void Reads_the_contracts_worked_example_and_agrees_on_its_integrity_hash()
    {
        // The example's hash was computed independently of the core, so this checks the core's canonical form.
        var problems = new List<BundleProblem>();

        var manifest = BundleManifest.Read(File.ReadAllBytes(Example), problems);

        Assert.Empty(problems);
        Assert.NotNull(manifest);
        Assert.Equal("quorfee", manifest.Id);
        Assert.Equal("0.1.0", manifest.Version.Text);
        Assert.Equal(1, manifest.Formats["bundle"]);
        Assert.Equal(2, manifest.Files.Count);
    }

    [Theory]
    [InlineData("version", "0.1.1")]
    [InlineData("id", "a-fork")]
    public void Any_change_to_the_example_breaks_its_integrity(string field, string value)
    {
        var json = JsonNode.Parse(File.ReadAllText(Example))!.AsObject();
        json[field] = value;

        Assert.Contains(Problems(json), p => p.Code == "integrity-mismatch");
    }

    [Fact]
    public void Unknown_fields_are_ignored_but_covered_by_the_integrity_hash()
    {
        var json = Valid();
        json["added-later"] = "a field from a later minor version";
        Assert.Contains(Problems(json), p => p.Code == "integrity-mismatch");

        Reseal(json);
        Assert.Empty(Problems(json));
    }

    [Fact]
    public void An_unknown_format_is_refused_not_guessed_at()
    {
        var json = Valid();
        json["format"] = "bundle/2";
        Reseal(json);

        Assert.Contains(Problems(json), p => p.Code == "format-unknown");
    }

    [Fact]
    public void Knows_the_format_versions_of_the_contracts_built_into_it()
    {
        Assert.Equal(1, BundleContract.KnownFormats["bundle"]);

        // The version written now, not the earlier one kept in contracts/decision/v1/ for reading old logs.
        Assert.Equal(2, BundleContract.KnownFormats["decision-log"]);
    }

    [Theory]
    [InlineData("bundle", 2)] // A kind the core knows, at a version it doesn't.
    [InlineData("not-a-contract", 1)] // A kind the core doesn't know at all.
    public void A_bundle_carrying_a_format_version_the_core_does_not_know_is_refused(string kind, int major)
    {
        // The bundle contract's rule 7: refused, never guessed at.
        var json = Valid();
        json["formats"]![kind] = major;
        Reseal(json);

        Assert.Contains(Problems(json), p => p.Code == "format-unknown" && p.Message.Contains(kind, StringComparison.Ordinal));
    }

    [Theory]
    [InlineData("id", 64)]
    [InlineData("version", 64)]
    public void Refuses_an_id_or_version_longer_than_the_schema_allows(string field, int limit)
    {
        var atLimit = field == "id" ? new string('a', limit) : "1.0.0-" + new string('a', limit - 6);
        var json = Valid();
        json[field] = atLimit;
        Reseal(json);
        Assert.Empty(Problems(json));

        json[field] = atLimit + "a";
        Reseal(json);
        Assert.Contains(Problems(json), p => p.Code == "manifest-invalid" && p.Message.Contains($"\"{field}\"", StringComparison.Ordinal));
    }

    [Fact]
    public void Refuses_a_path_longer_than_the_schema_allows()
    {
        // "contracts/" and 230 more characters is 240, the limit.
        var atLimit = "contracts/" + new string('a', 230);
        var json = Valid();
        json["files"] = new JsonArray(new JsonObject { ["path"] = atLimit, ["sha256"] = new string('0', 64) });
        Reseal(json);
        Assert.DoesNotContain(Problems(json), p => p.Code == "path-invalid");

        json["files"]![0]!["path"] = atLimit + "a";
        Reseal(json);
        Assert.Contains(Problems(json), p => p.Code == "path-invalid");
    }

    [Theory]
    [InlineData("adapters" + "/storage/example/manifest.json")] // Not in a bundle: an adapter path, which must be refused.
    [InlineData("core/Engine.cs")]
    [InlineData("contracts/../core/x.json")]
    [InlineData("contracts/./x.json")]
    [InlineData("/contracts/x.json")]
    [InlineData("contracts\\x.json")]
    [InlineData("contracts/x.json\n")]
    [InlineData("bundle.json")]
    public void Refuses_paths_a_bundle_may_not_hold(string path)
    {
        var json = Valid();
        json["files"] = new JsonArray(new JsonObject { ["path"] = path, ["sha256"] = new string('0', 64) });
        Reseal(json);

        Assert.Contains(Problems(json), p => p.Code == "path-invalid");
    }

    [Fact]
    public void Refuses_unsorted_files_and_case_clashes()
    {
        var json = Valid();
        json["files"] = new JsonArray(
            new JsonObject { ["path"] = InBundle.Roles("b.md"), ["sha256"] = new string('0', 64) },
            new JsonObject { ["path"] = InBundle.Roles("a.md"), ["sha256"] = new string('0', 64) },
            new JsonObject { ["path"] = InBundle.Roles("A.md"), ["sha256"] = new string('0', 64) });
        Reseal(json);

        var problems = Problems(json);
        Assert.Contains(problems, p => p.Code == "files-unsorted");
        Assert.Contains(problems, p => p.Code == "path-clash");
    }

    [Theory]
    [InlineData("id", "Quorfee")]
    [InlineData("id", "-quorfee")]
    [InlineData("version", "1.0")]
    [InlineData("version", "01.0.0")]
    [InlineData("version", "1.0.0+build")]
    public void Refuses_ids_and_versions_the_contract_does_not_allow(string field, string value)
    {
        var json = Valid();
        json[field] = value;
        Reseal(json);

        Assert.Contains(Problems(json), p => p.Code == "manifest-invalid");
    }

    [Fact]
    public void Refuses_a_manifest_that_is_not_json()
    {
        Assert.Contains(Problems("not json"u8.ToArray()), p => p.Code == "manifest-unreadable");
    }

    [Fact]
    public void Refuses_a_name_that_appears_twice()
    {
        var text = File.ReadAllText(Example).Replace("\"id\": \"quorfee\",", "\"id\": \"quorfee\", \"id\": \"quorfee\",", StringComparison.Ordinal);

        Assert.Contains(Problems(Encoding.UTF8.GetBytes(text)), p => p.Code == "manifest-invalid");
    }

    private static JsonObject Valid() => JsonNode.Parse(File.ReadAllText(Example))!.AsObject();

    private static void Reseal(JsonObject json)
    {
        json.Remove("integrity");
        json["integrity"] = new JsonObject { ["sha256"] = TestRelease.Integrity(json) };
    }

    private static List<BundleProblem> Problems(JsonObject json) => Problems(Encoding.UTF8.GetBytes(json.ToJsonString()));

    private static List<BundleProblem> Problems(byte[] bytes)
    {
        var problems = new List<BundleProblem>();
        BundleManifest.Read(bytes, problems);
        return problems;
    }
}

public sealed class CanonicalJsonTests
{
    [Theory]
    [InlineData("""{"b":[1,"x"],"a":{"d":null,"c":true}}""", """{"a":{"c":true,"d":null},"b":[1,"x"]}""")]
    [InlineData("""{ "k" : "é" }""", """{"k":"é"}""")]
    [InlineData("""{"k":"a\u0001\n\"\\\/"}""", """{"k":"a\u0001\n\"\\/"}""")]
    [InlineData("""{"é":1,"z":2,"a":3}""", """{"a":3,"z":2,"é":1}""")]
    [InlineData("""[-0, 10]""", """[0,10]""")]
    public void Writes_rfc_8785_canonical_form(string input, string expected)
    {
        using var document = JsonDocument.Parse(input);

        Assert.Equal(expected, Encoding.UTF8.GetString(CanonicalJson.Serialize(document.RootElement)));
    }

    [Theory]
    [InlineData("1.5")]
    [InlineData("9007199254740992")]
    public void Refuses_numbers_a_manifest_cannot_hold(string number)
    {
        using var document = JsonDocument.Parse(number);

        Assert.Throws<FormatException>(() => CanonicalJson.Serialize(document.RootElement));
    }
}

public sealed class SemanticVersionTests
{
    [Theory]
    [InlineData("1.0.0-alpha", "1.0.0-alpha.1")]
    [InlineData("1.0.0-alpha.1", "1.0.0-alpha.beta")]
    [InlineData("1.0.0-alpha.beta", "1.0.0-beta")]
    [InlineData("1.0.0-beta", "1.0.0-beta.2")]
    [InlineData("1.0.0-beta.2", "1.0.0-beta.11")]
    [InlineData("1.0.0-beta.11", "1.0.0-rc.1")]
    [InlineData("1.0.0-rc.1", "1.0.0")]
    [InlineData("1.0.0", "1.0.1")]
    [InlineData("1.9.0", "1.10.0")]
    [InlineData("1.10.0", "2.0.0")]
    public void Orders_versions_by_semantic_versioning_precedence(string lower, string higher)
    {
        Assert.True(SemanticVersion.TryParse(lower, out var a));
        Assert.True(SemanticVersion.TryParse(higher, out var b));

        Assert.True(a!.CompareTo(b) < 0);
        Assert.True(b!.CompareTo(a) > 0);
    }
}

public sealed class ResolveTests
{
    [Theory]
    [InlineData("../outside.md")]
    [InlineData("a/../../outside.md")]
    public void Refuses_a_path_that_would_land_outside_the_bundle(string relative)
    {
        Assert.Throws<IOException>(() => BundleTree.Resolve(Path.GetTempPath(), relative));
    }

    [Fact]
    public void Resolves_a_path_inside_the_bundle()
    {
        var root = Path.Combine(Path.GetTempPath(), "bundle");

        Assert.Equal(Path.Combine(root, "a", "b.md"), BundleTree.Resolve(root, "a/b.md"));
    }
}
