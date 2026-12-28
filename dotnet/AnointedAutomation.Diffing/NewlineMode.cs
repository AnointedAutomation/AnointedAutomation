// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

namespace AnointedAutomation.Diffing
{
    /// <summary>
    /// How line breaks are treated when splitting text into lines for a text diff.
    /// </summary>
    public enum NewlineMode
    {
        /// <summary>No newline mode is set.</summary>
        None = 0,

        /// <summary>Treats <c>\r\n</c> and <c>\r</c> as <c>\n</c> so the same document compares equal either way.</summary>
        Normalize,

        /// <summary>Splits on <c>\n</c> only and keeps <c>\r</c> inside line text.</summary>
        Exact,
    }
}
