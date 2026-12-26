// SPDX-FileCopyrightText: 2026 David Billingham (Quorfee)
//
// SPDX-License-Identifier: MPL-2.0

namespace Quorfee.Core.Profiles;

/// <summary>An answer in the profile's <c>answers</c>: a list of ids, or the owner's own words.</summary>
/// <param name="Ids">The option ids, or a workflow pattern's id as a list of one; null for words.</param>
/// <param name="Text">The owner's own words; null for ids.</param>
public sealed record ProfileAnswer(IReadOnlyList<string>? Ids, string? Text)
{
    /// <summary>An answer of ids.</summary>
    public static ProfileAnswer Of(params string[] ids) => new(ids, null);

    /// <summary>An answer in the owner's own words.</summary>
    public static ProfileAnswer Words(string text) => new(null, text);

    /// <inheritdoc/>
    public bool Equals(ProfileAnswer? other) =>
        other is not null && Text == other.Text && (Ids is null ? other.Ids is null : other.Ids is not null && Ids.SequenceEqual(other.Ids, StringComparer.Ordinal));

    /// <inheritdoc/>
    public override int GetHashCode() => HashCode.Combine(Text, Ids?.Count);
}

/// <summary>An option the owner wants later, with when to propose it, or null to ask later.</summary>
public sealed record ProfilePlanned(string Question, string Option, string? ProposeAt);

/// <summary>Who holds a gate's responsibility: a person, or an AI role, by the role's id.</summary>
public sealed record GateHolder(string? Person, string? AiRole)
{
    /// <summary>A person, as the profile names people.</summary>
    public static GateHolder PersonNamed(string name) => new(name, null);

    /// <summary>An AI role, by its id.</summary>
    public static GateHolder Role(string id) => new(null, id);

    /// <summary>The holder in plain words.</summary>
    public override string ToString() => Person ?? $"the AI role {AiRole}";
}

/// <summary>How a change to the profile is approved (profile contract, rule 9).</summary>
/// <param name="Gate">The responsibility whose holder approves it; null for the default, approve-suite-change.</param>
/// <param name="NeedsApproval">Whether a change waits at its gate.</param>
public sealed record ProfileChangeApproval(string? Gate, bool NeedsApproval)
{
    /// <summary>The gate when the profile names none.</summary>
    public const string DefaultGate = "approve-suite-change";

    /// <summary>The gate that applies.</summary>
    public string EffectiveGate => Gate ?? DefaultGate;
}

/// <summary>
/// A suite's profile, as the profile contract's front matter holds it (contracts/profile): <c>profile/2</c>, or
/// <c>profile/1</c> as written before it, which has no owner, gates or profile changes. Technology is in
/// <see cref="Adapters"/> alone (rule 1).
/// </summary>
public sealed record Profile
{
    /// <summary>The current format.</summary>
    public const string Format2 = "profile/2";

    /// <summary>The format before it.</summary>
    public const string Format1 = "profile/1";

    /// <summary>The document's format, such as <c>profile/2</c>.</summary>
    public required string Format { get; init; }

    /// <summary>The id of the interview flow that wrote it; null until the setup interview has run.</summary>
    public string? Interview { get; init; }

    /// <summary>The owner type chosen; null until the setup interview has run.</summary>
    public string? OwnerType { get; init; }

    /// <summary>Who owns the suite; null until the setup interview has run, and in a <c>profile/1</c> profile.</summary>
    public string? Owner { get; init; }

    /// <summary>The technology profile: the adapter chosen for each capability.</summary>
    public IReadOnlyDictionary<string, string> Adapters { get; init; } = new SortedDictionary<string, string>(StringComparer.Ordinal);

    /// <summary>Every other answer, under its question's id, in the order written.</summary>
    public IReadOnlyList<KeyValuePair<string, ProfileAnswer>> Answers { get; init; } = [];

    /// <summary>The options wanted later.</summary>
    public IReadOnlyList<ProfilePlanned> Planned { get; init; } = [];

    /// <summary>The questions to ask later.</summary>
    public IReadOnlyList<string> AskLater { get; init; } = [];

    /// <summary>Who holds each gate's responsibility when it isn't the owner, in the order written.</summary>
    public IReadOnlyList<KeyValuePair<string, IReadOnlyList<GateHolder>>> Gates { get; init; } = [];

    /// <summary>How a change to the profile is approved; null for the default.</summary>
    public ProfileChangeApproval? ProfileChanges { get; init; }

    /// <summary>Whether the setup interview has written it.</summary>
    public bool IsSetUp => Interview is not null;

    /// <summary>How a change to the profile is approved, with the defaults filled in.</summary>
    public ProfileChangeApproval Approval => ProfileChanges ?? new(null, true);

    /// <summary>
    /// Who holds a responsibility: those <see cref="Gates"/> lists for it, or else the owner (rule 8). Empty when
    /// neither says.
    /// </summary>
    public IReadOnlyList<GateHolder> HoldersOf(string responsibility)
    {
        var listed = Gates.FirstOrDefault(g => g.Key == responsibility).Value;
        return listed ?? (Owner is null ? [] : [GateHolder.PersonNamed(Owner)]);
    }

    /// <summary>Whether the person named holds the responsibility.</summary>
    public bool Holds(string person, string responsibility) => HoldersOf(responsibility).Any(h => h.Person == person);
}
