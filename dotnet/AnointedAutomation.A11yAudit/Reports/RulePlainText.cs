// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;

namespace AnointedAutomation.A11yAudit
{
    /// <summary>
    /// The one table of plain-language text per rule, written by us: what is wrong, why it matters to a real person,
    /// how a content editor fixes it in a CMS, and how hard that fix is. A rule id with no row falls back to the
    /// finding's own message and asks for a developer, so an imported rule never blocks a report.
    /// </summary>
    /// <remarks>
    /// Rows cover the native rules of #852 and #853, the crawler findings of #851 (<see cref="CrawlerIds"/>) and the
    /// axe-core ids that #854 names. Text targets about grade 8, which <c>ReadingLevelTests</c> checks.
    /// </remarks>
    internal static class RulePlainText
    {
        /// <summary>
        /// What the report says when a rule has no row: the finding's own message, this line for the person, and a
        /// request for the developer.
        /// </summary>
        internal const string UnknownWhyItMatters = "Some visitors may not be able to use this part of the page.";

        /// <summary>The fix the report gives when a rule has no row.</summary>
        internal const string UnknownHowToFix = "Ask your developer about this one.";

        /// <summary>The crawler finding ids of #851, in the order the report lists them.</summary>
        internal static readonly IReadOnlyList<string> CrawlerIds = Array.AsReadOnly(new string[]
        {
            "foreign-host",
            "page.not-html",
            "page.failed",
            "page.truncated",
            "robots.disallowed",
            "robots.unavailable"
        });

        /// <summary>The rows, keyed by rule id.</summary>
        private static readonly Dictionary<string, PlainText> Rows = CreateRows();

        /// <summary>Tells whether a rule id has a row.</summary>
        /// <param name="ruleId">The rule id to look up. Not null or blank.</param>
        /// <returns>True when the table has a row for it.</returns>
        /// <exception cref="ArgumentException">The id is null or blank.</exception>
        internal static bool Has(string ruleId)
        {
            if (string.IsNullOrWhiteSpace(ruleId))
            {
                throw new ArgumentException("A plain-language lookup needs a rule id.", nameof(ruleId));
            }

            return Rows.ContainsKey(ruleId);
        }

        /// <summary>
        /// Reads the plain-language row of a rule, or the fallback row when the table has none.
        /// </summary>
        /// <param name="ruleId">The rule id. Not null or blank.</param>
        /// <param name="fallbackWhatIsWrong">
        /// The finding's own message, used as what is wrong when the table has no row. Not null or blank.
        /// </param>
        /// <returns>The row for the report.</returns>
        /// <exception cref="ArgumentException">The id or the fallback is null or blank.</exception>
        internal static PlainText Get(string ruleId, string fallbackWhatIsWrong)
        {
            if (string.IsNullOrWhiteSpace(ruleId))
            {
                throw new ArgumentException("A plain-language lookup needs a rule id.", nameof(ruleId));
            }
            if (string.IsNullOrWhiteSpace(fallbackWhatIsWrong))
            {
                throw new ArgumentException("A plain-language lookup needs the finding message as a fallback.", nameof(fallbackWhatIsWrong));
            }

            PlainText? row;
            if (Rows.TryGetValue(ruleId, out row))
            {
                return row;
            }

            return new PlainText(ruleId, fallbackWhatIsWrong, UnknownWhyItMatters, UnknownHowToFix, FixEase.Medium);
        }

        /// <summary>Lists every row in rule id order, so the reading-level test reads the same text the report does.</summary>
        /// <returns>The rows, sorted by rule id ordinal.</returns>
        internal static IReadOnlyList<PlainText> All()
        {
            List<string> ids = new List<string>(Rows.Keys);
            ids.Sort(string.CompareOrdinal);

            List<PlainText> rows = new List<PlainText>(ids.Count);
            for (int i = 0; i < ids.Count; i++)
            {
                rows.Add(Rows[ids[i]]);
            }

            return rows.AsReadOnly();
        }

