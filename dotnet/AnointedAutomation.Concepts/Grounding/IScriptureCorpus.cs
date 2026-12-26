// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

// Edited by Takeria Thompson
// Stewarded by Alexander Fields
using System.Collections.Generic;

namespace AnointedAutomation.Concepts.ScriptureGrounding
{
    /// <summary>
    /// Licensed Scripture text supplied by the caller. The library bundles no Bible text for it and never reaches a
    /// network or a model through it.
    /// </summary>
    public interface IScriptureCorpus
    {
        /// <summary>
        /// Finds a loaded edition.
        /// </summary>
        /// <param name="code">The edition code.</param>
        /// <returns>The edition, or null when it is not loaded.</returns>
        CorpusEdition? FindEdition(string code);

        /// <summary>
        /// Finds the stored verses of a reference in one edition, in verse order; a range returns one entry per verse
        /// found.
        /// </summary>
        /// <param name="code">The edition code.</param>
        /// <param name="reference">The verse or range.</param>
        /// <returns>The verses found; empty when none exist.</returns>
        IReadOnlyList<CorpusVerse> FindVerses(string code, ScriptureReference reference);
    }
}
