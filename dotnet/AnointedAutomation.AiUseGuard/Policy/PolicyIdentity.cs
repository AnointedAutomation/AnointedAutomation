// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;

namespace AnointedAutomation.AiUseGuard.Policy
{
    /// <summary>Named inputs for PolicyOptions.</summary>
    public readonly struct PolicyIdentity
    {
        /// <summary>The date the policy takes effect. The caller supplies it, so no clock is read.</summary>
        public required DateOnly EffectiveDate { get; init; }

        /// <summary>The organization the policy is for. Not null or blank.</summary>
        public required string OrganizationName { get; init; }

        /// <summary>The role that owns the policy and reviews it. Not null or blank.</summary>
        public required string OwnerRole { get; init; }
    }
}
