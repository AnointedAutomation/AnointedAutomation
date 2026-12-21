// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Globalization;
using AnointedAutomation.A11yAudit.Html;

namespace AnointedAutomation.A11yAudit.Rules
{
    /// <summary>WCAG 2.2.1: a page must not reload itself on a timer short of twenty hours.</summary>
    internal sealed class MetaRefreshRule : PageRuleBase
    {
        /// <summary>The longest delay, in seconds, that WCAG allows before a page may move by itself.</summary>
        private const int LongestAutomaticDelay = 72000;

        /// <summary>Creates the rule.</summary>
        internal MetaRefreshRule()
            : base(
                "meta-refresh",
                new[] { "2.2.1" },
                A11yLevel.A,
                A11yImpact.Critical,
                "Remove the meta refresh tag, or give a person a way to turn the refresh off.",
                "https://www.w3.org/WAI/WCAG22/Understanding/timing-adjustable")
        {
        }

        /// <summary>Reports every timed meta refresh below 72000 seconds.</summary>
        /// <param name="document">The parsed page.</param>
        /// <param name="context">The page being audited.</param>
        /// <returns>One finding per timed refresh.</returns>
        public override IReadOnlyList<A11yFinding> Evaluate(HtmlDocument document, PageContext context)
        {
            List<A11yFinding> findings = new List<A11yFinding>();
            foreach (HtmlElement meta in Elements(document, "meta"))
            {
                string? httpEquiv = meta.GetAttribute("http-equiv");
                if (httpEquiv == null || !string.Equals(httpEquiv.Trim(), "refresh", StringComparison.OrdinalIgnoreCase))
                {
                    continue;
                }

                string? content = meta.GetAttribute("content");
                if (content == null)
                {
                    continue;
                }

                int seconds;
                if (!TryReadDelay(content, out seconds))
                {
                    continue;
                }

                if (seconds <= 0 || seconds >= LongestAutomaticDelay)
                {
                    continue;
                }

                findings.Add(RuleSupport.Failed(
                    Rule,
                    document,
                    context,
                    meta,
                    "This page reloads or moves by itself after " + seconds
                    + " seconds, so a person who reads slowly loses their place. Remove the refresh or let the person control it."));
            }

            return findings;
        }

        /// <summary>Reads the delay of a refresh content value.</summary>
        /// <param name="content">The content attribute, for example <c>30;url=/home</c>.</param>
        /// <param name="seconds">The delay in seconds.</param>
        /// <returns>True when the value starts with a whole number of seconds.</returns>
        private static bool TryReadDelay(string content, out int seconds)
        {
            seconds = 0;
            string trimmed = content.Trim();
            int end = 0;
            while (end < trimmed.Length && char.IsDigit(trimmed[end]))
            {
                end++;
            }

            if (end == 0)
            {
                return false;
            }

            return int.TryParse(
                trimmed.Substring(0, end),
                NumberStyles.Integer,
                CultureInfo.InvariantCulture,
                out seconds);
        }
    }

    /// <summary>WCAG 1.4.4: the viewport must let a person zoom the text.</summary>
    internal sealed class MetaViewportRule : PageRuleBase
    {
        /// <summary>The smallest maximum-scale WCAG accepts.</summary>
        private const double SmallestMaximumScale = 2;

        /// <summary>Creates the rule.</summary>
        internal MetaViewportRule()
            : base(
                "meta-viewport",
                new[] { "1.4.4" },
                A11yLevel.AA,
                A11yImpact.Critical,
                "Remove user-scalable=no and maximum-scale from the viewport tag, so a person can zoom the text.",
                "https://www.w3.org/WAI/WCAG22/Understanding/resize-text")
        {
        }

        /// <summary>Reports a viewport that blocks zoom or caps the scale below 2.</summary>
        /// <param name="document">The parsed page.</param>
        /// <param name="context">The page being audited.</param>
        /// <returns>One finding per blocking viewport tag.</returns>
        public override IReadOnlyList<A11yFinding> Evaluate(HtmlDocument document, PageContext context)
        {
            List<A11yFinding> findings = new List<A11yFinding>();
            foreach (HtmlElement meta in Elements(document, "meta"))
            {
                string? content = ViewportContent(meta);
                if (content == null)
                {
                    continue;
                }

                findings.AddRange(ViewportFindings(document, context, meta, content));
            }

            return findings;
        }

