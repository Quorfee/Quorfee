// SPDX-FileCopyrightText: 2026 David Billingham (Quorfee)
//
// SPDX-License-Identifier: MPL-2.0

using Quorfee.Core.Repositories;
using Quorfee.Core.Suites;

namespace Quorfee.Core.Interview;

/// <summary>
/// An installed adapter, as the interview sees it: its id, its name, the capability it meets, its traits (such as
/// <c>free</c> and <c>runs-locally</c>), and what it works with. <paramref name="WorksWith"/> holds the ids of the
/// adapters and of the choices' options it works with; null means it works with anything.
/// </summary>
public sealed record AdapterOption(string Id, string Name, string Capability, IReadOnlySet<string> Traits, IReadOnlySet<string>? WorksWith = null);

/// <summary>An installed workflow pattern, as the interview sees it: its id, its name, its purpose and its traits.</summary>
public sealed record WorkflowOption(string Id, string Name, string Purpose, IReadOnlySet<string> Traits);

/// <summary>The adapters installed for a suite. The interview offers only these (M2-01.R3).</summary>
public interface IAdapterCatalogue
{
    /// <summary>The installed adapters that meet a capability.</summary>
    IReadOnlyList<AdapterOption> Installed(string capability);
}

/// <summary>The workflow patterns installed for a suite.</summary>
public interface IWorkflowCatalogue
{
    /// <summary>The installed workflow patterns that serve a purpose.</summary>
    IReadOnlyList<WorkflowOption> Installed(string purpose);
}

/// <summary>
/// No adapters and no workflow patterns. Until the adapter manifest (M4-03) and the workflow patterns (M3-03) land,
/// nothing can be installed, so this is what the interview has: every adapter and workflow question is left to ask
/// later, and the owner is told why.
/// </summary>
public sealed class NothingInstalled : IAdapterCatalogue, IWorkflowCatalogue
{
    /// <summary>The one instance.</summary>
    public static readonly NothingInstalled Instance = new();

    IReadOnlyList<AdapterOption> IAdapterCatalogue.Installed(string capability) => [];

    IReadOnlyList<WorkflowOption> IWorkflowCatalogue.Installed(string purpose) => [];
}

/// <summary>
/// The repository adapters installed beside quorfee (M2-07), offered for the <c>repository</c> capability, with the
/// traits <c>free</c> and <c>runs-locally</c> from their declarations. They are the only adapters that can be installed
/// before the adapter manifest (M4-03), whose capability resolution (M4-03.T2) offers every capability's installed
/// adapters in place of this. A suite that already binds a repository adapter isn't asked again, so this matters only
/// to a suite made as a plain folder; choosing one there provisions the suite repository through it, as
/// <c>quorfee init</c> would have (interview contract, decision 11).
/// </summary>
public sealed class InstalledRepositoryAdapters(IReadOnlyList<InstalledAdapter> installed) : IAdapterCatalogue
{
    public IReadOnlyList<AdapterOption> Installed(string capability) => capability != ProfileBindings.Repository
        ? []
        : [.. installed.Select(a => new AdapterOption(
            a.Package.Id,
            a.Package.Name,
            capability,
            new HashSet<string>([.. a.Package.Free ? ["free"] : Array.Empty<string>(), .. a.Declaration.RunsOnOwnerMachine ? ["runs-locally"] : Array.Empty<string>()], StringComparer.Ordinal)))];
}
