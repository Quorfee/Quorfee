// SPDX-FileCopyrightText: 2026 David Billingham (Quorfee)
//
// SPDX-License-Identifier: MPL-2.0

using Quorfee.Core.Bundles;
using Quorfee.Core.Suites;

namespace Quorfee.Core.Roles;

/// <summary>
/// The roles and responsibilities a suite uses: the installed bundle's defaults, each replaced by a suite file with the
/// same id (ADR 0009), and the separation-of-duties rules they must keep (M3-01.R2). The contracts are
/// contracts/role and contracts/responsibilities.
/// </summary>
/// <remarks>
/// Who fills each role, the informed choices that allow an incompatible pair, and the checks per actor come from the
/// profile (M2-02) and are added once it exists. Until then a caller can pass the pairs it accepts as informed choices.
/// </remarks>
public sealed class RoleRegistry
{
    /// <summary>Where the bundle's default responsibilities are installed, relative to the repository.</summary>
    public static readonly string DefaultResponsibilities = $"{BundleContract.InstallFolder}/contracts/responsibilities";

    /// <summary>Where the bundle's default roles are installed, relative to the repository.</summary>
    public static readonly string DefaultRoles = $"{BundleContract.InstallFolder}/roles";

    /// <summary>The suite's own responsibilities, relative to the repository (ADR 0009).</summary>
    public const string SuiteResponsibilities = "responsibilities";

    /// <summary>The suite's own roles, relative to the repository (ADR 0009).</summary>
    public const string SuiteRoles = "roles";

    private RoleRegistry(IReadOnlyDictionary<string, Responsibility> responsibilities, IReadOnlyDictionary<string, Role> roles, IReadOnlyList<string> replaced)
    {
        Responsibilities = responsibilities;
        Roles = roles;
        Replaced = replaced;
    }

    /// <summary>Every responsibility in the catalogue the suite uses, by id.</summary>
    public IReadOnlyDictionary<string, Responsibility> Responsibilities { get; }

    /// <summary>Every role the suite uses, by id.</summary>
    public IReadOnlyDictionary<string, Role> Roles { get; }

    /// <summary>The paths of the suite's files that replace a bundle default with the same id.</summary>
    public IReadOnlyList<string> Replaced { get; }

    /// <summary>
    /// Reads a suite repository's roles and responsibilities and checks them. Returns the registry, which holds every
    /// document that could be read, with every problem found, so nothing is reported one at a time.
    /// </summary>
    /// <param name="repository">The repository's folder.</param>
    /// <param name="problems">Where the problems found are added.</param>
    /// <param name="informedChoices">Incompatible pairs the owner has recorded as informed choices, which a role may hold.</param>
    public static RoleRegistry Load(string repository, List<SuiteProblem> problems, IEnumerable<(string, string)>? informedChoices = null)
    {
        var replaced = new List<string>();
        var responsibilities = Layered(repository, DefaultResponsibilities, SuiteResponsibilities, RoleDocuments.ReadResponsibility, r => r.Id, replaced, problems);
        var roles = Layered(repository, DefaultRoles, SuiteRoles, RoleDocuments.ReadRole, r => r.Id, replaced, problems);
        var registry = new RoleRegistry(responsibilities, roles, replaced);
        problems.AddRange(registry.Check(informedChoices));
        return registry;
    }

    /// <summary>Makes a registry from documents already read, for checking a proposed change before it is written.</summary>
    public static RoleRegistry From(IEnumerable<Responsibility> responsibilities, IEnumerable<Role> roles) =>
        new(responsibilities.ToDictionary(r => r.Id, StringComparer.Ordinal), roles.ToDictionary(r => r.Id, StringComparer.Ordinal), []);

