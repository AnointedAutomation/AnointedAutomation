// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using AnointedAutomation.A11yAudit;
using Xunit;

namespace AnointedAutomation.A11yAudit.Tests
{
    /// <summary>
    /// Covers #849: the registry every rule issue appends to. The checks pass with zero rules today and keep guarding
    /// every rule that a later issue adds.
    /// </summary>
    public class RuleRegistryTests
    {
        /// <summary>The W3C Understanding prefix every help URL must use.</summary>
        private const string HelpUrlPrefix = "https://www.w3.org/WAI/WCAG22/Understanding/";

        /// <summary>The criterion format, <c>major.minor.sub</c>.</summary>
        private static readonly Regex CriterionPattern = new Regex("^\\d\\.\\d{1,2}\\.\\d{1,2}$", RegexOptions.CultureInvariant);

        /// <summary>
        /// Proves every registered rule names at least one WCAG criterion, a level, an impact, plain-language help and a
        /// W3C Understanding URL. It passes with zero rules and fails the moment a rule issue registers an incomplete rule.
        /// </summary>
        [Fact]
        public void AllRules_EachHasCriterionLevelImpactHelpAndUrl()
        {
            IReadOnlyList<A11yRule> rules = RuleRegistry.AllRules();

            for (int i = 0; i < rules.Count; i++)
            {
                A11yRule rule = rules[i];

                Assert.False(string.IsNullOrWhiteSpace(rule.Id), "A rule has no id.");
                Assert.True(rule.Criteria.Count > 0, "The rule '" + rule.Id + "' has no WCAG criterion.");
                for (int c = 0; c < rule.Criteria.Count; c++)
                {
                    Assert.True(
                        CriterionPattern.IsMatch(rule.Criteria[c]),
                        "The rule '" + rule.Id + "' has the criterion '" + rule.Criteria[c] + "'.");
                }
                Assert.True(rule.level != A11yLevel.None, "The rule '" + rule.Id + "' has no level.");
                Assert.True(rule.impact != A11yImpact.None, "The rule '" + rule.Id + "' has no impact.");
                Assert.False(string.IsNullOrWhiteSpace(rule.Help), "The rule '" + rule.Id + "' has no help text.");
                Assert.True(
                    rule.HelpUrl.StartsWith(HelpUrlPrefix, StringComparison.Ordinal),
                    "The rule '" + rule.Id + "' has the help URL '" + rule.HelpUrl + "'.");
            }
        }

        /// <summary>Proves an unknown rule id fails fast with the id, so a typo in a config cannot pass as no rule.</summary>
        [Fact]
        public void Find_UnknownId_ThrowsKeyNotFound()
        {
            Assert.Throws<KeyNotFoundException>(() => RuleRegistry.Find("no-such-rule"));
        }
    }
}
