// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;

namespace AnointedAutomation.A11yAudit
{
    /// <summary>
    /// The one list of every accessibility rule this kit runs, so a rule issue adds a rule here and the engine, the
    /// report and the CI gate pick it up with no other change. The lists are empty until the rule issues (#852 and
    /// #853) add entries; every test and every caller already handles zero rules.
    /// </summary>
    public static class RuleRegistry
    {
        /// <summary>The page rules, in the order they run. Empty until the rule issues add entries.</summary>
        private static readonly IA11yRule[] PageRuleList = Array.Empty<IA11yRule>();

        /// <summary>The site rules, in the order they run. Empty until #853 adds entries.</summary>
        private static readonly ISiteRule[] SiteRuleList = Array.Empty<ISiteRule>();

        /// <summary>Every page rule of the kit, in the order the engine runs them.</summary>
        public static IReadOnlyList<IA11yRule> PageRules { get { return Array.AsReadOnly(PageRuleList); } }

        /// <summary>Every site rule of the kit, in the order the engine runs them.</summary>
        public static IReadOnlyList<ISiteRule> SiteRules { get { return Array.AsReadOnly(SiteRuleList); } }

        /// <summary>
        /// Finds a rule by id, page rules first, then site rules.
        /// </summary>
        /// <param name="ruleId">The stable kebab-case id, for example <c>img-alt</c>.</param>
        /// <returns>The rule.</returns>
        /// <exception cref="ArgumentException">The id is null, empty or whitespace.</exception>
        /// <exception cref="KeyNotFoundException">No registered rule has that id.</exception>
        public static A11yRule Find(string ruleId)
        {
            if (string.IsNullOrWhiteSpace(ruleId))
            {
                throw new ArgumentException("A rule lookup needs an id.", nameof(ruleId));
            }

            for (int i = 0; i < PageRuleList.Length; i++)
            {
                if (string.Equals(PageRuleList[i].Rule.Id, ruleId, StringComparison.Ordinal))
                {
                    return PageRuleList[i].Rule;
                }
            }

            for (int i = 0; i < SiteRuleList.Length; i++)
            {
                if (string.Equals(SiteRuleList[i].Rule.Id, ruleId, StringComparison.Ordinal))
                {
                    return SiteRuleList[i].Rule;
                }
            }

            throw new KeyNotFoundException("No accessibility rule has the id '" + ruleId + "'.");
        }

        /// <summary>
        /// Lists every rule of the kit, page rules first, then site rules, each group in registry order.
        /// </summary>
        /// <returns>Every rule's <see cref="IA11yRule.Rule"/>, sorted by id.</returns>
        public static IReadOnlyList<A11yRule> AllRules()
        {
            List<A11yRule> rules = new List<A11yRule>(PageRuleList.Length + SiteRuleList.Length);
            for (int i = 0; i < PageRuleList.Length; i++)
            {
                rules.Add(PageRuleList[i].Rule);
            }
            for (int i = 0; i < SiteRuleList.Length; i++)
            {
                rules.Add(SiteRuleList[i].Rule);
            }

            rules.Sort(CompareRules);
            return rules.AsReadOnly();
        }

        /// <summary>Orders rules by id, ordinal, so the list never depends on registration order within a group.</summary>
        /// <param name="left">The first rule.</param>
        /// <param name="right">The second rule.</param>
        /// <returns>A negative number, zero or a positive number.</returns>
        private static int CompareRules(A11yRule left, A11yRule right)
        {
            return string.CompareOrdinal(left.Id, right.Id);
        }
    }
}