    /// <summary>
    /// The rules the schemas can't express, across all the documents: every pair names a catalogued responsibility
    /// other than itself and is listed on both sides; every role in use holds only catalogued responsibilities in
    /// use and no incompatible pair unless it is an informed choice; and every responsibility in use is held by a
    /// role in use.
    /// </summary>
    public IReadOnlyList<SuiteProblem> Check(IEnumerable<(string, string)>? informedChoices = null)
    {
        var problems = new List<SuiteProblem>();
        var allowed = new HashSet<string>((informedChoices ?? []).Select(p => PairKey(p.Item1, p.Item2)), StringComparer.Ordinal);

        foreach (var r in Responsibilities.Values.OrderBy(r => r.Id, StringComparer.Ordinal))
        {
            foreach (var other in r.IncompatibleWith)
            {
                if (other == r.Id)
                {
                    problems.Add(new("pair-with-itself", r.Path, $"{r.Path} lists `{r.Id}` as incompatible with itself."));
                }
                else if (!Responsibilities.TryGetValue(other, out var o))
                {
                    problems.Add(new("pair-unknown", r.Path, $"{r.Path} lists `{other}` as incompatible, and no responsibility has that id."));
                }
                else if (!o.IncompatibleWith.Contains(r.Id, StringComparer.Ordinal))
                {
                    problems.Add(new("pair-one-sided", r.Path, $"{r.Path} lists `{other}` as incompatible, but {o.Path} doesn't list `{r.Id}` back. A pair is listed on both sides, so nobody can loosen separation of duties by editing one file."));
                }
            }
        }

        // A retired role holds nothing, and a retired responsibility is neither held nor needed (Change 0007).
        var held = new HashSet<string>(StringComparer.Ordinal);
        foreach (var role in Roles.Values.Where(r => !r.Retired).OrderBy(r => r.Id, StringComparer.Ordinal))
        {
            foreach (var id in role.Responsibilities)
            {
                if (!Responsibilities.TryGetValue(id, out var r))
                {
                    problems.Add(new("responsibility-unknown", role.Path, $"{role.Path} holds `{id}`, and no responsibility in the catalogue has that id."));
                    continue;
                }

                if (r.Retired)
                {
                    problems.Add(new("responsibility-retired", role.Path, $"{role.Path} holds `{id}`, which {r.Path} marks as retired. Take it off the role, or give the role the responsibility that replaced it."));
                    continue;
                }

                held.Add(id);
                foreach (var other in r.IncompatibleWith)
                {
                    if (string.CompareOrdinal(id, other) < 0 && role.Responsibilities.Contains(other, StringComparer.Ordinal) && !allowed.Contains(PairKey(id, other)))
                    {
                        problems.Add(new("pair-held", role.Path, $"{role.Path} holds both `{id}` and `{other}`, which must be kept apart. Move one to another role, or record holding both as an informed choice in the profile."));
                    }
                }
            }
        }

        foreach (var r in Responsibilities.Values.Where(r => !r.Retired && !held.Contains(r.Id)).OrderBy(r => r.Id, StringComparer.Ordinal))
        {
            problems.Add(new("responsibility-unheld", r.Path, $"No role holds `{r.Id}`. Give it to a role, so whatever needs it has someone to do it."));
        }

        return problems;
    }

    private static string PairKey(string a, string b) => string.CompareOrdinal(a, b) < 0 ? $"{a} {b}" : $"{b} {a}";

    // The documents in a default folder, then the suite's own folder, where a file with the same id replaces the
    // default. Only *.md files directly in each folder are read; README.md describes the folder.
    private static Dictionary<string, T> Layered<T>(string repository, string defaults, string suite, Func<string, string, List<SuiteProblem>, T?> read, Func<T, string> id, List<string> replaced, List<SuiteProblem> problems)
        where T : class
    {
        var documents = new Dictionary<string, T>(StringComparer.Ordinal);
        foreach (var (folder, isSuite) in new[] { (defaults, false), (suite, true) })
        {
            var full = Path.Combine(repository, folder);
            if (!Directory.Exists(full))
            {
                continue;
            }

            foreach (var file in Directory.EnumerateFiles(full, "*.md").Order(StringComparer.Ordinal))
            {
                var name = Path.GetFileName(file);
                if (name.Equals("README.md", StringComparison.OrdinalIgnoreCase))
                {
                    continue;
                }

                var path = $"{folder}/{name}";
                var document = read(File.ReadAllText(file), path, problems);
                if (document is null)
                {
                    continue;
                }

                if (isSuite && documents.ContainsKey(id(document)))
                {
                    replaced.Add(path);
                }

                documents[id(document)] = document;
            }
        }

        return documents;
    }
}
