// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using AnointedAutomation.A11yAudit.Html;

namespace AnointedAutomation.A11yAudit.Rules
{
    /// <summary>The value shape WAI-ARIA 1.2 gives a state or property, so a static check knows what a value may be.</summary>
    internal enum AriaValueKind
    {
        /// <summary>Not determined.</summary>
        None = 0,

        /// <summary><c>true</c> or <c>false</c>.</summary>
        Boolean = 1,

        /// <summary><c>true</c>, <c>false</c> or <c>mixed</c>.</summary>
        Tristate = 2,

        /// <summary><c>true</c>, <c>false</c> or <c>undefined</c>.</summary>
        BooleanUndefined = 3,

        /// <summary>One id that must be in the page.</summary>
        IdReference = 4,

        /// <summary>A space-separated list of ids, each of which must be in the page.</summary>
        IdReferenceList = 5,

        /// <summary>A whole number.</summary>
        Integer = 6,

        /// <summary>A decimal number.</summary>
        Number = 7,

        /// <summary>Any string.</summary>
        String = 8,

        /// <summary>One token of a fixed list.</summary>
        Token = 9,

        /// <summary>A space-separated list of tokens of a fixed list.</summary>
        TokenList = 10
    }
}
