// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

// Edited by Takeria Thompson
// Stewarded by Alexander Fields

namespace AnointedAutomation.Concepts.Conscience
{
    /// <summary>
    /// The verdict a conscience layer returns for one described action. 0 is <see cref="Unknown"/>, a
    /// verdict no layer has reached; the deterministic gate sets <see cref="Allow"/>, <see cref="Block"/>
    /// or <see cref="NeedsJudgment"/>, and <see cref="Escalate"/> is for the language layer only.
    /// </summary>
    public enum ConscienceVerdict
    {
        /// <summary>Not determined: no layer has settled this action.</summary>
        Unknown = 0,

        /// <summary>The rules read the action as good.</summary>
        Allow = 1,

        /// <summary>The action breaks the charter or a catalogued sin.</summary>
        Block = 2,

        /// <summary>The rules cannot settle the action, so a person or the language layer must judge it.</summary>
        NeedsJudgment = 3,

        /// <summary>The action needs judgment and the person who owns it is named (set by the language layer).</summary>
        Escalate = 4,
    }
}
