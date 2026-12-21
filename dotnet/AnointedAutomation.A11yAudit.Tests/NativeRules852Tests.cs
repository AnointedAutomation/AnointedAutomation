// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using AnointedAutomation.A11yAudit;
using AnointedAutomation.A11yAudit.Html;
using AnointedAutomation.A11yAudit.Rules;
using AnointedAutomation.Optimization.Logging;
using Xunit;

namespace AnointedAutomation.A11yAudit.Tests
{
    /// <summary>
    /// Covers #852: the text alternative, form name, language, title and static ARIA rules, the accessible-name helper
    /// they share, and the finding order. Each test names the rule it proves.
    /// </summary>
    public class NativeRules852Tests
    {
        /// <summary>The page URL every test reports, so no test depends on the network.</summary>
        private const string PageUrl = "https://example.org/rules";

        /// <summary>Proves an area with alt passes and one without a name fails.</summary>
        [Fact]
        public void AreaAltRule_NoAlt_Fails()
        {
            Assert.Single(Findings(
                "area-alt",
                "<html lang=\"en\"><head><title>T</title></head><body><map name=\"m\">"
                + "<area shape=\"rect\" coords=\"0,0,1,1\" href=\"/a\"></map></body></html>"));
            Assert.Empty(Findings(
                "area-alt",
                "<html lang=\"en\"><head><title>T</title></head><body><map name=\"m\">"
                + "<area shape=\"rect\" coords=\"0,0,1,1\" href=\"/a\" alt=\"Give\"></map></body></html>"));
        }

        /// <summary>Proves a role ARIA in HTML forbids fails, and one it allows passes.</summary>
        [Fact]
        public void AriaAllowedRole_ForeignRole_Fails()
        {
            Assert.Single(Findings(
                "aria-allowed-role",
                "<html lang=\"en\"><head><title>T</title></head><body><h1 role=\"main\">T</h1></body></html>"));
            Assert.Empty(Findings(
                "aria-allowed-role",
                "<html lang=\"en\"><head><title>T</title></head><body><nav role=\"navigation\"><a href=\"/\">H</a></nav></body></html>"));
        }

        /// <summary>Proves a focusable link inside an aria-hidden subtree is reported by the ARIA rule.</summary>
        [Fact]
        public void AriaHiddenFocusable_FocusableInsideAriaHidden_Fails()
        {
            IReadOnlyList<A11yFinding> findings = Findings(
                "aria-hidden-focusable",
                "<html lang=\"en\"><head><title>T</title></head><body>"
                + "<div aria-hidden=\"true\"><a href=\"/help\">Help</a></div></body></html>");

            Assert.Equal(A11yStatus.Failed, Assert.Single(findings).status);
        }

        /// <summary>Proves a link taken out of the tab order inside an aria-hidden subtree passes.</summary>
        [Fact]
        public void AriaHiddenFocusable_TabindexMinusOne_Passes()
        {
            IReadOnlyList<A11yFinding> findings = Findings(
                "aria-hidden-focusable",
                "<html lang=\"en\"><head><title>T</title></head><body>"
                + "<div aria-hidden=\"true\"><a href=\"/help\" tabindex=\"-1\">Help</a></div></body></html>");

            Assert.Empty(findings);
        }

        /// <summary>Proves a role that misses its required attribute fails, and a native checkbox is exempt.</summary>
        [Fact]
        public void AriaRequiredAttr_MissingAriaChecked_Fails()
        {
            Assert.Single(Findings(
                "aria-required-attr",
                "<html lang=\"en\"><head><title>T</title></head><body><div role=\"checkbox\">I agree</div></body></html>"));
            Assert.Empty(Findings(
                "aria-required-attr",
                "<html lang=\"en\"><head><title>T</title></head><body>"
                + "<input type=\"checkbox\" role=\"checkbox\"></body></html>"));
        }

        /// <summary>Proves a value outside the WAI-ARIA type fails and a listed token passes.</summary>
        [Fact]
        public void AriaValidAttrValue_BadToken_Fails()
        {
            Assert.Single(Findings(
                "aria-valid-attr-value",
                "<html lang=\"en\"><head><title>T</title></head><body><button aria-expanded=\"maybe\">M</button></body></html>"));
            Assert.Empty(Findings(
                "aria-valid-attr-value",
                "<html lang=\"en\"><head><title>T</title></head><body><button aria-expanded=\"false\">M</button></body></html>"));
        }

        /// <summary>Proves an id reference to an id that is not on the page fails, so a broken relation is caught.</summary>
        [Fact]
        public void AriaValidAttrValue_MissingIdReference_Fails()
        {
            IReadOnlyList<A11yFinding> findings = Findings(
                "aria-valid-attr-value",
                "<html lang=\"en\"><head><title>T</title></head><body><button aria-describedby=\"gone\">M</button></body></html>");

            Assert.Single(findings);
        }

