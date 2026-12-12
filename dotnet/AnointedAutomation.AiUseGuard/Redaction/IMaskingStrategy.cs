// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

namespace AnointedAutomation.AiUseGuard.Redaction
{
    /// <summary>
    /// The replacement one mask style writes for a match: a fixed run of block characters, a category label, or a
    /// numbered placeholder that can be restored later.
    /// </summary>
    internal interface IMaskingStrategy
    {
        /// <summary>Writes the replacement for one match.</summary>
        /// <param name="match">The match to replace. Not null.</param>
        /// <returns>The text that replaces the match.</returns>
        string Mask(RedactionMatch match);
    }
}
