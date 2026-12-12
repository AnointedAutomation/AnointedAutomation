// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System.Collections.Generic;
using AnointedAutomation.A11yAudit;
using Xunit;

namespace AnointedAutomation.A11yAudit.Tests
{
    /// <summary>
    /// Covers #852 and #853: the native rules. Each test proves one rule fails on the page that breaks its criterion and
    /// stays quiet on the page that meets it, so the rule reports a real problem and not a style choice.
    /// </summary>
    public class RuleTests
    {
        /// <summary>A good page: every rule of the kit passes on it, so a rule that fires here is a false positive.</summary>
        private const string GoodPage =
            "<!DOCTYPE html><html lang=\"en\"><head><title>Welcome</title></head>"
            + "<body><a href=\"#main\">Skip to content</a><nav><a href=\"/about\" title=\"About\">About</a></nav>"
            + "<main id=\"main\"><h1>Welcome</h1><h2>Our work</h2><img src=\"logo.png\" alt=\"The church logo\">"
            + "<table><tr><th scope=\"col\">Year</th></tr><tr><td>2026</td></tr></table>"
            + "<form><label for=\"guest\">Your name</label><input id=\"guest\" name=\"guestName\" autocomplete=\"name\"></form>"
            + "<a href=\"/help\">Help</a></main></body></html>";

        /// <summary>Proves the good page fails no rule and only asks a person to check the target size, so a rule that fails here is a false positive.</summary>
        [Fact]
        public void GoodPage_FailsNoRule()
        {
            IReadOnlyList<A11yFinding> findings = Evaluate(GoodPage);

            Assert.Empty(FindingsWithStatus(findings, A11yStatus.Failed));
            Assert.Single(FindingsWithStatus(findings, A11yStatus.NeedsReview));
        }

        /// <summary>Proves an image without alt text fails img-alt with the critical impact WCAG 1.1.1 carries.</summary>
        [Fact]
        public void ImageWithoutAlt_FailsImgAlt()
        {
            IReadOnlyList<A11yFinding> findings = Evaluate(Page("<main><img src=\"photo.jpg\"></main>"));

            A11yFinding finding = Assert.Single(Findings(findings, "img-alt"));
            Assert.Equal(A11yImpact.Critical, finding.impact);
            Assert.Equal(A11ySource.Native, finding.source);
            Assert.Contains("photo.jpg", finding.Message);
        }

        /// <summary>Proves alt="" counts as a decision, so a decorative image does not fail.</summary>
        [Fact]
        public void ImageWithEmptyAlt_Passes()
        {
            IReadOnlyList<A11yFinding> findings = Evaluate(Page("<main><img src=\"line.png\" alt=\"\"></main>"));

            Assert.Empty(Findings(findings, "img-alt"));
        }

        /// <summary>Proves an image button without alt text fails input-image-alt, because the alt is its only label.</summary>
        [Fact]
        public void ImageInputWithoutAlt_Fails()
        {
            IReadOnlyList<A11yFinding> findings = Evaluate(Page("<main><form><input type=\"image\" src=\"go.png\"></form></main>"));

            Assert.Single(Findings(findings, "input-image-alt"));
        }

        /// <summary>Proves an image SVG with no title or aria-label fails svg-name.</summary>
        [Fact]
        public void SvgWithImageRoleAndNoName_Fails()
        {
            IReadOnlyList<A11yFinding> findings = Evaluate(Page("<main><svg role=\"img\"><path d=\"M0 0\"></path></svg></main>"));

            Assert.Single(Findings(findings, "svg-name"));
        }

        /// <summary>Proves an iframe with a title passes frame-title and one without fails it.</summary>
        [Fact]
        public void FrameTitle_ReportsOnlyTheUntitledFrame()
        {
            IReadOnlyList<A11yFinding> findings = Evaluate(
                Page("<main><iframe src=\"a.html\" title=\"Map\"></iframe><iframe src=\"b.html\"></iframe></main>"));

            A11yFinding finding = Assert.Single(Findings(findings, "frame-title"));
            Assert.Contains("b.html", finding.Snippet);
        }