        /// <summary>Proves an invented aria- attribute fails and a real one passes.</summary>
        [Fact]
        public void AriaValidAttr_UnknownAttribute_Fails()
        {
            Assert.Single(Findings(
                "aria-valid-attr",
                "<html lang=\"en\"><head><title>T</title></head><body><div aria-labl=\"x\">x</div></body></html>"));
            Assert.Empty(Findings(
                "aria-valid-attr",
                "<html lang=\"en\"><head><title>T</title></head><body><div aria-label=\"x\">x</div></body></html>"));
        }

        /// <summary>Proves the HTML autofill sequence for a shipping street address passes and a made-up name fails.</summary>
        [Theory]
        [InlineData("shipping street-address", true)]
        [InlineData("username", true)]
        [InlineData("on", true)]
        [InlineData("home tel", true)]
        [InlineData("home street-address", false)]
        [InlineData("foo", false)]
        [InlineData("shipping foo", false)]
        public void AutocompleteValidRule_TokenSequence(string value, bool passes)
        {
            IReadOnlyList<A11yFinding> findings = Findings(
                "autocomplete-valid",
                "<html lang=\"en\"><head><title>T</title></head><body><form>"
                + "<label for=\"f\">Field</label><input id=\"f\" name=\"f\" type=\"text\" autocomplete=\"" + value + "\">"
                + "</form></body></html>");

            Assert.Equal(passes, findings.Count == 0);
        }

        /// <summary>Proves an anchor with no address and no text fails, and one with any of them passes.</summary>
        [Fact]
        public void EmptyLinkRule_BareAnchor_Fails()
        {
            Assert.Single(Findings(
                "empty-link",
                "<html lang=\"en\"><head><title>T</title></head><body><a></a></body></html>"));
            Assert.Empty(Findings(
                "empty-link",
                "<html lang=\"en\"><head><title>T</title></head><body><a id=\"top\"></a></body></html>"));
        }

        /// <summary>Proves en-US passes the BCP 47 check and English fails it.</summary>
        [Theory]
        [InlineData("en-US", true)]
        [InlineData("en", true)]
        [InlineData("English", false)]
        [InlineData("en_US", false)]
        public void HtmlLangValidRule_Bcp47(string value, bool passes)
        {
            IReadOnlyList<A11yFinding> findings = Findings(
                "html-lang-valid",
                "<html lang=\"" + value + "\"><head><title>T</title></head><body><p>Text</p></body></html>");

            Assert.Equal(passes, findings.Count == 0);
        }

        /// <summary>Proves an invalid tag fails the language tag rule.</summary>
        [Fact]
        public void HtmlLangValidRule_InvalidTag_Fails()
        {
            IReadOnlyList<A11yFinding> findings = Findings(
                "html-lang-valid",
                "<html lang=\"English\"><head><title>T</title></head><body><p>Text</p></body></html>");

            A11yFinding finding = Assert.Single(findings);
            Assert.Equal(A11yStatus.Failed, finding.status);
        }

        /// <summary>Proves a match timeout logs a warning with the page URL, reports needs review, and does not log the input.</summary>
        [Fact]
        public void HtmlLangValidRule_Timeout_LogsWarningAndReportsNeedsReview()
        {
            string input = new string('a', 200) + "!";
            Regex pattern = new Regex("^(a+)+$", RegexOptions.CultureInvariant, TimeSpan.FromMilliseconds(1));
            HtmlLangValidRule rule = new HtmlLangValidRule(pattern);
            string html = "<html lang=\"" + input + "\"><head><title>T</title></head><body><p>Text</p></body></html>";
            List<LogMessage> seen = new List<LogMessage>();
            LogMessage.LogAddedEventHandler handler = (sender, e) =>
            {
                lock (seen)
                {
                    seen.Add(e.Log);
                }
            };
            LogMessage.LogAdded += handler;
            IReadOnlyList<A11yFinding> findings;
            try
            {
                findings = rule.Evaluate(HtmlDocument.Parse(html), new PageContext(PageUrl, false));
            }
            finally
            {
                LogMessage.LogAdded -= handler;
            }

            A11yFinding finding = Assert.Single(findings);
            Assert.Equal(A11yStatus.NeedsReview, finding.status);
            Assert.DoesNotContain(input, finding.Message, StringComparison.Ordinal);
            LogMessage warning = Assert.Single(seen, log => log.messageType == MessageType.Warning
                && log.Message != null
                && log.Message.Contains(PageUrl, StringComparison.Ordinal));
            Assert.NotNull(warning.Message);
            Assert.DoesNotContain(input, warning.Message, StringComparison.Ordinal);
        }

