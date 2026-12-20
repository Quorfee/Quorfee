// SPDX-FileCopyrightText: 2026 David Billingham (Quorfee)
//
// SPDX-License-Identifier: MPL-2.0

using Quorfee.Core.Suites;

namespace Quorfee.Core.Repositories;

/// <summary>One repository adapter installed where quorfee looks for adapters.</summary>
/// <param name="Folder">Its package's folder.</param>
/// <param name="Declaration">What it declares, with its <see cref="RepositoryPackage"/>.</param>
public sealed record InstalledAdapter(string Folder, RepositoryDeclaration Declaration)
{
    /// <summary>For tests: the program to run instead of starting the package's.</summary>
    internal IAdapterProgram? Program { get; init; }

    /// <summary>Who it is and how to start it.</summary>
    public RepositoryPackage Package => Declaration.Package!;

    /// <summary>Whether it is what <c>quorfee init</c> proposes with no preference: free, on the owner's own machine (M2-07.R2).</summary>
    public bool FreeAndLocal => Package.Free && Declaration.RunsOnOwnerMachine;

    /// <summary>The adapter, ready to run. An argument starting <c>./</c> names a file in its package, passed as a full path.</summary>
    public RepositoryAdapter Open(TimeSpan? timeout = null)
    {
        if (Program is not null)
        {
            return new RepositoryAdapter(Package.Id, Declaration, Program);
        }

        var ways = Package.Run
            .Select(way => (IReadOnlyList<string>)[.. way.Select(a => a.StartsWith("./", StringComparison.Ordinal) ? Path.GetFullPath(Path.Combine(Folder, a[2..])) : a)])
            .ToList();
        return new RepositoryAdapter(Package.Id, Declaration, new ProcessAdapterProgram(ways, timeout));
    }
}

/// <summary>
/// The repository adapters installed in a folder of adapters, <c>repository/&lt;name&gt;/</c>, each with its declaration
/// and <c>package</c> (the owner's choice, 20 December 2026: shipped beside quorfee until the adapter manifest,
/// M4-03). The core finds an adapter by the profile's binding, never by naming one.
/// </summary>
public static class InstalledAdapters
{
    /// <summary>The name of the folder beside the executable that holds the adapters a package ships.</summary>
    public const string FolderName = "adapters";

    /// <summary>
    /// The repository adapters in <paramref name="adaptersFolder"/>, sorted by id. One whose declaration can't be used
    /// adds a notice and is left out; none found is an empty list.
    /// </summary>
    public static IReadOnlyList<InstalledAdapter> Find(string adaptersFolder, List<string> notices)
    {
        var found = new List<InstalledAdapter>();
        var folder = Path.Combine(adaptersFolder, ProfileBindings.Repository);
        if (!Directory.Exists(folder))
        {
            return found;
        }

        foreach (var package in Directory.EnumerateDirectories(folder).Order(StringComparer.Ordinal))
        {
            var file = Path.Combine(package, RepositoryDeclaration.FileName);
            if (!File.Exists(file))
            {
                continue;
            }

            var problems = new List<SuiteProblem>();

            // The folder is the adapters folder beside quorfee, or the one the person running it named, and the file
            // name is fixed, so this isn't traversal.
            var declaration = RepositoryDeclaration.Read(File.ReadAllText(file), file, problems); // nosemgrep
            if (declaration?.Package is null)
            {
                notices.Add($"The repository adapter in {package} can't be used, so it is left out: {(problems.Count > 0 ? problems[0].Message : "its declaration has no package saying who it is and how to start it.")}");
                continue;
            }

            if (found.Any(a => a.Package.Id == declaration.Package.Id))
            {
                notices.Add($"Two installed repository adapters say they are {declaration.Package.Id}; the one in {package} is left out.");
                continue;
            }

            found.Add(new(package, declaration));
        }

        return [.. found.OrderBy(a => a.Package.Id, StringComparer.Ordinal)];
    }

    /// <summary>
    /// The adapter to provision a suite repository with (M2-07.R2): the one <paramref name="preference"/> names, or
    /// with none, the one installed that is free and runs on the owner's own machine. The others are offered in a
    /// notice, as informed choices. Null with a problem when the preference isn't installed or the choice isn't
    /// clear; null with a notice when nothing is installed.
    /// </summary>
    public static InstalledAdapter? Choose(IReadOnlyList<InstalledAdapter> installed, string? preference, List<SuiteProblem> problems, List<string> notices)
    {
        if (preference is not null)
        {
            var named = installed.FirstOrDefault(a => a.Package.Id == preference);
            if (named is null)
            {
                problems.Add(new("adapter-not-installed", null, installed.Count == 0
                    ? $"The repository adapter {preference} isn't installed: no repository adapter is."
                    : $"The repository adapter {preference} isn't installed. Those installed are {string.Join(", ", installed.Select(a => a.Package.Id))}."));
            }

            return named;
        }

        if (installed.Count == 0)
        {
            notices.Add("No repository adapter is installed, so the suite repository is a plain folder: its history isn't kept. Install one beside quorfee, in an adapters folder, or name a folder with --adapters.");
            return null;
        }

        var free = installed.Where(a => a.FreeAndLocal).ToList();
        if (free.Count != 1)
        {
            problems.Add(new("adapter-choice", null, free.Count == 0
                ? $"No installed repository adapter is free and runs on your own machine, so none is chosen for you. Choose one with --repository-adapter: {Describe(installed)}."
                : $"More than one installed repository adapter is free and runs on your own machine. Choose one with --repository-adapter: {Describe(free)}."));
            return null;
        }

        var others = installed.Where(a => a != free[0]).ToList();
        if (others.Count > 0)
        {
            notices.Add($"The suite repository uses {free[0].Package.Name} ({free[0].Package.Id}), which is free and runs on your own machine. Also installed: {Describe(others)}. Moving to another later is a Change that moves the whole history.");
        }

        return free[0];
    }

    private static string Describe(IEnumerable<InstalledAdapter> adapters) =>
        string.Join("; ", adapters.Select(a => $"{a.Package.Id}, {a.Package.Name} ({(a.Package.Free ? "free" : "not free")}, {(a.Declaration.RunsOnOwnerMachine ? "on your own machine" : "hosted")})"));
}
