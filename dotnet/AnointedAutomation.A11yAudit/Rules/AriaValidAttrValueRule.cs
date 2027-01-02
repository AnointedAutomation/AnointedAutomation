// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Globalization;
using AnointedAutomation.A11yAudit.Html;

namespace AnointedAutomation.A11yAudit.Rules
{

    /// <summary>WCAG 4.1.2: a WAI-ARIA value must be one its type allows, and an id it names must exist.</summary>
    internal sealed class AriaValidAttrValueRule : PageRuleBase
    {
        /// <summary>Creates the rule.</summary>
        internal AriaValidAttrValueRule()
            : base(
                "aria-valid-attr-value",
                new[] { "4.1.2" },
                A11yLevel.A,
                A11yImpact.Critical,
                "Use a value the attribute allows, and make each id it names exist on the page.",
                "https://www.w3.org/WAI/WCAG22/Understanding/name-role-value")
        {
        }

        /// <summary>Reports every known WAI-ARIA attribute whose value breaks its type.</summary>
        /// <param name="document">The parsed page.</param>
        /// <param name="context">The page being audited.</param>
        /// <returns>One finding per bad value.</returns>
        public override IReadOnlyList<A11yFinding> Evaluate(HtmlDocument document, PageContext context)
        {
            List<A11yFinding> findings = new List<A11yFinding>();
            for (int i = 0; i < document.AllElements.Count; i++)
            {
                HtmlElement element = document.AllElements[i];
                if (RuleSupport.IsHidden(element))
                {
                    continue;
                }

                IReadOnlyList<KeyValuePair<string, string>> attributes = element.Attributes;
                for (int a = 0; a < attributes.Count; a++)
                {
                    string name = attributes[a].Key.ToLowerInvariant();
                    if (!name.StartsWith("aria-", StringComparison.Ordinal) || !AriaTables.IsKnownAttribute(name))
                    {
                        continue;
                    }

                    string value = attributes[a].Value;
                    AriaValueKind kind = AriaTables.KindOf(name);
                    if (IsValid(kind, name, value, document))
                    {
                        continue;
                    }

                    findings.Add(RuleSupport.Failed(
                        Rule,
                        document,
                        context,
                        element,
                        "The value \"" + value.Trim() + "\" is not allowed for " + name + ". A screen reader misreads the element, so use a value its type allows."));
                }
            }

            return findings;
        }

        /// <summary>Tells whether a value shape accepts a boolean-style token.</summary>
        /// <param name="kind">The value shape.</param>
        /// <returns>True for boolean, tristate and boolean/undefined shapes.</returns>
        private static bool IsBooleanKind(AriaValueKind kind)
        {
            return kind == AriaValueKind.Boolean || kind == AriaValueKind.Tristate || kind == AriaValueKind.BooleanUndefined;
        }

        /// <summary>Tells whether a value is one the boolean, tristate or true/false/undefined attributes allow.</summary>
        /// <param name="kind">The value shape.</param>
        /// <param name="value">The trimmed value.</param>
        /// <returns>True when the value is allowed.</returns>
        private static bool IsBooleanValue(AriaValueKind kind, string value)
        {
            if (string.Equals(value, "true", StringComparison.OrdinalIgnoreCase)
                || string.Equals(value, "false", StringComparison.OrdinalIgnoreCase))
            {
                return true;
            }
            if (kind == AriaValueKind.Tristate)
            {
                return string.Equals(value, "mixed", StringComparison.OrdinalIgnoreCase);
            }
            if (kind == AriaValueKind.BooleanUndefined)
            {
                return string.Equals(value, "undefined", StringComparison.OrdinalIgnoreCase);
            }

            return false;
        }

        /// <summary>Tells whether every id of a space-separated list exists on the page.</summary>
        /// <param name="value">The trimmed list.</param>
        /// <param name="document">The page.</param>
        /// <returns>True when at least one id is listed and each one resolves.</returns>
        private static bool IsIdList(string value, HtmlDocument document)
        {
            string[] ids = value.Split(new[] { ' ', '\t', '\n', '\r' }, StringSplitOptions.RemoveEmptyEntries);
            if (ids.Length == 0)
            {
                return false;
            }
            for (int i = 0; i < ids.Length; i++)
            {
                if (document.GetElementById(ids[i]) == null)
                {
                    return false;
                }
            }

            return true;
        }

