// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using AnointedAutomation.A11yAudit.Html;

namespace AnointedAutomation.A11yAudit.Rules
{
    /// <summary>
    /// The base of every page rule: it holds the rule's id, criteria, level, impact and help, so a rule class only
    /// writes <see cref="Evaluate"/> and cannot forget to declare a criterion.
    /// </summary>
    internal abstract class PageRuleBase : IA11yRule
    {
        /// <summary>Creates a page rule.</summary>
        /// <param name="id">The stable kebab-case id.</param>
        /// <param name="criteria">The WCAG 2.2 success criteria.</param>
        /// <param name="level">The conformance level.</param>
        /// <param name="impact">How much a failure blocks a person.</param>
        /// <param name="help">Plain-language explanation and fix.</param>
        /// <param name="helpUrl">The W3C Understanding page.</param>
        protected PageRuleBase(
            string id,
            IReadOnlyList<string> criteria,
            A11yLevel level,
            A11yImpact impact,
            string help,
            string helpUrl)
        {
            Rule = new A11yRule(id, criteria, level, impact, help, helpUrl);
        }

        /// <summary>The rule's metadata.</summary>
        public A11yRule Rule { get; }

        /// <summary>Evaluates the rule on one page.</summary>
        /// <param name="document">The parsed page.</param>
        /// <param name="context">The page URL and truncation flag.</param>
        /// <returns>One finding per failing element, in document order.</returns>
        public abstract IReadOnlyList<A11yFinding> Evaluate(HtmlDocument document, PageContext context);

        /// <summary>Finds every element of a tag, skipping hidden ones.</summary>
        /// <param name="document">The page to read.</param>
        /// <param name="tagName">The lower-case tag name.</param>
        /// <returns>The visible elements, in document order.</returns>
        protected static List<HtmlElement> Elements(HtmlDocument document, string tagName)
        {
            if (document == null)
            {
                throw new ArgumentNullException(nameof(document));
            }

            List<HtmlElement> found = new List<HtmlElement>();
            for (int i = 0; i < document.AllElements.Count; i++)
            {
                HtmlElement element = document.AllElements[i];
                if (string.Equals(element.TagName, tagName, StringComparison.Ordinal) && !RuleSupport.IsHidden(element))
                {
                    found.Add(element);
                }
            }

            return found;
        }
    }

    /// <summary>WCAG 1.1.1: an image must say what it shows, or say that it is decoration.</summary>
    internal sealed class ImgAltRule : PageRuleBase
    {
        /// <summary>Creates the rule.</summary>
        internal ImgAltRule()
            : base(
                "img-alt",
                new[] { "1.1.1" },
                A11yLevel.A,
                A11yImpact.Critical,
                "Describe the image in its alt text, or use alt=\"\" when it is decoration.",
                "https://www.w3.org/WAI/WCAG22/Understanding/non-text-content")
        {
        }

        /// <summary>
        /// Reports every image with no alt text, a whitespace-only alt or no name, and passes an image that carries an
        /// empty alt (decoration) or a presentation role.
        /// </summary>
        /// <param name="document">The parsed page.</param>
        /// <param name="context">The page being audited.</param>
        /// <returns>One finding per image.</returns>
        public override IReadOnlyList<A11yFinding> Evaluate(HtmlDocument document, PageContext context)
        {
            List<A11yFinding> findings = new List<A11yFinding>();
            foreach (HtmlElement image in Elements(document, "img"))
            {
                string? role = image.GetAttribute("role");
                if (role != null)
                {
                    string trimmedRole = role.Trim();
                    if (string.Equals(trimmedRole, "presentation", StringComparison.OrdinalIgnoreCase)
                        || string.Equals(trimmedRole, "none", StringComparison.OrdinalIgnoreCase))
                    {
                        continue;
                    }
                }

                string? alt = image.GetAttribute("alt");
                if (alt != null && (alt.Length == 0 || alt.Trim().Length > 0))
                {
                    continue;
                }

                string? src = image.GetAttribute("src");
                string message = "This image has no alt text"
                    + (string.IsNullOrWhiteSpace(src) ? string.Empty : " (" + Shorten(src!) + ")")
                    + ". Screen readers announce the file name or nothing at all.";
                findings.Add(RuleSupport.Failed(Rule, document, context, image, message));
            }

            return findings;
        }

        /// <summary>Cuts a URL to a readable length for a message.</summary>
        /// <param name="value">The URL.</param>
        /// <returns>The URL, cut to 80 characters.</returns>
        private static string Shorten(string value)
        {
            string trimmed = value.Trim();
            return trimmed.Length <= 80 ? trimmed : trimmed.Substring(0, 80);
        }
    }

