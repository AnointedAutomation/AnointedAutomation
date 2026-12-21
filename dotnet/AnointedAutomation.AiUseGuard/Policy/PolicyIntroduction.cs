// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

namespace AnointedAutomation.AiUseGuard.Policy
{
    /// <summary>Named inputs for PolicyText.</summary>
    public readonly struct PolicyIntroduction
    {
        /// <summary>The body under "Approved tools". Not null or blank.</summary>
        public required string ApprovedTools { get; init; }

        /// <summary>The body under "Data we never enter". Not null or blank.</summary>
        public required string DataWeNeverEnter { get; init; }

        /// <summary>The body under "Purpose". Not null or blank.</summary>
        public required string Purpose { get; init; }

        /// <summary>The body under "Scope". Not null or blank.</summary>
        public required string Scope { get; init; }
    }
}
