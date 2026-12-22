// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using AnointedAutomation.A11yAudit.Html;
using System;
using System.Collections.Generic;
using System.Text;

namespace AnointedAutomation.A11yAudit.Rules
{
    internal static class FormElements
    {
        /// <summary>Tells whether an element is a form control that can carry an autofill name.</summary>
        /// <param name="element">The element to read.</param>
        /// <returns>True for an input, a select or a textarea.</returns>
        internal static bool IsField(HtmlElement element)
        {
            return string.Equals(element.TagName, "input", StringComparison.Ordinal)
                || string.Equals(element.TagName, "select", StringComparison.Ordinal)
                || string.Equals(element.TagName, "textarea", StringComparison.Ordinal);
        }
    }
}
