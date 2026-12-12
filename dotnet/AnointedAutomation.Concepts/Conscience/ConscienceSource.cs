// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

// Edited by Takeria Thompson
// Stewarded by Alexander Fields

namespace AnointedAutomation.Concepts.Conscience
{
    /// <summary>
    /// The layer that reached a <see cref="ConscienceVerdict"/>. 0 is <see cref="Unknown"/>, so a reader
    /// always knows whether rules or judgment decided an action.
    /// </summary>
    public enum ConscienceSource
    {
        /// <summary>Not determined: no layer reached the verdict.</summary>
        Unknown = 0,

        /// <summary>
        /// The deterministic rules decided it, with no AI. The gate stamps this source on every result it
        /// returns, including a <see cref="ConscienceVerdict.NeedsJudgment"/> deferral, so a deferral is
        /// never mistaken for a verdict that judgment reached.
        /// </summary>
        Gate = 1,

        /// <summary>Judgment decided it, either a person's or the language layer's.</summary>
        Judgment = 2,
    }
}