        /// <summary>Proves a button with no text fails button-name, because a screen reader would only say "button".</summary>
        [Fact]
        public void ButtonWithoutName_Fails()
        {
            IReadOnlyList<A11yFinding> findings = Evaluate(Page("<main><button><span class=\"icon\"></span></button></main>"));

            Assert.Single(Findings(findings, "button-name"));
        }

        /// <summary>Proves a button whose only content is an image with alt text has a name and passes.</summary>
        [Fact]
        public void ButtonWithImageAlt_HasAName()
        {
            IReadOnlyList<A11yFinding> findings = Evaluate(Page("<main><button><img src=\"x.png\" alt=\"Search\"></button></main>"));

            Assert.Empty(Findings(findings, "button-name"));
        }

        /// <summary>Proves an image link with no alt text fails link-name, because the link says nothing.</summary>
        [Fact]
        public void ImageLinkWithoutAlt_FailsLinkName()
        {
            IReadOnlyList<A11yFinding> findings = Evaluate(Page("<main><a href=\"/home\"><img src=\"home.png\"></a></main>"));

            Assert.Single(Findings(findings, "link-name"));
        }

        /// <summary>Proves an input with no label and no aria-label fails form-control-label.</summary>
        [Fact]
        public void InputWithoutLabel_Fails()
        {
            IReadOnlyList<A11yFinding> findings = Evaluate(Page("<main><form><input type=\"text\" name=\"query\"></form></main>"));

            Assert.Single(Findings(findings, "form-control-label"));
        }

        /// <summary>Proves a wrapping label names the field, which is the other way HTML offers a label.</summary>
        [Fact]
        public void WrappingLabel_Passes()
        {
            IReadOnlyList<A11yFinding> findings = Evaluate(
                Page("<main><form><label>Search term <input type=\"text\"></label></form></main>"));

            Assert.Empty(Findings(findings, "form-control-label"));
        }

        /// <summary>Proves a page with no lang fails html-lang, because a screen reader cannot pick a voice.</summary>
        [Fact]
        public void PageWithoutLang_Fails()
        {
            IReadOnlyList<A11yFinding> findings = Evaluate("<html><head><title>t</title></head><body><main>x</main></body></html>");

            Assert.Single(Findings(findings, "html-lang"));
        }

        /// <summary>Proves a value that is not a language tag fails html-lang, so lang="english" is not accepted.</summary>
        [Fact]
        public void PageWithWrongLang_Fails()
        {
            IReadOnlyList<A11yFinding> findings = Evaluate(
                "<html lang=\"english\"><head><title>t</title></head><body><main>x</main></body></html>");

            Assert.Single(Findings(findings, "html-lang"));
        }

        /// <summary>Proves a page with no title fails page-title.</summary>
        [Fact]
        public void PageWithoutTitle_Fails()
        {
            IReadOnlyList<A11yFinding> findings = Evaluate("<html lang=\"en\"><head></head><body><main>x</main></body></html>");

            Assert.Single(Findings(findings, "page-title"));
        }

        /// <summary>Proves a heading that jumps from h2 to h4 fails heading-order on the h4.</summary>
        [Fact]
        public void HeadingThatSkipsALevel_Fails()
        {
            IReadOnlyList<A11yFinding> findings = Evaluate(Page("<main><h1>One</h1><h2>Two</h2><h4>Four</h4></main>"));

            A11yFinding finding = Assert.Single(Findings(findings, "heading-order"));
            Assert.Contains("h4", finding.Message);
        }

        /// <summary>Proves an empty heading fails empty-heading, because it adds nothing to the outline.</summary>
        [Fact]
        public void EmptyHeading_Fails()
        {
            IReadOnlyList<A11yFinding> findings = Evaluate(Page("<main><h1>One</h1><h2></h2></main>"));

            Assert.Single(Findings(findings, "empty-heading"));
        }

