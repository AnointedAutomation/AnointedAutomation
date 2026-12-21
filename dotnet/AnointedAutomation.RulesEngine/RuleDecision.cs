// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

namespace AnointedAutomation.RulesEngine
{
    /// <summary>
    /// The three-valued decision of a rule: true, false, or indeterminate because a fact was missing, null or of
    /// another type. An unknown fact is never coerced to false.
    /// </summary>
    public enum RuleDecision
    {
        /// <summary>The condition holds for the supplied facts.</summary>
        True,

        /// <summary>The condition does not hold for the supplied facts.</summary>
        False,

        /// <summary>A fact was missing, null or of another type, so the condition could not be decided.</summary>
        Indeterminate,
    }
}
