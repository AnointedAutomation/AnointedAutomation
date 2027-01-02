// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using AnointedAutomation.A11yAudit;
using AnointedAutomation.A11yAudit.Html;
using AnointedAutomation.A11yAudit.Rules;
using Xunit;

namespace AnointedAutomation.A11yAudit.Tests
{

    /// <summary>Covers the authentication rule of #853: a password field must let a password manager fill it.</summary>
    public class AccessibleAuthenticationRuleTests
    {
        /// <summary>Proves autocomplete="off" on a password field fails WCAG 3.3.8, and no token only asks a person.</summary>
        [Fact]
        public void PasswordAutocompleteOff_Fails()
        {
            HtmlDocument offDocument = HtmlDocument.Parse(
                "<html lang=\"en\"><head><title>t</title></head><body><main>"
                + "<label for=\"p\">Password</label><input id=\"p\" type=\"password\" autocomplete=\"off\">"
                + "</main></body></html>");
            HtmlDocument missingDocument = HtmlDocument.Parse(
                "<html lang=\"en\"><head><title>t</title></head><body><main>"
                + "<label for=\"p\">Password</label><input id=\"p\" type=\"password\">"
                + "</main></body></html>");

            AccessibleAuthenticationRule rule = new AccessibleAuthenticationRule();
            A11yFinding blocked = Assert.Single(rule.Evaluate(offDocument, new PageContext("https://example.com/", false)));
            A11yFinding missing = Assert.Single(rule.Evaluate(missingDocument, new PageContext("https://example.com/", false)));

            Assert.Equal(A11yStatus.Failed, blocked.status);
            Assert.Equal(A11yStatus.NeedsReview, missing.status);
        }
    }
}