    /// <summary>WCAG 1.1.1: an image button must have alt text, because the alt is its label.</summary>
    internal sealed class InputImageAltRule : PageRuleBase
    {
        /// <summary>Creates the rule.</summary>
        internal InputImageAltRule()
            : base(
                "input-image-alt",
                new[] { "1.1.1" },
                A11yLevel.A,
                A11yImpact.Critical,
                "Give the image button an alt text that says what the button does.",
                "https://www.w3.org/WAI/WCAG22/Understanding/non-text-content")
        {
        }

        /// <summary>Reports every <c>&lt;input type="image"&gt;</c> without an alt attribute.</summary>
        /// <param name="document">The parsed page.</param>
        /// <param name="context">The page being audited.</param>
        /// <returns>One finding per image button.</returns>
        public override IReadOnlyList<A11yFinding> Evaluate(HtmlDocument document, PageContext context)
        {
            List<A11yFinding> findings = new List<A11yFinding>();
            foreach (HtmlElement input in Elements(document, "input"))
            {
                string? type = input.GetAttribute("type");
                if (type == null || !string.Equals(type.Trim(), "image", StringComparison.OrdinalIgnoreCase))
                {
                    continue;
                }
                if (input.HasAttribute("alt") || input.HasAttribute("aria-label") || input.HasAttribute("aria-labelledby"))
                {
                    continue;
                }

                findings.Add(RuleSupport.Failed(
                    Rule,
                    document,
                    context,
                    input,
                    "This image button has no alt text, so it has no name. Add alt text that says what the button does."));
            }

            return findings;
        }
    }

    /// <summary>WCAG 1.1.1: an SVG that carries a role of img must have a name.</summary>
    internal sealed class SvgNameRule : PageRuleBase
    {
        /// <summary>Creates the rule.</summary>
        internal SvgNameRule()
            : base(
                "svg-name",
                new[] { "1.1.1" },
                A11yLevel.A,
                A11yImpact.Serious,
                "Give the image a <title> element or an aria-label, so a screen reader can read it.",
                "https://www.w3.org/WAI/WCAG22/Understanding/non-text-content")
        {
        }

        /// <summary>Reports every <c>svg</c> with an image role and no title, aria-label or aria-labelledby.</summary>
        /// <param name="document">The parsed page.</param>
        /// <param name="context">The page being audited.</param>
        /// <returns>One finding per unnamed image SVG.</returns>
        public override IReadOnlyList<A11yFinding> Evaluate(HtmlDocument document, PageContext context)
        {
            List<A11yFinding> findings = new List<A11yFinding>();
            foreach (HtmlElement svg in Elements(document, "svg"))
            {
                string? role = svg.GetAttribute("role");
                if (role == null || !string.Equals(role.Trim(), "img", StringComparison.OrdinalIgnoreCase))
                {
                    continue;
                }
                if (svg.HasAttribute("aria-label") || svg.HasAttribute("aria-labelledby"))
                {
                    continue;
                }

                bool hasTitle = false;
                for (int i = 0; i < svg.Children.Count; i++)
                {
                    if (string.Equals(svg.Children[i].TagName, "title", StringComparison.Ordinal))
                    {
                        hasTitle = true;
                        break;
                    }
                }
                if (hasTitle)
                {
                    continue;
                }

                findings.Add(RuleSupport.Failed(
                    Rule,
                    document,
                    context,
                    svg,
                    "This image SVG has no name. Add a <title> element or an aria-label that says what it shows."));
            }

            return findings;
        }
    }

    /// <summary>WCAG 4.1.2: a frame must have a title, so its purpose is announced.</summary>
    internal sealed class FrameTitleRule : PageRuleBase
    {
        /// <summary>Creates the rule.</summary>
        internal FrameTitleRule()
            : base(
                "frame-title",
                new[] { "4.1.2" },
                A11yLevel.A,
                A11yImpact.Serious,
                "Give the iframe a title attribute that names what it shows.",
                "https://www.w3.org/WAI/WCAG22/Understanding/name-role-value")
        {
        }