        /// <summary>Reads the content of a viewport meta tag.</summary>
        /// <param name="meta">The meta element to read.</param>
        /// <returns>The content value, or null when the element is not a viewport tag or has no content.</returns>
        private static string? ViewportContent(HtmlElement meta)
        {
            string? name = meta.GetAttribute("name");
            if (name == null || !string.Equals(name.Trim(), "viewport", StringComparison.OrdinalIgnoreCase))
            {
                return null;
            }

            return meta.GetAttribute("content");
        }

        /// <summary>Reports every zoom-blocking setting of one viewport tag.</summary>
        /// <param name="document">The parsed page.</param>
        /// <param name="context">The page being audited.</param>
        /// <param name="meta">The meta element.</param>
        /// <param name="content">The content attribute value.</param>
        /// <returns>One finding per blocking setting.</returns>
        private List<A11yFinding> ViewportFindings(HtmlDocument document, PageContext context, HtmlElement meta, string content)
        {
            List<A11yFinding> findings = new List<A11yFinding>();
            string[] parts = content.Split(',');
            for (int i = 0; i < parts.Length; i++)
            {
                string[] pair = parts[i].Split('=');
                if (pair.Length < 2)
                {
                    continue;
                }

                string key = pair[0].Trim().ToLowerInvariant();
                string value = pair[1].Trim();
                string? message = ViewportMessage(key, value);
                if (message != null)
                {
                    findings.Add(RuleSupport.Failed(Rule, document, context, meta, message));
                }
            }

            return findings;
        }

        /// <summary>Builds the message for a viewport setting that blocks zoom, if it does.</summary>
        /// <param name="key">The lower-case key.</param>
        /// <param name="value">The trimmed value.</param>
        /// <returns>The message, or null when the setting does not block zoom.</returns>
        private static string? ViewportMessage(string key, string value)
        {
            if (string.Equals(key, "user-scalable", StringComparison.Ordinal))
            {
                if (string.Equals(value, "no", StringComparison.OrdinalIgnoreCase)
                    || string.Equals(value, "0", StringComparison.Ordinal))
                {
                    return "The viewport tag blocks zoom with user-scalable=" + value
                        + ", so a person who needs larger text cannot enlarge it. Remove user-scalable.";
                }
                return null;
            }

            if (!string.Equals(key, "maximum-scale", StringComparison.Ordinal))
            {
                return null;
            }

            double scale;
            if (!double.TryParse(value, NumberStyles.Float, CultureInfo.InvariantCulture, out scale)
                || scale >= SmallestMaximumScale)
            {
                return null;
            }

            return "The viewport tag caps zoom at maximum-scale=" + value
                + ", below the 2 WCAG requires. Remove maximum-scale or raise it to 2 or more.";
        }
    }

    /// <summary>WCAG 2.2.2: content must not blink, because a person can control a blink no more than a camera can.</summary>
    internal sealed class BlinkRule : PageRuleBase
    {
        /// <summary>Creates the rule.</summary>
        internal BlinkRule()
            : base(
                "blink",
                new[] { "2.2.2" },
                A11yLevel.A,
                A11yImpact.Serious,
                "Remove the blink element; blink text cannot be paused or read.",
                "https://www.w3.org/WAI/WCAG22/Understanding/pause-stop-hide")
        {
        }

        /// <summary>Reports every blink element.</summary>
        /// <param name="document">The parsed page.</param>
        /// <param name="context">The page being audited.</param>
        /// <returns>One finding per blink element.</returns>
        public override IReadOnlyList<A11yFinding> Evaluate(HtmlDocument document, PageContext context)
        {
            List<A11yFinding> findings = new List<A11yFinding>();
            foreach (HtmlElement element in Elements(document, "blink"))
            {
                findings.Add(RuleSupport.Failed(
                    Rule,
                    document,
                    context,
                    element,
                    "This blink element flashes text, and a person cannot pause it. Remove the element."));
            }

            return findings;
        }
    }

    /// <summary>WCAG 2.2.2: content must not scroll by itself without a way to stop it.</summary>
    internal sealed class MarqueeRule : PageRuleBase
    {
        /// <summary>Creates the rule.</summary>
        internal MarqueeRule()
            : base(
                "marquee",
                new[] { "2.2.2" },
                A11yLevel.A,
                A11yImpact.Serious,
                "Remove the marquee element; moving text cannot be paused and is hard to read.",
                "https://www.w3.org/WAI/WCAG22/Understanding/pause-stop-hide")
        {
        }