        /// <summary>Tells whether a value is one token the attribute allows.</summary>
        /// <param name="value">The trimmed value.</param>
        /// <param name="name">The attribute name.</param>
        /// <returns>True when the token is listed.</returns>
        private static bool IsToken(string value, string name)
        {
            IReadOnlyList<string> tokens = AriaTables.TokensOf(name);
            for (int i = 0; i < tokens.Count; i++)
            {
                if (string.Equals(tokens[i], value, StringComparison.OrdinalIgnoreCase))
                {
                    return true;
                }
            }

            return false;
        }

        /// <summary>Tells whether every token in a space-separated list is one the attribute allows.</summary>
        /// <param name="value">The trimmed list.</param>
        /// <param name="name">The attribute name.</param>
        /// <returns>True when at least one token is listed and each one is allowed.</returns>
        private static bool IsTokenList(string value, string name)
        {
            string[] parts = value.Split(new[] { ' ', '\t', '\n', '\r' }, StringSplitOptions.RemoveEmptyEntries);
            if (parts.Length == 0)
            {
                return false;
            }
            for (int i = 0; i < parts.Length; i++)
            {
                if (!IsToken(parts[i], name))
                {
                    return false;
                }
            }

            return true;
        }

        /// <summary>Tells whether a value fits the shape WAI-ARIA 1.2 gives the attribute.</summary>
        /// <param name="kind">The value shape.</param>
        /// <param name="name">The attribute name.</param>
        /// <param name="value">The attribute value.</param>
        /// <param name="document">The page, for id lookups.</param>
        /// <returns>True when the value is valid.</returns>
        private static bool IsValid(AriaValueKind kind, string name, string value, HtmlDocument document)
        {
            string trimmed = value.Trim();
            if (kind == AriaValueKind.String)
            {
                return true;
            }
            if (trimmed.Length == 0)
            {
                return false;
            }

            return ValidateByKind(kind, name, trimmed, document);
        }

        /// <summary>Tells whether a value names one element by id on the page.</summary>
        /// <param name="trimmed">The trimmed id value.</param>
        /// <param name="document">The page, for id lookup.</param>
        /// <returns>True when the value is one id and resolves to an element.</returns>
        private static bool IsValidIdReference(string trimmed, HtmlDocument document)
        {
            return trimmed.IndexOf(' ') < 0 && document.GetElementById(trimmed) != null;
        }

        /// <summary>Tells whether a value is a whole number.</summary>
        /// <param name="trimmed">The trimmed value.</param>
        /// <returns>True when the value parses as an invariant integer.</returns>
        private static bool IsValidInteger(string trimmed)
        {
            return int.TryParse(trimmed, NumberStyles.Integer, CultureInfo.InvariantCulture, out _);
        }

        /// <summary>Tells whether a value is a decimal number.</summary>
        /// <param name="trimmed">The trimmed value.</param>
        /// <returns>True when the value parses as an invariant floating-point number.</returns>
        private static bool IsValidNumber(string trimmed)
        {
            return double.TryParse(trimmed, NumberStyles.Float, CultureInfo.InvariantCulture, out _);
        }

        /// <summary>Checks a non-empty trimmed value against the shape WAI-ARIA 1.2 gives the attribute.</summary>
        /// <param name="kind">The value shape.</param>
        /// <param name="name">The attribute name.</param>
        /// <param name="trimmed">The trimmed value.</param>
        /// <param name="document">The page, for id lookups.</param>
        /// <returns>True when the value is valid for the shape.</returns>
        private static bool ValidateByKind(AriaValueKind kind, string name, string trimmed, HtmlDocument document)
        {
            if (IsBooleanKind(kind))
            {
                return IsBooleanValue(kind, trimmed);
            }
            if (kind == AriaValueKind.IdReference)
            {
                return IsValidIdReference(trimmed, document);
            }
            if (kind == AriaValueKind.IdReferenceList)
            {
                return IsIdList(trimmed, document);
            }
            if (kind == AriaValueKind.Integer)
            {
                return IsValidInteger(trimmed);
            }
            if (kind == AriaValueKind.Number)
            {
                return IsValidNumber(trimmed);
            }
            if (kind == AriaValueKind.Token)
            {
                return IsToken(trimmed, name);
            }
            if (kind == AriaValueKind.TokenList)
            {
                return IsTokenList(trimmed, name);
            }

            return false;
        }
    }
}