        /// <summary>Reports every <c>iframe</c> without a title.</summary>
        /// <param name="document">The parsed page.</param>
        /// <param name="context">The page being audited.</param>
        /// <returns>One finding per untitled frame.</returns>
        public override IReadOnlyList<A11yFinding> Evaluate(HtmlDocument document, PageContext context)
        {
            List<A11yFinding> findings = new List<A11yFinding>();
            foreach (HtmlElement frame in Elements(document, "iframe"))
            {
                string? title = frame.GetAttribute("title");
                if (title != null && title.Trim().Length > 0)
                {
                    continue;
                }

                findings.Add(RuleSupport.Failed(
                    Rule,
                    document,
                    context,
                    frame,
                    "This frame has no title, so a screen reader cannot say what it is. Add a title attribute."));
            }

            return findings;
        }
    }

    /// <summary>WCAG 4.1.2: a button must have a name a screen reader can read.</summary>
    internal sealed class ButtonNameRule : PageRuleBase
    {
        /// <summary>Creates the rule.</summary>
        internal ButtonNameRule()
            : base(
                "button-name",
                new[] { "4.1.2" },
                A11yLevel.A,
                A11yImpact.Critical,
                "Put text inside the button, or give it an aria-label.",
                "https://www.w3.org/WAI/WCAG22/Understanding/name-role-value")
        {
        }

        /// <summary>Reports every button with no text, aria-label, labelled-by, title or named image inside.</summary>
        /// <param name="document">The parsed page.</param>
        /// <param name="context">The page being audited.</param>
        /// <returns>One finding per unnamed button.</returns>
        public override IReadOnlyList<A11yFinding> Evaluate(HtmlDocument document, PageContext context)
        {
            List<A11yFinding> findings = new List<A11yFinding>();
            foreach (HtmlElement button in Elements(document, "button"))
            {
                if (AccessibleName.Compute(document, button).Name.Length > 0)
                {
                    continue;
                }

                findings.Add(RuleSupport.Failed(
                    Rule,
                    document,
                    context,
                    button,
                    "This button has no name, so a screen reader reads \"button\" and nothing else. Add text or an aria-label."));
            }

            return findings;
        }
    }

    /// <summary>WCAG 2.4.4: a link must say where it goes, also when it is only an image.</summary>
    internal sealed class LinkNameRule : PageRuleBase
    {
        /// <summary>Creates the rule.</summary>
        internal LinkNameRule()
            : base(
                "link-name",
                new[] { "2.4.4", "4.1.2" },
                A11yLevel.A,
                A11yImpact.Serious,
                "Put text inside the link, or give it an aria-label, and give an image link alt text.",
                "https://www.w3.org/WAI/WCAG22/Understanding/link-purpose-in-context")
        {
        }

        /// <summary>Reports every link with an href and no name.</summary>
        /// <param name="document">The parsed page.</param>
        /// <param name="context">The page being audited.</param>
        /// <returns>One finding per unnamed link.</returns>
        public override IReadOnlyList<A11yFinding> Evaluate(HtmlDocument document, PageContext context)
        {
            List<A11yFinding> findings = new List<A11yFinding>();
            foreach (HtmlElement link in Elements(document, "a"))
            {
                if (!link.HasAttribute("href"))
                {
                    continue;
                }
                if (AccessibleName.Compute(document, link).Name.Length > 0)
                {
                    continue;
                }

                findings.Add(RuleSupport.Failed(
                    Rule,
                    document,
                    context,
                    link,
                    "This link has no name, so a screen reader cannot say where it goes. Add link text or an aria-label."));
            }

            return findings;
        }
    }

    /// <summary>WCAG 1.3.1, 3.3.2 and 4.1.2: a form control must have a label that says what to enter.</summary>
    internal sealed class FormControlLabelRule : PageRuleBase
    {
        /// <summary>Creates the rule.</summary>
        internal FormControlLabelRule()
            : base(
                "form-control-label",
                new[] { "1.3.1", "3.3.2", "4.1.2" },
                A11yLevel.A,
                A11yImpact.Critical,
                "Give the field a <label for> that names it, or an aria-label.",
                "https://www.w3.org/WAI/WCAG22/Understanding/labels-or-instructions")
        {
        }

        /// <summary>Reports every input, select and textarea that needs a label and has none.</summary>
        /// <param name="document">The parsed page.</param>
        /// <param name="context">The page being audited.</param>
        /// <returns>One finding per unlabelled control.</returns>
        public override IReadOnlyList<A11yFinding> Evaluate(HtmlDocument document, PageContext context)
        {
            List<A11yFinding> findings = new List<A11yFinding>();
            for (int i = 0; i < document.AllElements.Count; i++)
            {
                HtmlElement element = document.AllElements[i];
                if (!RuleSupport.NeedsLabel(element) || RuleSupport.IsHidden(element)
                    || AccessibleName.Compute(document, element).Name.Length > 0)
                {
                    continue;
                }

                findings.Add(RuleSupport.Failed(
                    Rule,
                    document,
                    context,
                    element,
                    "This form field has no label, so a screen reader does not say what to type. Add a <label for> or an aria-label."));
            }

            return findings;
        }
    }