        /// <summary>Reports every marquee element.</summary>
        /// <param name="document">The parsed page.</param>
        /// <param name="context">The page being audited.</param>
        /// <returns>One finding per marquee element.</returns>
        public override IReadOnlyList<A11yFinding> Evaluate(HtmlDocument document, PageContext context)
        {
            List<A11yFinding> findings = new List<A11yFinding>();
            foreach (HtmlElement element in Elements(document, "marquee"))
            {
                findings.Add(RuleSupport.Failed(
                    Rule,
                    document,
                    context,
                    element,
                    "This marquee element moves text on its own and offers no way to stop it. Remove the element."));
            }

            return findings;
        }
    }

    /// <summary>WCAG 2.4.3: a positive tabindex breaks the order of the keyboard, so a person loses their place.</summary>
    internal sealed class TabindexRule : PageRuleBase
    {
        /// <summary>Creates the rule.</summary>
        internal TabindexRule()
            : base(
                "tabindex",
                new[] { "2.4.3" },
                A11yLevel.A,
                A11yImpact.Serious,
                "Remove tabindex values above zero; use the natural order of the page, and tabindex=\"0\" or \"-1\" when you must.",
                "https://www.w3.org/WAI/WCAG22/Understanding/focus-order")
        {
        }

        /// <summary>Reports every element whose tabindex is a positive number.</summary>
        /// <param name="document">The parsed page.</param>
        /// <param name="context">The page being audited.</param>
        /// <returns>One finding per element with a positive tabindex.</returns>
        public override IReadOnlyList<A11yFinding> Evaluate(HtmlDocument document, PageContext context)
        {
            List<A11yFinding> findings = new List<A11yFinding>();
            for (int i = 0; i < document.AllElements.Count; i++)
            {
                HtmlElement element = document.AllElements[i];
                string? tabindex = element.GetAttribute("tabindex");
                if (tabindex == null || RuleSupport.IsHidden(element))
                {
                    continue;
                }

                int value;
                if (!int.TryParse(tabindex.Trim(), NumberStyles.Integer, CultureInfo.InvariantCulture, out value) || value <= 0)
                {
                    continue;
                }

                findings.Add(RuleSupport.Failed(
                    Rule,
                    document,
                    context,
                    element,
                    "This element has tabindex=\"" + value
                    + "\", so it jumps ahead of the other content in the keyboard order. Remove the positive value."));
            }

            return findings;
        }
    }

    /// <summary>
    /// WCAG 1.4.1: a link inside a block of text must not rely on color alone. HTML cannot see the rendered contrast of
    /// the link, so the rule asks a person to look when the underline is missing.
    /// </summary>
    internal sealed class LinkInTextBlockRule : PageRuleBase
    {
        /// <summary>Creates the rule.</summary>
        internal LinkInTextBlockRule()
            : base(
                "link-in-text-block",
                new[] { "1.4.1" },
                A11yLevel.A,
                A11yImpact.Minor,
                "Underline the link inside body text, or give it another cue besides color.",
                "https://www.w3.org/WAI/WCAG22/Understanding/use-of-color")
        {
        }

        /// <summary>Reports the first inline underline-free link inside a paragraph of other text.</summary>
        /// <param name="document">The parsed page.</param>
        /// <param name="context">The page being audited.</param>
        /// <returns>One needs-review finding, or none when every link is underlined or alone in its paragraph.</returns>
        public override IReadOnlyList<A11yFinding> Evaluate(HtmlDocument document, PageContext context)
        {
            List<A11yFinding> findings = new List<A11yFinding>();
            foreach (HtmlElement link in Elements(document, "a"))
            {
                HtmlElement? parent = link.Parent;
                if (parent == null || !string.Equals(parent.TagName, "p", StringComparison.Ordinal))
                {
                    continue;
                }

                string paragraphText = parent.TextContent();
                string linkText = link.TextContent();
                if (paragraphText.Length <= linkText.Length)
                {
                    continue;
                }

                string? decoration = InlineStyle.Value(link.GetAttribute("style"), "text-decoration");
                if (decoration != null && decoration.ToLowerInvariant().Contains("underline", StringComparison.Ordinal))
                {
                    continue;
                }

                findings.Add(RuleSupport.Review(
                    Rule,
                    context,
                    link,
                    "This link sits in a block of text without an underline, so the only cue may be color. Check that the link is easy to tell apart."));
                return findings;
            }

            return findings;
        }
    }