        /// <summary>Proves a page with no main landmark fails landmark-one-main.</summary>
        [Fact]
        public void PageWithoutMainLandmark_Fails()
        {
            IReadOnlyList<A11yFinding> findings = Evaluate(Page("<div>content</div>"));

            Assert.Single(Findings(findings, "landmark-one-main"));
        }

        /// <summary>Proves one id used twice fails duplicate-id on both elements, because a label reaches only one.</summary>
        [Fact]
        public void DuplicateId_FailsOnEveryUse()
        {
            IReadOnlyList<A11yFinding> findings = Evaluate(
                Page("<main><label for=\"x\">A</label><input id=\"x\"><input id=\"x\"></main>"));

            Assert.Equal(2, Findings(findings, "duplicate-id").Count);
        }

        /// <summary>Proves a scope attribute on a data cell fails scope-attr-valid, because HTML allows it on a header only.</summary>
        [Fact]
        public void ScopeOnADataCell_Fails()
        {
            IReadOnlyList<A11yFinding> findings = Evaluate(
                Page("<main><table><tr><th scope=\"col\">Year</th></tr><tr><td scope=\"col\">2026</td></tr></table></main>"));

            Assert.Single(Findings(findings, "scope-attr-valid"));
        }

        /// <summary>Proves a page with no main landmark and no skip link fails bypass.</summary>
        [Fact]
        public void PageWithMenuAndNoSkipLink_Fails()
        {
            IReadOnlyList<A11yFinding> findings = Evaluate(Page("<nav><a href=\"/about\">About</a></nav><div>x</div>"));

            Assert.Single(Findings(findings, "bypass"));
        }

        /// <summary>Proves a skip link that points at a real id passes bypass.</summary>
        [Fact]
        public void SkipLinkToRealId_Passes()
        {
            IReadOnlyList<A11yFinding> findings = Evaluate(
                Page("<a href=\"#main\">Skip to content</a><nav><a href=\"/about\">About</a></nav><div id=\"main\">x</div>"));

            Assert.Empty(Findings(findings, "bypass"));
        }

        /// <summary>Proves target-size asks a person to look at a target sized in a unit HTML cannot measure.</summary>
        [Fact]
        public void TargetSizeInAnotherUnit_NeedsReview()
        {
            IReadOnlyList<A11yFinding> findings = Evaluate(
                Page("<main><p><a href=\"/a\" style=\"width:2em\">A</a></p></main>"));

            A11yFinding finding = Assert.Single(Findings(findings, "target-size"));
            Assert.Equal(A11yStatus.NeedsReview, finding.status);
        }

        /// <summary>Proves a form that asks for the same detail twice needs a person to look (WCAG 3.3.7).</summary>
        [Fact]
        public void RepeatedDetail_NeedsReview()
        {
            IReadOnlyList<A11yFinding> findings = Evaluate(
                Page("<main><form><label for=\"a\">Email</label><input id=\"a\" type=\"email\" autocomplete=\"email\">"
                    + "<label for=\"b\">Email again</label><input id=\"b\" type=\"email\" autocomplete=\"email\"></form></main>"));

            A11yFinding finding = Assert.Single(Findings(findings, "redundant-entry"));
            Assert.Equal(A11yStatus.NeedsReview, finding.status);
        }

        /// <summary>Proves a password field that blocks autofill needs a person to look (WCAG 3.3.8).</summary>
        [Fact]
        public void PasswordFieldWithoutAutocomplete_NeedsReview()
        {
            IReadOnlyList<A11yFinding> findings = Evaluate(
                Page("<main><form><label for=\"p\">Password</label><input id=\"p\" type=\"password\"></form></main>"));

            Assert.Single(Findings(findings, "accessible-authentication"));
        }

