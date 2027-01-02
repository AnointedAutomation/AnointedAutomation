// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace AnointedAutomation.A11yAudit.Html
{

    /// <summary>One token of the source, with where it sits and, for a start tag, its raw text.</summary>
    internal sealed class HtmlToken
    {
        /// <summary>The attributes in source order, names in their source case.</summary>
        internal List<KeyValuePair<string, string>> Attributes { get; } = new List<KeyValuePair<string, string>>();

        /// <summary>The 1-based column of the token's first character.</summary>
        internal int Column { get; set; }

        /// <summary>What the token is.</summary>
        internal HtmlTokenKind Kind { get; set; }

        /// <summary>The 1-based line of the token's first character.</summary>
        internal int Line { get; set; }

        /// <summary>The lower-case tag name for a tag; an empty string for text.</summary>
        internal string Name { get; set; } = string.Empty;

        /// <summary>True when the start tag ended with <c>/&gt;</c>.</summary>
        internal bool SelfClosing { get; set; }

        /// <summary>The 0-based index of the token's first character in the source.</summary>
        internal int SourceIndex { get; set; }

        /// <summary>The raw source of a start tag, from <c>&lt;</c> to <c>&gt;</c>.</summary>
        internal string StartTagSource { get; set; } = string.Empty;

        /// <summary>The decoded text of a text token; an empty string otherwise.</summary>
        internal string Text { get; set; } = string.Empty;
    }
}
