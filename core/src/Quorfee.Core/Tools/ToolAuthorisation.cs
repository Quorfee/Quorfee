// SPDX-FileCopyrightText: 2026 David Billingham (Quorfee)
//
// SPDX-License-Identifier: MPL-2.0

namespace Quorfee.Core.Tools;

/// <summary>What the authorisation hook decided about a call.</summary>
public enum ToolDecision
{
    /// <summary>The caller may make the call.</summary>
    Allowed,

    /// <summary>There is no caller: no token, or one the server doesn't know.</summary>
    Unauthenticated,

    /// <summary>The caller may not make the call.</summary>
    Forbidden,
}

/// <summary>
/// The one authorisation hook every call to the tool server passes before anything runs (M1-04.R2). Until roles
/// exist it allows the owner only. M3-01.T5 extends this hook, so it checks that the caller's role holds the
/// responsibility the tool needs (M3-01.R4).
/// </summary>
public static class ToolAuthorisation
{
    /// <summary>Decides whether <paramref name="caller"/> may call <paramref name="request"/>.</summary>
    /// <param name="caller">The authenticated caller, or null when there is none.</param>
    /// <param name="request">The tool's name, or the protocol method, such as <c>tools/list</c>.</param>
    public static ToolDecision Decide(Caller? caller, string request)
    {
        _ = request;
        if (caller is null)
        {
            return ToolDecision.Unauthenticated;
        }

        return caller.Owner ? ToolDecision.Allowed : ToolDecision.Forbidden;
    }
}
