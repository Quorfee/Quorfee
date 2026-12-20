// SPDX-FileCopyrightText: 2026 David Billingham (Quorfee)
//
// SPDX-License-Identifier: MPL-2.0

using Quorfee.Core.Suites;

namespace Quorfee.Core.Apps;

/// <summary>What <see cref="RepositoryCheck"/> found.</summary>
/// <param name="Kind"><c>suite</c> or <c>app</c>, or null when the folder is neither.</param>
public sealed record CheckReport(string? Kind, IReadOnlyList<SuiteProblem> Problems, IReadOnlyList<string> Notices)
{
    public bool IsValid => Kind is not null && Problems.Count == 0;
}

/// <summary>
/// The checks <c>quorfee check</c> runs on a suite or app repository for M2-07: every app against what it inherits
/// (M2-07.R3), and no secret or live data anywhere in it (M2-07.R5). The rules a suite sets come with M2-04, which
/// adds its checks here. Changes nothing.
/// </summary>
public static class RepositoryCheck
{
    public static CheckReport Check(string root)
    {
        root = Path.GetFullPath(root);
        var problems = new List<SuiteProblem>();
        var notices = new List<string>();
        string? kind;
        if (File.Exists(Path.Combine(root, SuiteContract.FileName)))
        {
            kind = "suite";
            // The folder is the repository the person running Quorfee chose, and the file name is fixed, so this isn't
            // traversal.
            SuiteDescription.Read(File.ReadAllText(Path.Combine(root, SuiteContract.FileName)), problems); // nosemgrep
            var apps = Path.Combine(root, AppContract.AppsFolder);
            if (Directory.Exists(apps))
            {
                foreach (var app in Directory.EnumerateDirectories(apps).Order(StringComparer.Ordinal))
                {
                    var report = AppInheritance.CheckInSuite(root, Path.GetFileName(app));
                    problems.AddRange(report.Problems.Where(p => p.Code != "suite-unreadable"));
                    notices.AddRange(report.Notices);
                }
            }
        }
        else if (File.Exists(Path.Combine(root, AppContract.FileName)))
        {
            kind = "app";
            var report = AppInheritance.CheckStandalone(root);
            problems.AddRange(report.Problems);
            notices.AddRange(report.Notices);
        }
        else
        {
            problems.Add(new("not-a-repository", null, $"There is no {SuiteContract.FileName} or {AppContract.FileName} here, so this folder is neither a suite repository nor an app repository. Use quorfee init to make it a suite."));
            return new(null, problems, notices);
        }

        problems.AddRange(RepositoryScan.Scan(root));
        return new(kind, problems, notices);
    }
}