    /// <summary>WCAG 3.1.1: the page must say which language it is written in.</summary>
    internal sealed class HtmlLangRule : PageRuleBase
    {
        /// <summary>Creates the rule.</summary>
        internal HtmlLangRule()
            : base(
                "html-lang",
                new[] { "3.1.1" },
                A11yLevel.A,
                A11yImpact.Serious,
                "Set the page language, for example <html lang=\"en\">.",
                "https://www.w3.org/WAI/WCAG22/Understanding/language-of-page")
        {
        }

        /// <summary>Reports a missing, blank or malformed <c>lang</c> on the root element.</summary>
        /// <param name="document">The parsed page.</param>
        /// <param name="context">The page being audited.</param>
        /// <returns>One finding when the language is unusable, otherwise none.</returns>
        public override IReadOnlyList<A11yFinding> Evaluate(HtmlDocument document, PageContext context)
        {
            List<A11yFinding> findings = new List<A11yFinding>();
            HtmlElement? html = null;
            for (int i = 0; i < document.AllElements.Count; i++)
            {
                if (string.Equals(document.AllElements[i].TagName, "html", StringComparison.Ordinal))
                {
                    html = document.AllElements[i];
                    break;
                }
            }

            HtmlElement target = html == null ? document.Root : html;
            string? lang = target.GetAttribute("lang");
            if (lang != null && IsLanguageTag(lang))
            {
                return findings;
            }

            string message = lang == null
                ? "The page does not say which language it is in. Add lang to the <html> element, for example lang=\"en\"."
                : "The lang value \"" + lang.Trim() + "\" is not a language tag such as \"en\" or \"en-GB\".";
            findings.Add(RuleSupport.Failed(Rule, document, context, target, message));
            return findings;
        }

        /// <summary>Tells whether a value looks like a BCP 47 language tag.</summary>
        /// <param name="value">The <c>lang</c> value.</param>
        /// <returns>True for two or three letters, then optional subtags of one to eight letters or digits.</returns>
        private static bool IsLanguageTag(string value)
        {
            string trimmed = value.Trim();
            if (trimmed.Length < 2)
            {
                return false;
            }

            string[] parts = trimmed.Split('-');
            for (int i = 0; i < parts.Length; i++)
            {
                string part = parts[i];
                if (part.Length < 1 || part.Length > 8)
                {
                    return false;
                }
                for (int c = 0; c < part.Length; c++)
                {
                    if (!char.IsLetterOrDigit(part[c]))
                    {
                        return false;
                    }
                }
            }

            return parts[0].Length == 2 || parts[0].Length == 3;
        }
    }

    /// <summary>WCAG 2.4.2: the page must have a title that says what it is.</summary>
    internal sealed class PageTitleRule : PageRuleBase
    {
        /// <summary>Creates the rule.</summary>
        internal PageTitleRule()
            : base(
                "page-title",
                new[] { "2.4.2" },
                A11yLevel.A,
                A11yImpact.Serious,
                "Give the page a <title> that names it, for example <title>Contact us</title>.",
                "https://www.w3.org/WAI/WCAG22/Understanding/page-titled")
        {
        }

        /// <summary>Reports a missing or blank <c>title</c>.</summary>
        /// <param name="document">The parsed page.</param>
        /// <param name="context">The page being audited.</param>
        /// <returns>One finding when the page has no usable title.</returns>
        public override IReadOnlyList<A11yFinding> Evaluate(HtmlDocument document, PageContext context)
        {
            List<A11yFinding> findings = new List<A11yFinding>();
            HtmlElement? title = null;
            for (int i = 0; i < document.AllElements.Count; i++)
            {
                if (string.Equals(document.AllElements[i].TagName, "title", StringComparison.Ordinal))
                {
                    title = document.AllElements[i];
                    break;
                }
            }

            if (title != null && title.TextContent().Length > 0)
            {
                return findings;
            }

            HtmlElement target = title == null ? document.Root : title;
            string message = title == null
                ? "The page has no <title>. Screen readers and browser tabs show nothing for it."
                : "The page has an empty <title>. Screen readers and browser tabs show nothing for it.";
            findings.Add(RuleSupport.Failed(Rule, document, context, target, message));
            return findings;
        }
    }
}