    /// <summary>
    /// WCAG 2.5.8: a target must be at least 24 by 24 CSS pixels. Only an inline size can be read, so a failure needs
    /// an inline pixel size below 24, and a size in another unit asks a person to look.
    /// </summary>
    internal sealed class TargetSizeRule : PageRuleBase
    {

        /// <summary>How many links side by side make a row of links a person must hit.</summary>
        private const int AdjacentLinkCount = 3;
        /// <summary>The smallest target WCAG accepts, in CSS pixels.</summary>
        private const int SmallestTarget = 24;

        /// <summary>Creates the rule.</summary>
        internal TargetSizeRule()
            : base(
                "target-size",
                new[] { "2.5.8" },
                A11yLevel.AA,
                A11yImpact.Serious,
                "Make every link and button at least 24 by 24 CSS pixels, with space around it.",
                "https://www.w3.org/WAI/WCAG22/Understanding/target-size-minimum")
        {
        }

        /// <summary>Reports an inline target smaller than 24 by 24 pixels, and asks a person to look at an unmeasurable one.</summary>
        /// <param name="document">The parsed page.</param>
        /// <param name="context">The page being audited.</param>
        /// <returns>One finding per target the rule can judge.</returns>
        public override IReadOnlyList<A11yFinding> Evaluate(HtmlDocument document, PageContext context)
        {
            List<A11yFinding> findings = new List<A11yFinding>();
            for (int i = 0; i < document.AllElements.Count; i++)
            {
                HtmlElement element = document.AllElements[i];
                if (!IsTarget(element) || RuleSupport.IsHidden(element))
                {
                    continue;
                }

                A11yFinding? finding = TargetFinding(document, context, element);
                if (finding != null)
                {
                    findings.Add(finding);
                }
            }

            return findings;
        }

        /// <summary>Tells whether an element names a button or link role.</summary>
        /// <param name="element">The element to read.</param>
        /// <returns>True when its role is button or link.</returns>
        private static bool HasButtonOrLinkRole(HtmlElement element)
        {
            string? role = element.GetAttribute("role");
            return role != null
                && (string.Equals(role.Trim(), "button", StringComparison.OrdinalIgnoreCase)
                    || string.Equals(role.Trim(), "link", StringComparison.OrdinalIgnoreCase));
        }

        /// <summary>Tells whether a link is one of three or more links side by side in a list.</summary>
        /// <param name="element">The link to test.</param>
        /// <returns>True when the parent holds at least three links.</returns>
        private static bool IsInLinkRow(HtmlElement element)
        {
            HtmlElement? parent = element.Parent;
            if (parent == null)
            {
                return false;
            }

            if (!string.Equals(parent.TagName, "li", StringComparison.Ordinal)
                && !string.Equals(parent.TagName, "ul", StringComparison.Ordinal)
                && !string.Equals(parent.TagName, "ol", StringComparison.Ordinal)
                && !string.Equals(parent.TagName, "menu", StringComparison.Ordinal))
            {
                return false;
            }

            int links = 0;
            Stack<HtmlElement> stack = new Stack<HtmlElement>();
            stack.Push(parent);
            while (stack.Count > 0)
            {
                HtmlElement current = stack.Pop();
                if (string.Equals(current.TagName, "a", StringComparison.Ordinal) && current.HasAttribute("href"))
                {
                    links++;
                }

                for (int i = 0; i < current.Children.Count; i++)
                {
                    stack.Push(current.Children[i]);
                }
            }

            return links >= AdjacentLinkCount;
        }

        /// <summary>Tells whether an element is a link or an area with an href.</summary>
        /// <param name="tag">The lower-case tag name.</param>
        /// <param name="element">The element to read.</param>
        /// <returns>True for an a or area element that has an href.</returns>
        private static bool IsLink(string tag, HtmlElement element)
        {
            return (string.Equals(tag, "a", StringComparison.Ordinal) || string.Equals(tag, "area", StringComparison.Ordinal))
                && element.HasAttribute("href");
        }

