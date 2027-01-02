// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Globalization;
using AnointedAutomation.A11yAudit.Html;

using static AnointedAutomation.A11yAudit.Rules.FormElements;

namespace AnointedAutomation.A11yAudit.Rules
{

    /// <summary>
    /// WCAG 3.3.8: a person must be able to use a password manager or paste a code. The rule fails a field that blocks
    /// autofill or paste, and asks a person to look at a password field without an autocomplete token.
    /// </summary>
    internal sealed class AccessibleAuthenticationRule : PageRuleBase
    {
        /// <summary>Creates the rule.</summary>
        internal AccessibleAuthenticationRule()
            : base(
                "accessible-authentication",
                new[] { "3.3.8" },
                A11yLevel.AA,
                A11yImpact.Serious,
                "Let the browser fill in the password: use autocomplete=\"current-password\" or \"new-password\", and do not block paste.",
                "https://www.w3.org/WAI/WCAG22/Understanding/accessible-authentication-minimum")
        {
        }

        /// <summary>Reports a password field that blocks autofill or paste, and asks a person to look at one with no token.</summary>
        /// <param name="document">The parsed page.</param>
        /// <param name="context">The page being audited.</param>
        /// <returns>One finding per authentication field.</returns>
        public override IReadOnlyList<A11yFinding> Evaluate(HtmlDocument document, PageContext context)
        {
            List<A11yFinding> findings = new List<A11yFinding>();
            foreach (HtmlElement input in Elements(document, "input"))
            {
                string? type = input.GetAttribute("type");
                bool isPasswordInput = type != null && string.Equals(type.Trim(), "password", StringComparison.OrdinalIgnoreCase);
                bool oneTimeCode = IsOneTimeCodeField(input);
                if (!isPasswordInput && !oneTimeCode)
                {
                    continue;
                }

                string? onPaste = input.GetAttribute("onpaste");
                if (onPaste != null && BlocksPaste(onPaste))
                {
                    findings.Add(RuleSupport.Failed(
                        Rule,
                        document,
                        context,
                        input,
                        "This field blocks paste, so a person who uses a password manager or a one-time code cannot fill it in. Remove the onpaste handler."));
                    continue;
                }

                if (!isPasswordInput)
                {
                    continue;
                }

                CheckAutocomplete(input, document, context, findings);
            }

            return findings;
        }

        /// <summary>Tells whether a paste handler stops the paste.</summary>
        /// <param name="onPaste">The onpaste attribute value.</param>
        /// <returns>True when the handler returns false or calls preventDefault.</returns>
        private static bool BlocksPaste(string onPaste)
        {
            string lowered = onPaste.ToLowerInvariant();
            return lowered.Contains("return false", StringComparison.Ordinal)
                || lowered.Contains("preventdefault", StringComparison.Ordinal);
        }

        private void CheckAutocomplete(HtmlElement input, HtmlDocument document, PageContext context, List<A11yFinding> findings)
        {
            string? autocomplete = input.GetAttribute("autocomplete");
            string value = autocomplete == null ? string.Empty : autocomplete.Trim();
            if (string.Equals(value, "off", StringComparison.OrdinalIgnoreCase))
            {
                findings.Add(RuleSupport.Failed(
                    Rule,
                    document,
                    context,
                    input,
                    "This password field turns autofill off, so a password manager cannot fill it in. Use autocomplete=\"current-password\" or \"new-password\"."));
                return;
            }

            if (value.Length == 0)
            {
                findings.Add(RuleSupport.Review(
                    Rule,
                    context,
                    input,
                    "This password field has no autocomplete token, so a password manager may not fill it. Use autocomplete=\"current-password\" or \"new-password\"."));
            }
        }

        /// <summary>Tells whether a field calls itself a one-time code field.</summary>
        /// <param name="input">The field to read.</param>
        /// <returns>True when its autocomplete token is <c>one-time-code</c>.</returns>
        private static bool IsOneTimeCodeField(HtmlElement input)
        {
            string? autocomplete = input.GetAttribute("autocomplete");
            if (autocomplete == null)
            {
                return false;
            }

            string[] tokens = autocomplete.Trim().Split(new[] { ' ', '\t' }, StringSplitOptions.RemoveEmptyEntries);
            for (int i = 0; i < tokens.Length; i++)
            {
                if (string.Equals(tokens[i], "one-time-code", StringComparison.OrdinalIgnoreCase))
                {
                    return true;
                }
            }

            return false;
        }
    }
}
