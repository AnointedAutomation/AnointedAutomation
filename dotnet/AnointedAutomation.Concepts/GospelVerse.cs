// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

// Edited by Takeria Thompson
namespace AnointedAutomation.Concepts
{
    /// <summary>
    /// One verse of the gospel the creed states: a heading, the typed reference, and the New American
    /// Standard Bible, 1995 edition (NASB 1995) text, whole verses with no paraphrase.
    /// </summary>
    /// <param name="Heading">The short heading for the verse.</param>
    /// <param name="Reference">The typed reference.</param>
    /// <param name="Text">The verse text.</param>
    public sealed record GospelVerse(string Heading, ScriptureReference Reference, string Text);
}