        /// <summary>Proves a valid tag passes the language tag rule without a finding.</summary>
        [Fact]
        public void HtmlLangValidRule_ValidTag_Passes()
        {
            IReadOnlyList<A11yFinding> findings = Findings(
                "html-lang-valid",
                "<html lang=\"en-GB\"><head><title>T</title></head><body><p>Text</p></body></html>");

            Assert.Empty(findings);
        }

        /// <summary>Proves an empty alt passes, because the image is decoration.</summary>
        [Fact]
        public void ImgAltRule_EmptyAlt_Passes()
        {
            IReadOnlyList<A11yFinding> findings = Findings(
                "img-alt",
                "<html lang=\"en\"><head><title>T</title></head><body><img src=\"/a.png\" alt=\"\"></body></html>");

            Assert.Empty(findings);
        }

        /// <summary>Proves a hidden image is skipped, so a menu image that is not shown is not reported.</summary>
        [Fact]
        public void ImgAltRule_HiddenImage_Skipped()
        {
            IReadOnlyList<A11yFinding> findings = Findings(
                "img-alt",
                "<html lang=\"en\"><head><title>T</title></head><body><div hidden><img src=\"/a.png\"></div></body></html>");

            Assert.Empty(findings);
        }

        /// <summary>Proves a whitespace-only alt counts as missing, so a blank alt cannot pass as decoration.</summary>
        [Fact]
        public void ImgAltRule_WhitespaceAlt_Fails()
        {
            IReadOnlyList<A11yFinding> findings = Findings(
                "img-alt",
                "<html lang=\"en\"><head><title>T</title></head><body><img src=\"/a.png\" alt=\"   \"></body></html>");

            Assert.Equal(A11yStatus.Failed, Assert.Single(findings).status);
        }

        /// <summary>Proves an empty value on a button-like input keeps the input unnamed instead of falling to its label.</summary>
        /// <param name="type">The button-like input type.</param>
        [Theory]
        [InlineData("submit")]
        [InlineData("reset")]
        [InlineData("button")]
        public void InputButtonLike_EmptyValue_IsEmptyName(string type)
        {
            string html = "<html lang=\"en\"><body><label for=\"x\">Go</label>"
                + "<input id=\"x\" type=\"" + type + "\" value=\"\"></body></html>";
            HtmlDocument document = HtmlDocument.Parse(html);
            HtmlElement? input = document.GetElementById("x");
            Assert.NotNull(input);

            AccessibleNameResult name = AccessibleName.Compute(document, input);

            Assert.Empty(name.Name);
        }

        /// <summary>Proves an image input with an empty alt keeps the input unnamed instead of falling to its label.</summary>
        [Fact]
        public void InputImage_EmptyAlt_IsEmptyName()
        {
            HtmlDocument document = HtmlDocument.Parse(
                "<html lang=\"en\"><body><label for=\"x\">Go</label>"
                + "<input id=\"x\" type=\"image\" alt=\"\" src=\"/a.png\"></body></html>");
            HtmlElement? input = document.GetElementById("x");
            Assert.NotNull(input);

            AccessibleNameResult name = AccessibleName.Compute(document, input);

            Assert.Empty(name.Name);
        }

        /// <summary>Proves another input type still takes its name from its label.</summary>
        [Fact]
        public void InputText_Label_IsLabelName()
        {
            HtmlDocument document = HtmlDocument.Parse(
                "<html lang=\"en\"><body><label for=\"x\">Go</label>"
                + "<input id=\"x\" type=\"text\"></body></html>");
            HtmlElement? input = document.GetElementById("x");
            Assert.NotNull(input);

            AccessibleNameResult name = AccessibleName.Compute(document, input);

            Assert.Equal("Go", name.Name);
        }

        /// <summary>Proves a name that starts with the visible words passes, so a longer label is allowed.</summary>
        [Fact]
        public void LabelContentNameMismatch_NameHoldsVisibleText_Passes()
        {
            IReadOnlyList<A11yFinding> findings = Findings(
                "label-content-name-mismatch",
                "<html lang=\"en\"><head><title>T</title></head><body>"
                + "<button aria-label=\"Search the site\">Search</button></body></html>");

            Assert.Empty(findings);
        }

        /// <summary>Proves a button whose name does not hold its visible words fails the label-in-name rule.</summary>
        [Fact]
        public void LabelContentNameMismatch_VisibleTextNotInLabel_Fails()
        {
            IReadOnlyList<A11yFinding> findings = Findings(
                "label-content-name-mismatch",
                "<html lang=\"en\"><head><title>T</title></head><body>"
                + "<button aria-label=\"Find it\">Search</button></body></html>");

            Assert.Equal(A11yStatus.Failed, Assert.Single(findings).status);
        }