        /// <summary>Tells whether an element has a tag that is always a target.</summary>
        /// <param name="tag">The lower-case tag name.</param>
        /// <returns>True for button, select, textarea and summary.</returns>
        private static bool IsNativeTarget(string tag)
        {
            return string.Equals(tag, "button", StringComparison.Ordinal)
                || string.Equals(tag, "select", StringComparison.Ordinal)
                || string.Equals(tag, "textarea", StringComparison.Ordinal)
                || string.Equals(tag, "summary", StringComparison.Ordinal);
        }

        /// <summary>Tells whether an element is a target a person must hit.</summary>
        /// <param name="element">The element to read.</param>
        /// <returns>True for a link, a button, a form control, a summary and the button and link roles.</returns>
        private static bool IsTarget(HtmlElement element)
        {
            string tag = element.TagName;
            if (IsLink(tag, element))
            {
                return true;
            }

            if (IsNativeTarget(tag))
            {
                return true;
            }

            if (string.Equals(tag, "input", StringComparison.Ordinal))
            {
                return IsVisibleInput(element);
            }

            return HasButtonOrLinkRole(element);
        }

        /// <summary>Tells whether an input is not hidden.</summary>
        /// <param name="element">The input to read.</param>
        /// <returns>True when the input has no type or a type other than hidden.</returns>
        private static bool IsVisibleInput(HtmlElement element)
        {
            string? type = element.GetAttribute("type");
            return type == null || !string.Equals(type.Trim(), "hidden", StringComparison.OrdinalIgnoreCase);
        }

        /// <summary>Builds the message for an inline size below 24 pixels, if there is one.</summary>
        /// <param name="widthPixels">The inline width in pixels, when measurable.</param>
        /// <param name="heightPixels">The inline height in pixels, when measurable.</param>
        /// <returns>The message, or null when both readable sizes are 24 or more.</returns>
        private static string? SmallSizeMessage(int? widthPixels, int? heightPixels)
        {
            if (widthPixels != null && widthPixels < SmallestTarget)
            {
                return "This target is " + widthPixels
                    + " pixels wide, below the 24 WCAG requires. Make it at least 24 by 24 pixels.";
            }

            if (heightPixels != null && heightPixels < SmallestTarget)
            {
                return "This target is " + heightPixels
                    + " pixels tall, below the 24 WCAG requires. Make it at least 24 by 24 pixels.";
            }

            return null;
        }

        /// <summary>Judges one target element by its inline size and its place on the page.</summary>
        /// <param name="document">The parsed page.</param>
        /// <param name="context">The page being audited.</param>
        /// <param name="element">The target element.</param>
        /// <returns>The finding for the element, or null when the target passes or has a readable size of 24 or more.</returns>
        private A11yFinding? TargetFinding(HtmlDocument document, PageContext context, HtmlElement element)
        {
            string? style = element.GetAttribute("style");
            string? width = InlineStyle.Value(style, "width");
            string? height = InlineStyle.Value(style, "height");
            int? widthPixels = InlineStyle.PixelValue(width);
            int? heightPixels = InlineStyle.PixelValue(height);

            string? sizeMessage = SmallSizeMessage(widthPixels, heightPixels);
            if (sizeMessage != null)
            {
                return RuleSupport.Failed(Rule, document, context, element, sizeMessage);
            }

            if (InlineStyle.HasOtherUnit(width) || InlineStyle.HasOtherUnit(height))
            {
                return RuleSupport.Review(
                    Rule,
                    context,
                    element,
                    "This target is sized in a unit HTML cannot measure here. Check that it is at least 24 by 24 CSS pixels once the stylesheet applies.");
            }

            if (widthPixels != null || heightPixels != null)
            {
                return null;
            }

            if (IsInLinkRow(element))
            {
                return RuleSupport.Review(
                    Rule,
                    context,
                    element,
                    "This link sits in a row of links with no inline size. Check that each one is at least 24 by 24 CSS pixels.");
            }

            return null;
        }
    }

