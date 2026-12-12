// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using AnointedAutomation.A11yAudit.Html;
using Xunit;

namespace AnointedAutomation.A11yAudit.Tests
{
    /// <summary>
    /// Covers the parser's root adoption: a page almost always starts with a doctype and a newline, and the root must
    /// still be the source's own <c>html</c> element, or every rule that reads <c>lang</c> reports a false failure.
    /// </summary>
    public class HtmlRootTests
    {
        /// <summary>Proves a doctype and the newline after it do not stop the root from taking the html element's attributes.</summary>
        [Fact]
        public void Doctype_KeepsTheHtmlAttributes()
        {
            HtmlDocument document = HtmlDocument.Parse(
                "<!DOCTYPE html>\n<html lang=\"en\"><head><title>t</title></head><body><main>x</main></body></html>");

            HtmlElement html = document.AllElements[0];
            Assert.Equal("html", html.TagName);
            Assert.Equal("en", html.GetAttribute("lang"));
            Assert.Equal(2, html.line);
        }
    }
}
