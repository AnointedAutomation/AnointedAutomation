// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Text.Json;
using AnointedAutomation.SEO;
using AnointedAutomation.SEO.Llms;
using Xunit;

namespace AnointedAutomation.SEO.Tests
{
    /// <summary>Covers #697: the llms.txt, llms-full.txt and llms.json generator.</summary>
    public class LlmsTests
    {

        [Fact]
        public void FullTextKeepsEveryPageAndContent()
        {
            LlmsSiteModel model = Sample();
            model.Sections[0].Add(new LlmsLink("Guide", "https://example.com/guide", "The guide.", "# Guide\nBody text."));

            string text = LlmsFullTxtBuilder.Build(model);

            Assert.Contains("- [SSO](https://example.com/sso): Sign in with Anointed Automation.\n", text, StringComparison.Ordinal);
            Assert.Contains("- [Guide](https://example.com/guide): The guide.\n\n    # Guide\n    Body text.\n", text, StringComparison.Ordinal);
            Assert.DoesNotContain("llms-full.txt", text);
        }

        [Theory]
        [InlineData(" \tOne\u00a0\u0085two\u2028three\r\n", "One two three")]
        [InlineData("a\u2003\tb", "a b")]
        [InlineData("a\u200bb", "a\u200bb")]
        public void InlineTitleCollapsesUnicodeWhitespace(string input, string expected)
        {
            Assert.StartsWith("# " + expected + "\n", LlmsTxtBuilder.Build(new LlmsSiteModel(input)));
        }

        [Fact]
        public void JsonCarriesSectionsAndLinks()
        {
            string json = LlmsJsonBuilder.Build(Sample());

            using JsonDocument document = JsonDocument.Parse(json);
            JsonElement root = document.RootElement;
            Assert.Equal("Anointed Automation", root.GetProperty("title").GetString());
            Assert.Equal("https://example.com/llms-full.txt", root.GetProperty("fullTextUrl").GetString());

            JsonElement section = root.GetProperty("sections")[0];
            Assert.Equal("Libraries", section.GetProperty("title").GetString());
            JsonElement link = section.GetProperty("links")[0];
            Assert.Equal("SSO", link.GetProperty("name").GetString());
            Assert.Equal("https://example.com/sso", link.GetProperty("url").GetString());
            Assert.Equal("Sign in with Anointed Automation.", link.GetProperty("description").GetString());
        }

        [Fact]
        public void JsonEscapesQuotes()
        {
            LlmsSiteModel model = new LlmsSiteModel("A \"quoted\" site", "One \"quote\".");
            string json = LlmsJsonBuilder.Build(model);

            using JsonDocument document = JsonDocument.Parse(json);
            Assert.Equal("A \"quoted\" site", document.RootElement.GetProperty("title").GetString());
        }

        [Fact]
        public void LinkNameIsRequired()
        {
            Assert.Throws<ArgumentException>(() => new LlmsLink(" ", "https://example.com"));
        }

        [Fact]
        public void LinkTextAndDescriptionAreEscapedOrCollapsed()
        {
            LlmsSiteModel model = new LlmsSiteModel("Site");
            model.AddSection("Pages").Add("Docs [v2]", "https://example.com/docs", "Line one\nline two.");

            string text = LlmsTxtBuilder.Build(model);

            Assert.Contains("- [Docs \\[v2\\]](https://example.com/docs): Line one line two.\n", text, StringComparison.Ordinal);
        }

        [Fact]
        public void LlmsTxtFollowsTheLlmstxtShape()
        {
            string text = LlmsTxtBuilder.Build(Sample());

            string expected = "# Anointed Automation\n"
                + "\n> Open source libraries.\n"
                + "\nStewarded by Alexander Fields.\n"
                + "\nFull text: [llms-full.txt](https://example.com/llms-full.txt)\n"
                + "\n## Libraries\n"
                + "- [SSO](https://example.com/sso): Sign in with Anointed Automation.\n";
            Assert.Equal(expected, text);
        }

        [Fact]
        public void MissingSummaryIsInfo()
        {
            SeoReport report = LlmsValidator.Validate(new LlmsSiteModel("Site"));

            Assert.Contains(report.Findings, finding => string.Equals(finding.Code, "llms.summary.missing", StringComparison.Ordinal) && finding.Severity == SeoSeverity.Info);
            Assert.Contains(report.Findings, finding => string.Equals(finding.Code, "llms.sections.empty", StringComparison.Ordinal));
        }

        [Fact]
        public void RelativeLinkIsAnError()
        {
            LlmsSiteModel model = new LlmsSiteModel("Site");
            model.AddSection("Pages").Add("About", "/about", "Who we are.");

            SeoReport report = LlmsValidator.Validate(model);

            Assert.Contains(report.Findings, finding => string.Equals(finding.Code, "llms.link.url", StringComparison.Ordinal));
            Assert.False(report.Passed);
        }

        [Fact]
        public void TitleIsRequired()
        {
            Assert.Throws<ArgumentException>(() => new LlmsSiteModel("   "));
        }

        [Fact]
        public void UrlWithParenthesesIsWrapped()
        {
            LlmsSiteModel model = new LlmsSiteModel("Site");
            model.AddSection("Pages").Add("Wiki", "https://example.com/a_(b)");

            string text = LlmsTxtBuilder.Build(model);

            Assert.Contains("- [Wiki](<https://example.com/a_(b)>)\n", text, StringComparison.Ordinal);
        }

        [Fact]
        public void ValidModelPasses()
        {
            SeoReport report = LlmsValidator.Validate(Sample());

            Assert.True(report.Passed);
            Assert.Empty(report.Findings);
        }
        private static LlmsSiteModel Sample()
        {
            LlmsSiteModel model = new LlmsSiteModel("Anointed Automation", "Open source libraries.", "Stewarded by Alexander Fields.");
            model.FullTextUrl = "https://example.com/llms-full.txt";
            model.AddSection("Libraries").Add("SSO", "https://example.com/sso", "Sign in with Anointed Automation.");
            return model;
        }
    }
}