    /// <summary>
    /// WCAG 3.3.7: information a person already gave must not be asked for again. A static audit can only point at two
    /// fields that ask for the same thing, so it asks a person to look.
    /// </summary>
    internal sealed class RedundantEntryRule : PageRuleBase
    {
        /// <summary>Creates the rule.</summary>
        internal RedundantEntryRule()
            : base(
                "redundant-entry",
                new[] { "3.3.7" },
                A11yLevel.A,
                A11yImpact.Minor,
                "Do not ask for the same detail twice in one flow; carry it forward instead.",
                "https://www.w3.org/WAI/WCAG22/Understanding/redundant-entry")
        {
        }

        /// <summary>Reports each form field that repeats an autocomplete token or a name already used in its form.</summary>
        /// <param name="document">The parsed page.</param>
        /// <param name="context">The page being audited.</param>
        /// <returns>One needs-review finding per repeated field.</returns>
        public override IReadOnlyList<A11yFinding> Evaluate(HtmlDocument document, PageContext context)
        {
            List<A11yFinding> findings = new List<A11yFinding>();
            foreach (HtmlElement form in Elements(document, "form"))
            {
                HashSet<string> seen = new HashSet<string>(StringComparer.Ordinal);
                Stack<HtmlElement> stack = new Stack<HtmlElement>();
                stack.Push(form);
                while (stack.Count > 0)
                {
                    HtmlElement element = stack.Pop();
                    if (IsField(element))
                    {
                        string key = FieldKey(document, element);
                        if (key.Length > 0 && !seen.Add(key))
                        {
                            findings.Add(RuleSupport.Review(
                                Rule,
                                context,
                                element,
                                "This form asks for \"" + key
                                + "\" a second time. Check that a person does not have to type it again, or fill it in for them."));
                        }
                    }

                    for (int i = element.Children.Count - 1; i >= 0; i--)
                    {
                        stack.Push(element.Children[i]);
                    }
                }
            }

            return findings;
        }

        /// <summary>Reads the autocomplete token or the accessible name a field repeats.</summary>
        /// <param name="document">The page, for a label lookup.</param>
        /// <param name="element">The field to read.</param>
        /// <returns>The token or the name, or an empty string when the field names neither.</returns>
        private static string FieldKey(HtmlDocument document, HtmlElement element)
        {
            string? autocomplete = element.GetAttribute("autocomplete");
            if (autocomplete != null && autocomplete.Trim().Length > 0)
            {
                return autocomplete.Trim().ToLowerInvariant();
            }

            return AccessibleName.Compute(document, element).Name.ToLowerInvariant();
        }

        /// <summary>Tells whether an element is a form field.</summary>
        /// <param name="element">The element to read.</param>
        /// <returns>True for an input, a select and a textarea.</returns>
        private static bool IsField(HtmlElement element)
        {
            return string.Equals(element.TagName, "input", StringComparison.Ordinal)
                || string.Equals(element.TagName, "select", StringComparison.Ordinal)
                || string.Equals(element.TagName, "textarea", StringComparison.Ordinal);
        }
    }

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
                bool isPasswordInput = IsPasswordInput(input);
                if (!isPasswordInput && !IsOneTimeCodeField(input))
                {
                    continue;
                }

