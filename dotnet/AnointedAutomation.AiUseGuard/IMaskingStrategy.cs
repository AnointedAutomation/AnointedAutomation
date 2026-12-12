// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

namespace AnointedAutomation.AiUseGuard
{
    /// <summary>
    /// The replacement one masking kind writes for a detection: a fixed run of block characters, a category label, or
    /// a numbered placeholder that can be restored later. The engine asks the policy for the kind of a category and
    /// writes it with the strategy of that kind, so one contract covers all three.
    /// </summary>
    public interface IMaskingStrategy
    {
        /// <summary>Writes the replacement for one detection.</summary>
        /// <param name="detection">The detection to replace. Not null.</param>
        /// <returns>The text that replaces the detection.</returns>
        string Mask(Detection detection);
    }
}
