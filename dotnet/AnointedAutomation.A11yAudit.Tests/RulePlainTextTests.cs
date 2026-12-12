// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using AnointedAutomation.A11yAudit;
using Xunit;

namespace AnointedAutomation.A11yAudit.Tests
{
    /// <summary>
    /// Covers #855: every rule the kit can report has plain-language text, and an imported rule the table does not know
    /// still gets a sentence a person can act on. The table is internal, so this test is inside the friend assembly.
    /// </summary>
    public class RulePlainTextTests
    {
        /// <summary>
        /// Proves every registered rule and every crawler finding id has a row, so no rule can reach a report as a bare
        /// rule id. It passes today only because the registry is still empty and fails the moment a rule lands without
        /// its words.
        /// </summary>
        [Fact]
        public void EveryRegistryAndCrawlerId_HasRow()
        {
            IReadOnlyList<A11yRule> rules = RuleRegistry.AllRules();
            for (int i = 0; i < rules.Count; i++)
            {
                Assert.True(
                    RulePlainText.Has(rules[i].Id),
                    "The rule '" + rules[i].Id + "' has no plain-language row.");
            }

            for (int i = 0; i < RulePlainText.CrawlerIds.Count; i++)
            {
                Assert.True(
                    RulePlainText.Has(RulePlainText.CrawlerIds[i]),
                    "The crawler finding '" + RulePlainText.CrawlerIds[i] + "' has no plain-language row.");
            }
        }

        /// <summary>
        /// Proves every row names a real person, a fix and a fix ease, so the table cannot hold a placeholder, and that
        /// the row id matches the key it sits under.
        /// </summary>
        [Fact]
        public void EveryRow_IsCompleteAndEasyToActOn()
        {
            IReadOnlyList<RulePlainText.PlainText> rows = RulePlainText.All();

            Assert.True(rows.Count > 0, "The plain-language table is empty.");
            for (int i = 0; i < rows.Count; i++)
            {
                RulePlainText.PlainText row = rows[i];

                Assert.True(RulePlainText.Has(row.RuleId), "The row '" + row.RuleId + "' is not in the table.");
                Assert.False(string.IsNullOrWhiteSpace(row.WhatIsWrong), "The row '" + row.RuleId + "' has no problem text.");
                Assert.False(string.IsNullOrWhiteSpace(row.WhyItMatters), "The row '" + row.RuleId + "' has no person.");
                Assert.False(string.IsNullOrWhiteSpace(row.HowToFix), "The row '" + row.RuleId + "' has no fix.");
                Assert.True(row.ease != FixEase.None, "The row '" + row.RuleId + "' has no fix ease.");
            }
        }

        /// <summary>
        /// Proves an imported rule with no row still gets the finding's own message, a sentence about the person it hurts
        /// and a request for the developer, so the report never shows a rule id alone.
        /// </summary>
        [Fact]
        public void UnknownRule_KeepsMessageAndAsksForADeveloper()
        {
            RulePlainText.PlainText row = RulePlainText.Get("axe/color-contrast", "Text and background are too close in color.");

            Assert.Equal("axe/color-contrast", row.RuleId);
            Assert.Equal("Text and background are too close in color.", row.WhatIsWrong);
            Assert.Equal(RulePlainText.UnknownWhyItMatters, row.WhyItMatters);
            Assert.Equal(RulePlainText.UnknownHowToFix, row.HowToFix);
            Assert.Equal(FixEase.Medium, row.ease);
        }
    }
}