        /// <summary>Proves aria-labelledby joins the text of its ids in the order it names them.</summary>
        [Fact]
        public void LabelledByChain_JoinsTexts()
        {
            HtmlDocument document = HtmlDocument.Parse(
                "<html lang=\"en\"><body><span id=\"a\">First</span><span id=\"b\">Second</span>"
                + "<div id=\"x\" aria-labelledby=\"a b\"></div></body></html>");
            HtmlElement? target = document.GetElementById("x");
            Assert.NotNull(target);

            AccessibleNameResult name = AccessibleName.Compute(document, target);

            Assert.Equal("First Second", name.Name);
            Assert.False(name.dynamic);
        }

        /// <summary>Proves a missing labelledby id on a page with a script is a review, not a failure.</summary>
        [Fact]
        public void MissingLabelledByIdWithScript_IsNeedsReview()
        {
            const string html = "<html lang=\"en\"><head><title>T</title></head><body><script></script>"
                + "<map name=\"m\"><area id=\"t\" shape=\"rect\" coords=\"0,0,1,1\" href=\"/a\" aria-labelledby=\"gone\">"
                + "</map></body></html>";
            HtmlDocument document = HtmlDocument.Parse(html);
            HtmlElement? target = document.GetElementById("t");
            Assert.NotNull(target);

            AccessibleNameResult name = AccessibleName.Compute(document, target);
            IReadOnlyList<A11yFinding> findings = Findings("area-alt", html);

            Assert.Empty(name.Name);
            Assert.True(name.dynamic);
            Assert.Equal(A11yStatus.NeedsReview, Assert.Single(findings).status);
        }

        /// <summary>Proves an object with no name and no text fails, and one with a title passes.</summary>
        [Fact]
        public void ObjectAltRule_NoName_Fails()
        {
            Assert.Single(Findings(
                "object-alt",
                "<html lang=\"en\"><head><title>T</title></head><body><object data=\"/p.pdf\"></object></body></html>"));
            Assert.Empty(Findings(
                "object-alt",
                "<html lang=\"en\"><head><title>T</title></head><body><object data=\"/p.pdf\" title=\"Plan\"></object></body></html>"));
        }

        /// <summary>Proves two runs over the same bytes give the same findings in the same order.</summary>
        [Fact]
        public void SameHtmlTwice_SameOrderedFindings()
        {
            string html = "<html><head></head><body><img src=\"/a.png\"><a href=\"/x\"></a>"
                + "<input type=\"text\"><div role=\"checkbox\">x</div></body></html>";

            IReadOnlyList<A11yFinding> first = A11yEngine.EvaluatePage(html, new PageContext(PageUrl, false));
            IReadOnlyList<A11yFinding> second = A11yEngine.EvaluatePage(html, new PageContext(PageUrl, false));

            Assert.Equal(first.Count, second.Count);
            for (int i = 0; i < first.Count; i++)
            {
                Assert.Equal(first[i].RuleId, second[i].RuleId);
                Assert.Equal(first[i].Path, second[i].Path);
                Assert.Equal(first[i].line, second[i].line);
            }
        }

        /// <summary>Proves a wrapping label names the input it holds, so form labels are read without an id.</summary>
        [Fact]
        public void WrappingLabel_NamesInput()
        {
            const string html = "<html lang=\"en\"><head><title>T</title></head><body><form>"
                + "<label>Query <input id=\"f\" type=\"search\"></label></form></body></html>";
            HtmlDocument document = HtmlDocument.Parse(html);
            HtmlElement? input = document.GetElementById("f");
            Assert.NotNull(input);

            AccessibleNameResult name = AccessibleName.Compute(document, input);

            Assert.Equal("Query", name.Name);
            Assert.Empty(Findings("form-control-label", html));
        }

        /// <summary>Runs the engine on one page and keeps the findings of one rule.</summary>
        /// <param name="ruleId">The rule to keep.</param>
        /// <param name="html">The page HTML.</param>
        /// <returns>The findings of that rule, in engine order.</returns>
        private static IReadOnlyList<A11yFinding> Findings(string ruleId, string html)
        {
            IReadOnlyList<A11yFinding> all = A11yEngine.EvaluatePage(html, new PageContext(PageUrl, false));
            List<A11yFinding> kept = new List<A11yFinding>();
            for (int i = 0; i < all.Count; i++)
            {
                if (string.Equals(all[i].RuleId, ruleId, StringComparison.Ordinal))
                {
                    kept.Add(all[i]);
                }
            }

            return kept;
        }
    }
}