        /// <summary>Proves a hidden element is never reported, so a menu kept for the next screen does not fail.</summary>
        [Fact]
        public void HiddenImage_IsNotReported()
        {
            IReadOnlyList<A11yFinding> findings = Evaluate(Page("<main><img src=\"x.png\" aria-hidden=\"true\"></main>"));

            Assert.Empty(Findings(findings, "img-alt"));
        }

        /// <summary>Proves every registered rule names a criterion, level, impact, help text and help URL, so a new rule cannot ship bare.</summary>
        [Fact]
        public void EveryRule_IsFullyDeclared()
        {
            IReadOnlyList<A11yRule> rules = RuleRegistry.AllRules();

            Assert.NotEmpty(rules);
            HashSet<string> ids = new HashSet<string>(System.StringComparer.Ordinal);
            foreach (A11yRule rule in rules)
            {
                Assert.True(ids.Add(rule.Id), "The rule id '" + rule.Id + "' is registered twice.");
                Assert.NotEmpty(rule.Criteria);
                Assert.NotEqual(A11yLevel.None, rule.level);
                Assert.NotEqual(A11yImpact.None, rule.impact);
                Assert.False(string.IsNullOrWhiteSpace(rule.Help));
                Assert.StartsWith("https://www.w3.org/WAI/WCAG22/Understanding/", rule.HelpUrl);
            }
        }

        /// <summary>Proves the registry finds every page rule by id, so a report can name the help that goes with a finding.</summary>
        [Fact]
        public void Registry_FindsEveryRuleById()
        {
            foreach (A11yRule rule in RuleRegistry.AllRules())
            {
                Assert.Same(rule, RuleRegistry.Find(rule.Id));
            }
        }

        /// <summary>Proves a meaningful page is reported at a stable position: the finding names the element's source line.</summary>
        [Fact]
        public void Finding_CarriesTheSourceLine()
        {
            IReadOnlyList<A11yFinding> findings = Evaluate(
                "<html lang=\"en\"><head><title>t</title></head>\n<body><main>\n<img src=\"x.png\"></main></body></html>");

            A11yFinding finding = Assert.Single(Findings(findings, "img-alt"));
            Assert.Equal(3, finding.line);
        }

        /// <summary>Wraps a body in a valid page, so a rule is tested without the noise of a missing title or lang.</summary>
        /// <param name="body">The body HTML to test.</param>
        /// <returns>The whole page HTML.</returns>
        private static string Page(string body)
        {
            return "<html lang=\"en\"><head><title>Test page</title></head><body>" + body + "</body></html>";
        }

        /// <summary>Runs every page rule on one page.</summary>
        /// <param name="html">The page HTML.</param>
        /// <returns>The findings.</returns>
        private static IReadOnlyList<A11yFinding> Evaluate(string html)
        {
            return A11yEngine.EvaluatePage(html, new PageContext("https://example.com/", false));
        }

        /// <summary>Keeps the findings of one status.</summary>
        /// <param name="findings">The findings to filter.</param>
        /// <param name="status">The status to keep.</param>
        /// <returns>The findings with that status.</returns>
        private static List<A11yFinding> FindingsWithStatus(IReadOnlyList<A11yFinding> findings, A11yStatus status)
        {
            List<A11yFinding> kept = new List<A11yFinding>();
            for (int i = 0; i < findings.Count; i++)
            {
                if (findings[i].status == status)
                {
                    kept.Add(findings[i]);
                }
            }

            return kept;
        }

        /// <summary>Keeps the findings of one rule.</summary>
        /// <param name="findings">The findings to filter.</param>
        /// <param name="ruleId">The rule id.</param>
        /// <returns>The findings of that rule.</returns>
        private static List<A11yFinding> Findings(IReadOnlyList<A11yFinding> findings, string ruleId)
        {
            List<A11yFinding> kept = new List<A11yFinding>();
            for (int i = 0; i < findings.Count; i++)
            {
                if (string.Equals(findings[i].RuleId, ruleId, System.StringComparison.Ordinal))
                {
                    kept.Add(findings[i]);
                }
            }

            return kept;
        }
    }
}
