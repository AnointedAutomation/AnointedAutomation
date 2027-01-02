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

    /// <summary>Covers the fixture rule of #853: a rule that only asks a person still proves itself on its fail page.</summary>
    public class RuleFixtureTests
    {
        /// <summary>The rules that report needs review only, never a failure.</summary>
        private static readonly string[] ReviewOnlyIds = new string[]
        {
            "region", "table-caption", "link-in-text-block", "redundant-entry", "focus-not-obscured", "dragging-movements"
        };

        /// <summary>
        /// Proves each needs-review rule reports at least one review finding on its fail page, so the fail half of those
        /// fixtures is real and not an empty page.
        /// </summary>
        [Fact]
        public void NeedsReviewRule_FailFixture_AtLeastOneNeedsReview()
        {
            string fixtures = Path.Combine(AppContext.BaseDirectory, "fixtures", "rules");

            for (int i = 0; i < ReviewOnlyIds.Length; i++)
            {
                string ruleId = ReviewOnlyIds[i];
                string html = File.ReadAllText(Path.Combine(fixtures, ruleId, "fail.html"), Encoding.UTF8);
                IReadOnlyList<A11yFinding> findings = A11yEngine.EvaluatePage(
                    html,
                    new PageContext("https://example.org/rules/" + ruleId + "/fail", false));

                int reviews = 0;
                for (int f = 0; f < findings.Count; f++)
                {
                    if (string.Equals(findings[f].RuleId, ruleId, StringComparison.Ordinal)
                        && findings[f].status == A11yStatus.NeedsReview)
                    {
                        reviews++;
                    }
                }

                Assert.True(reviews >= 1, "The rule '" + ruleId + "' reported no needs-review finding on its fail page.");
            }
        }
    }
}