        /// <summary>Builds the table once.</summary>
        /// <returns>The rows, keyed by rule id.</returns>
        private static Dictionary<string, PlainText> CreateRows()
        {
            Dictionary<string, PlainText> rows = new Dictionary<string, PlainText>(StringComparer.Ordinal);

            // Text alternatives (#852).
            rows.Add("area-alt", new PlainText("area-alt",
                "A clickable area on an image map has no name.",
                "A person using a screen reader cannot tell what this part of the image does.",
                "In your page editor, open the image map and give every area a short Alt text.",
                FixEase.Easy));
            rows.Add("img-alt", new PlainText("img-alt",
                "This photo has no description.",
                "A person using a screen reader hears only \"image\", so they miss what the photo shows.",
                "In your page editor, click the photo, open its settings and type a short description in the Alt text box.",
                FixEase.Easy));
            rows.Add("input-image-alt", new PlainText("input-image-alt",
                "A picture button has no name.",
                "A person using a screen reader hears \"button\" and does not know what it does.",
                "In your page editor, open the picture button and fill in the Alternate text field.",
                FixEase.Easy));
            rows.Add("object-alt", new PlainText("object-alt",
                "A file or a moving picture on this page has no words for a screen reader.",
                "A person using a screen reader gets no idea what this part holds.",
                "In your page editor, open the file and type a short title or a few words about it.",
                FixEase.Medium));
            rows.Add("svg-img-alt", new PlainText("svg-img-alt",
                "A drawing on the page has no name.",
                "A person using a screen reader hears nothing where the drawing sits.",
                "Ask your developer to give the drawing a title and a label, or add a text version of it.",
                FixEase.Hard));

            // Names of links and buttons (#852).
            rows.Add("button-name", new PlainText("button-name",
                "A button has no text or label.",
                "A person using a screen reader hears \"button\" with no name and cannot use it.",
                "In your page editor, open the button and type its text, or a label when it shows only an icon.",
                FixEase.Easy));
            rows.Add("empty-link", new PlainText("empty-link",
                "A link has no text at all.",
                "A keyboard or screen reader user can land on it and hear nothing.",
                "In your page editor, delete the empty link or type text inside it.",
                FixEase.Easy));
            rows.Add("link-name", new PlainText("link-name",
                "A link has no text or label.",
                "A person using a screen reader hears \"link\" with no name and cannot tell where it goes.",
                "In your page editor, open the link and type text that says where it goes.",
                FixEase.Easy));

            // Forms (#852).
            rows.Add("form-label", new PlainText("form-label",
                "A form field has no label.",
                "A person using a screen reader cannot tell what to type in this field.",
                "In your page editor, open the form field and add a label that says what to enter.",
                FixEase.Easy));
            rows.Add("label-content-name-mismatch", new PlainText("label-content-name-mismatch",
                "A field label does not match the text the field shows.",
                "A person who speaks a command into their computer cannot start this control.",
                "In your page editor, make the label text match the text shown on the button or field.",
                FixEase.Medium));

            // Page title and language (#852).
            rows.Add("document-title", new PlainText("document-title",
                "The page has no title.",
                "A person using a screen reader hears the address instead of a page name, and browser tabs stay blank.",
                "In your page editor, open the page settings and fill in the page title.",
                FixEase.Easy));
            rows.Add("html-has-lang", new PlainText("html-has-lang",
                "The page does not say which language it is in.",
                "A person using a screen reader may hear the page in the wrong accent, so it is hard to follow.",
                "Ask your developer to set the page language in the site template.",
                FixEase.Hard));
            rows.Add("html-lang-valid", new PlainText("html-lang-valid",
                "The page language code is not a real language.",
                "A person using a screen reader cannot pick a voice, so the page reads in the wrong accent.",
                "Ask your developer to correct the language code in the site template.",
                FixEase.Hard));

            // Frames and ARIA (#852).
            rows.Add("frame-title", new PlainText("frame-title",
                "An embedded frame has no title.",
                "A person using a screen reader cannot tell what the frame holds before they enter it.",
                "In your page editor, open the embedded frame and give it a title, for example \"Our map\".",
                FixEase.Medium));
            rows.Add("aria-hidden-focusable", new PlainText("aria-hidden-focusable",
                "Part of the page is hidden but can still be reached with the keyboard.",
                "A keyboard user lands on something they cannot see and loses their place.",
                "Ask your developer to take this part out of the keyboard order.",
                FixEase.Hard));
            rows.Add("aria-required-attr", new PlainText("aria-required-attr",
                "A custom control is missing an attribute it must have.",
                "A person using a screen reader gets an incomplete control and cannot use it.",
                "Ask your developer to add the missing attribute.",
                FixEase.Hard));
            rows.Add("aria-valid-attr", new PlainText("aria-valid-attr",
                "A custom control uses an attribute that does not exist.",
                "A screen reader ignores the bad attribute, so the control loses its meaning.",
                "Ask your developer to fix the attribute name.",
                FixEase.Hard));
            rows.Add("aria-valid-attr-value", new PlainText("aria-valid-attr-value",
                "A custom control has an attribute value a screen reader cannot read.",
                "A screen reader user may not hear the state of the control, so they cannot use it.",
                "Ask your developer to correct the value.",
                FixEase.Hard));
            rows.Add("aria-allowed-role", new PlainText("aria-allowed-role",
                "A role is set on an element that cannot take it.",
                "A screen reader may announce the wrong thing, which confuses the visitor.",
                "Ask your developer to move the role to the right element.",
                FixEase.Hard));
            rows.Add("autocomplete-valid", new PlainText("autocomplete-valid",
                "A form field asks the browser for autofill help the wrong way.",
                "People who use autofill or voice entry cannot fill this field quickly.",
                "In your page editor, open the field and choose the right autofill value, such as Email.",
                FixEase.Medium));

            // Structure, navigation and WCAG 2.2 additions (#853).
            rows.Add("accessible-authentication", new PlainText("accessible-authentication",
                "A password field blocks a password manager or a paste.",
                "A person who cannot type easily cannot sign in.",
                "Ask your developer to allow paste and password managers on the sign-in form.",
                FixEase.Hard));
            rows.Add("blink", new PlainText("blink",
                "Part of the page blinks.",
                "Blinking text is hard to read and can cause a headache or a seizure.",
                "In your page editor, remove the blinking text.",
                FixEase.Easy));
            rows.Add("bypass", new PlainText("bypass",
                "The page has no way to skip the menu.",
                "A keyboard user must tab through every menu link to reach the content.",
                "Ask your developer to add a \"Skip to content\" link at the top of the page.",
                FixEase.Hard));
            rows.Add("consistent-help", new PlainText("consistent-help",
                "One page has a help or contact link and another page does not.",
                "A person who needs help finds it on one page and not on the next.",
                "In your page editor, add the same help or contact link to every page.",
                FixEase.Easy));
            rows.Add("duplicate-id", new PlainText("duplicate-id",
                "Two parts of the page have the same ID.",
                "A screen reader may read the wrong label for a field or a button.",
                "Ask your developer to make every ID unique.",
                FixEase.Hard));
            rows.Add("empty-heading", new PlainText("empty-heading",
                "A heading is empty.",
                "A screen reader user hears \"heading\" with no name and does not know what follows.",
                "In your page editor, type the heading text or change it to normal text.",
                FixEase.Easy));
            rows.Add("focus-not-obscured", new PlainText("focus-not-obscured",
                "A pop-up or banner can cover the part of the page a keyboard user is on.",
                "A keyboard user cannot see where they are on the page.",
                "Ask your developer to keep sticky banners away from the part in focus.",
                FixEase.Hard));
            rows.Add("heading-order", new PlainText("heading-order",
                "The headings jump a level, for example from Heading 2 to Heading 4.",
                "A person who moves by heading hears a list with gaps, so the page is hard to follow.",
                "In your page editor, change the level so each heading is one step below the one above it.",
                FixEase.Easy));
            rows.Add("landmark-one-main", new PlainText("landmark-one-main",
                "The page has no main area, or more than one.",
                "A screen reader user cannot jump straight to the page content.",
                "Ask your developer to wrap the page content in one main area.",
                FixEase.Hard));
            rows.Add("landmark-unique", new PlainText("landmark-unique",
                "Two page areas have the same name.",
                "A screen reader user cannot tell one area from the other.",
                "Ask your developer to give each area a different label.",
                FixEase.Hard));
            rows.Add("link-in-text-block", new PlainText("link-in-text-block",
                "A link inside a sentence looks like the text around it.",
                "A person with low vision may not see that it is a link.",
                "In your page editor, underline the link or put it on its own line.",
                FixEase.Easy));
            rows.Add("list", new PlainText("list",
                "A list has something inside it that is not a list item.",
                "A screen reader may read a different number of items than the page shows.",
                "In your page editor, put only list items inside a list.",
                FixEase.Medium));
            rows.Add("listitem", new PlainText("listitem",
                "A list item is not inside a list.",
                "A screen reader does not announce it as part of a list.",
                "In your page editor, move the item into a bullet or number list.",
                FixEase.Easy));
            rows.Add("marquee", new PlainText("marquee",
                "Text scrolls or moves on its own.",
                "A person with low vision cannot keep up with text that moves.",
                "In your page editor, remove the scrolling text and show it still.",
                FixEase.Easy));
            rows.Add("meta-refresh", new PlainText("meta-refresh",
                "The page reloads or moves on by itself.",
                "A person who reads slowly may lose the page before they finish.",
                "Ask your developer to remove the timer that reloads the page.",
                FixEase.Hard));
            rows.Add("meta-viewport", new PlainText("meta-viewport",
                "The page blocks zoom on a phone.",
                "A person with low vision cannot make the text bigger.",
                "Ask your developer to allow zoom in the page settings.",
                FixEase.Hard));
            rows.Add("page-has-heading-one", new PlainText("page-has-heading-one",
                "The page has no main heading.",
                "A screen reader user hears no name for the page content.",
                "In your page editor, set the main title of the page to Heading 1.",
                FixEase.Easy));
            rows.Add("redundant-entry", new PlainText("redundant-entry",
                "A form asks for the same information twice.",
                "A person who forgets things must type the same detail again.",
                "In your page editor, keep one field per detail or fill the second one in for the visitor.",
                FixEase.Medium));
            rows.Add("region", new PlainText("region",
                "Some text sits outside every page area.",
                "A screen reader user who jumps between areas will miss this text.",
                "In your page editor, move the text into the main area of the page.",
                FixEase.Medium));
            rows.Add("scope-attr-valid", new PlainText("scope-attr-valid",
                "A table header has a scope value that is not allowed.",
                "A screen reader may connect a cell to the wrong header.",
                "Ask your developer to set the header scope to row or column.",
                FixEase.Hard));
            rows.Add("skip-link-target", new PlainText("skip-link-target",
                "A skip link points to a place that does not exist.",
                "A keyboard user selects it and nothing happens.",
                "Ask your developer to point the skip link at the main content.",
                FixEase.Hard));
            rows.Add("table-caption", new PlainText("table-caption",
                "A table has no caption.",
                "A screen reader user hears an unnamed table, so they cannot tell what it holds.",
                "In your page editor, open the table settings and add a caption.",
                FixEase.Easy));
            rows.Add("tabindex", new PlainText("tabindex",
                "A part of the page is reached before its natural place in the tab order.",
                "A keyboard user is pulled out of order and loses track.",
                "Ask your developer to remove the number from the tab order setting.",
                FixEase.Hard));
            rows.Add("target-size", new PlainText("target-size",
                "A button or link is too small to tap.",
                "A person with a tremor or a large finger cannot hit it on a phone.",
                "In your page editor, make the button bigger or add space around it.",
                FixEase.Medium));
            rows.Add("td-headers-attr", new PlainText("td-headers-attr",
                "A table cell points to a header that is not in the table.",
                "A screen reader user cannot tell which column the cell belongs to.",
                "Ask your developer to point each cell at the right header in the table.",
                FixEase.Hard));
            rows.Add("th-has-data-cells", new PlainText("th-has-data-cells",
                "A table header has no cells under it.",
                "A screen reader user hears a header with nothing to describe.",
                "In your page editor, check the table rows and remove the empty column.",
                FixEase.Medium));

            // Crawler findings (#851): not WCAG rules, but a person still needs the words.
            rows.Add("foreign-host", new PlainText("foreign-host",
                "A page address on another website was left out of the check.",
                "Nobody checked this page, so problems on it are not in this report.",
                "Ask your developer if that page belongs on this site.",
                FixEase.Hard));
            rows.Add("page.failed", new PlainText("page.failed",
                "A page could not be opened.",
                "No one could read this page, so visitors cannot either.",
                "Ask your developer to fix the address or the server.",
                FixEase.Hard));
            rows.Add("page.not-html", new PlainText("page.not-html",
                "A file that is not a web page was left out of the check.",
                "Problems inside that file are not in this report.",
                "Open the file yourself and check it, for example a PDF.",
                FixEase.Medium));
            rows.Add("page.truncated", new PlainText("page.truncated",
                "A page was too long to read in full.",
                "Problems past the cut are not in this report.",
                "Ask your developer to split the page or raise the page size limit.",
                FixEase.Hard));
            rows.Add("robots.disallowed", new PlainText("robots.disallowed",
                "The robot rule file of the site keeps this page out of the check.",
                "Nobody checked this page, so problems on it are not in this report.",
                "Ask your developer to allow the check in the robot rule file.",
                FixEase.Hard));
            rows.Add("robots.unavailable", new PlainText("robots.unavailable",
                "The robot rule file could not be read, so no page was checked.",
                "The whole site is unchecked in this report.",
                "Ask your developer to fix or remove the robot rule file.",
                FixEase.Hard));

            // The ids the native rules of #852 and #853 report, which differ from the axe-core ids above.
            rows.Add("bypass-blocks", new PlainText("bypass-blocks",
                "The page has no way to skip the menu.",
                "A keyboard user must tab through every menu link to reach the content.",
                "Ask your developer to add a \"Skip to content\" link at the top of the page.",
                FixEase.Hard));
            rows.Add("form-control-label", new PlainText("form-control-label",
                "A form field has no label.",
                "A person using a screen reader cannot tell what to type in this field.",
                "In your page editor, open the form field and add a label that says what to enter.",
                FixEase.Easy));
            rows.Add("html-lang", new PlainText("html-lang",
                "The page does not say which language it is in.",
                "A person using a screen reader may hear the page in the wrong accent.",
                "Ask your developer to set the page language in the site template.",
                FixEase.Hard));
            rows.Add("landmark-main", new PlainText("landmark-main",
                "The page has no main area, or more than one.",
                "A screen reader user cannot jump straight to the page content.",
                "Ask your developer to wrap the page content in one main area.",
                FixEase.Hard));
            rows.Add("page-title", new PlainText("page-title",
                "The page has no title.",
                "A browser tab stays blank, and a screen reader has no page name.",
                "In your page editor, open the page settings and fill in the page title.",
                FixEase.Easy));
            rows.Add("svg-name", new PlainText("svg-name",
                "A drawing on the page has no name.",
                "A person using a screen reader hears nothing where the drawing sits.",
                "Ask your developer to give the drawing a title and a label.",
                FixEase.Hard));
            rows.Add("table-header-scope", new PlainText("table-header-scope",
                "A table header does not say which cells it covers.",
                "A screen reader user cannot tell which column or row a cell belongs to.",
                "In your page editor, set the header row or column on the table.",
                FixEase.Medium));

            return rows;
        }

