// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace AnointedAutomation.A11yAudit.Html
{
    /// <summary>What one token of the source is.</summary>
    internal enum HtmlTokenKind
    {
        /// <summary>A run of decoded text.</summary>
        Text,

        /// <summary>A start tag.</summary>
        StartTag,

        /// <summary>An end tag.</summary>
        EndTag,

        /// <summary>The end of the input.</summary>
        EndOfFile
    }
}
