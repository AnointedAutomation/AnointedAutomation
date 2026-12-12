// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

// Edited by Takeria Thompson
// Stewarded by Alexander Fields

namespace AnointedAutomation.Concepts.Conscience
{
    /// <summary>
    /// One Scripture of the conscience charter: the typed reference and the text, the King James Version
    /// for 1 Corinthians 13 and John 3:16 (public domain).
    /// </summary>
    /// <param name="Reference">The typed reference.</param>
    /// <param name="Text">The verse text.</param>
    public sealed record CharterVerse(ScriptureReference Reference, string Text);
}