        /// <summary>One rule's plain-language text and how hard its fix is.</summary>
        internal sealed class PlainText
        {
            /// <summary>Creates one row.</summary>
            /// <param name="ruleId">The rule id the row belongs to. Not null or blank.</param>
            /// <param name="whatIsWrong">What is wrong, in everyday language. Not null or blank.</param>
            /// <param name="whyItMatters">The one person the problem hurts. Not null or blank.</param>
            /// <param name="howToFix">The fix steps for a common CMS. Not null or blank.</param>
            /// <param name="ease">How hard the fix is. <see cref="FixEase.None"/> is rejected.</param>
            /// <exception cref="ArgumentException">A string is blank or the ease is undetermined.</exception>
            internal PlainText(string ruleId, string whatIsWrong, string whyItMatters, string howToFix, FixEase ease)
            {
                if (string.IsNullOrWhiteSpace(ruleId))
                {
                    throw new ArgumentException("A plain-language row needs its rule id.", nameof(ruleId));
                }
                if (string.IsNullOrWhiteSpace(whatIsWrong))
                {
                    throw new ArgumentException("A plain-language row needs its statement of the problem.", nameof(whatIsWrong));
                }
                if (string.IsNullOrWhiteSpace(whyItMatters))
                {
                    throw new ArgumentException("A plain-language row needs the person it affects.", nameof(whyItMatters));
                }
                if (string.IsNullOrWhiteSpace(howToFix))
                {
                    throw new ArgumentException("A plain-language row needs its fix steps.", nameof(howToFix));
                }
                if (ease == FixEase.None)
                {
                    throw new ArgumentException("A plain-language row needs a fix ease of Easy, Medium or Hard.", nameof(ease));
                }

                RuleId = ruleId;
                WhatIsWrong = whatIsWrong;
                WhyItMatters = whyItMatters;
                HowToFix = howToFix;
                this.ease = ease;
            }

            /// <summary>The rule id the row belongs to.</summary>
            internal string RuleId { get; }

            /// <summary>What is wrong, in everyday language.</summary>
            internal string WhatIsWrong { get; }

            /// <summary>The one person the problem hurts.</summary>
            internal string WhyItMatters { get; }

            /// <summary>The fix steps for a common CMS.</summary>
            internal string HowToFix { get; }

            /// <summary>How hard the fix is.</summary>
            internal FixEase ease { get; }
        }
    }
}