                A11yFinding? finding = AuthFinding(document, context, input, isPasswordInput);
                if (finding != null)
                {
                    findings.Add(finding);
                }
            }

            return findings;
        }

        /// <summary>Judges one authentication field for paste and autofill problems.</summary>
        /// <param name="document">The parsed page.</param>
        /// <param name="context">The page being audited.</param>
        /// <param name="input">The authentication field.</param>
        /// <param name="isPasswordInput">Whether the field is a password input.</param>
        /// <returns>The finding for the field, or null when it passes.</returns>
        private A11yFinding? AuthFinding(HtmlDocument document, PageContext context, HtmlElement input, bool isPasswordInput)
        {
            string? onPaste = input.GetAttribute("onpaste");
            if (onPaste != null && BlocksPaste(onPaste))
            {
                return RuleSupport.Failed(
                    Rule,
                    document,
                    context,
                    input,
                    "This field blocks paste, so a person who uses a password manager or a one-time code cannot fill it in. Remove the onpaste handler.");
            }

            if (!isPasswordInput)
            {
                return null;
            }

            string? autocomplete = input.GetAttribute("autocomplete");
            string value = autocomplete == null ? string.Empty : autocomplete.Trim();
            return AutocompleteFinding(document, context, input, value);
        }

        /// <summary>Judges the autocomplete token of a password field.</summary>
        /// <param name="document">The parsed page.</param>
        /// <param name="context">The page being audited.</param>
        /// <param name="input">The password field.</param>
        /// <param name="value">The trimmed autocomplete value.</param>
        /// <returns>The finding for the field, or null when the token is usable.</returns>
        private A11yFinding? AutocompleteFinding(HtmlDocument document, PageContext context, HtmlElement input, string value)
        {
            if (string.Equals(value, "off", StringComparison.OrdinalIgnoreCase))
            {
                return RuleSupport.Failed(
                    Rule,
                    document,
                    context,
                    input,
                    "This password field turns autofill off, so a password manager cannot fill it in. Use autocomplete=\"current-password\" or \"new-password\".");
            }

            if (value.Length == 0)
            {
                return RuleSupport.Review(
                    Rule,
                    context,
                    input,
                    "This password field has no autocomplete token, so a password manager may not fill it. Use autocomplete=\"current-password\" or \"new-password\".");
            }

            return null;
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

        /// <summary>Tells whether an input is a password field.</summary>
        /// <param name="input">The input to read.</param>
        /// <returns>True when its type is password.</returns>
        private static bool IsPasswordInput(HtmlElement input)
        {
            string? type = input.GetAttribute("type");
            return type != null && string.Equals(type.Trim(), "password", StringComparison.OrdinalIgnoreCase);
        }
    }

    /// <summary>
    /// WCAG 2.4.11: a focused element must not be hidden behind other content. A static audit sees only a fixed or
    /// sticky element, never whether it covers the focus, so it asks a person to look.
    /// </summary>
    internal sealed class FocusNotObscuredRule : PageRuleBase
    {
        /// <summary>Creates the rule.</summary>
        internal FocusNotObscuredRule()
            : base(
                "focus-not-obscured",
                new[] { "2.4.11" },
                A11yLevel.AA,
                A11yImpact.Moderate,
                "Make sure a bar that stays on screen does not hide the element with the keyboard focus.",
                "https://www.w3.org/WAI/WCAG22/Understanding/focus-not-obscured-minimum")
        {
        }

        /// <summary>Reports every element that the inline style keeps on screen.</summary>
        /// <param name="document">The parsed page.</param>
        /// <param name="context">The page being audited.</param>
        /// <returns>One needs-review finding per fixed or sticky element.</returns>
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

                string? position = InlineStyle.Value(element.GetAttribute("style"), "position");
                if (position == null)
                {
                    continue;
                }

                string value = position.Trim().ToLowerInvariant();
                if (!string.Equals(value, "fixed", StringComparison.Ordinal) && !string.Equals(value, "sticky", StringComparison.Ordinal))
                {
                    continue;
                }

                findings.Add(RuleSupport.Review(
                    Rule,
                    context,
                    element,
                    "This element stays on screen while the page scrolls. Check that it does not cover the element with the keyboard focus."));
            }

            return findings;
        }
    }

    /// <summary>
    /// WCAG 2.5.7: a drag action needs a single-pointer alternative. A static audit sees the draggable element, never
    /// the alternative, so it asks a person to look.
    /// </summary>
    internal sealed class DraggingMovementsRule : PageRuleBase
    {
        /// <summary>Creates the rule.</summary>
        internal DraggingMovementsRule()
            : base(
                "dragging-movements",
                new[] { "2.5.7" },
                A11yLevel.AA,
                A11yImpact.Moderate,
                "Offer a button or a menu beside a drag action, so a person can move the item without dragging.",
                "https://www.w3.org/WAI/WCAG22/Understanding/dragging-movements")
        {
        }

        /// <summary>Reports every element that a person drags.</summary>
        /// <param name="document">The parsed page.</param>
        /// <param name="context">The page being audited.</param>
        /// <returns>One needs-review finding per draggable element.</returns>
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

                string? draggable = element.GetAttribute("draggable");
                bool dragged = draggable != null && string.Equals(draggable.Trim(), "true", StringComparison.OrdinalIgnoreCase);
                if (!dragged && !element.HasAttribute("ondragstart"))
                {
                    continue;
                }

                findings.Add(RuleSupport.Review(
                    Rule,
                    context,
                    element,
                    "This element can be dragged. Check that a person who cannot drag can move it another way, such as a button or a menu."));
            }

            return findings;
        }
    }
}
