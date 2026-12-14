// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

namespace AnointedAutomation.Agents.Terminal
{
    /// <summary>
    /// What a code review decided.
    /// </summary>
    public enum ReviewVerdictKind
    {
        /// <summary>The reviewer approved the commit.</summary>
        Approved,

        /// <summary>The reviewer asked for changes.</summary>
        ChangesRequested
    }

    /// <summary>
    /// One code review verdict read from a review body.
    /// </summary>
    /// <param name="Kind">Approved or changes requested.</param>
    /// <param name="Sha">The commit sha (7 to 40 lowercase hex characters) the review names in its <c>sha=</c> marker.</param>
    /// <param name="Body">The whole review body, so the findings can be passed on.</param>
    public sealed record ReviewVerdict(ReviewVerdictKind Kind, string Sha, string Body);
}
