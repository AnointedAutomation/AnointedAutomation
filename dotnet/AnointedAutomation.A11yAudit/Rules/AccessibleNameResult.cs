// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using AnointedAutomation.A11yAudit.Html;

namespace AnointedAutomation.A11yAudit.Rules
{
    /// <summary>The accessible name of an element, and whether a page template may still fill it in.</summary>
    internal sealed class AccessibleNameResult
    {
        /// <summary>Creates a result.</summary>
        /// <param name="name">The name, trimmed and with its whitespace collapsed.</param>
        /// <param name="dynamic">True when the name may come from a template the parser cannot run.</param>
        internal AccessibleNameResult(string name, bool dynamic)
        {
            Name = name;
            this.dynamic = dynamic;
        }

        /// <summary>True when the element or a label it names looks like a template, so a person must check it.</summary>
        internal bool dynamic { get; }

        /// <summary>The name, or an empty string when the element has none.</summary>
        internal string Name { get; }
    }
}
