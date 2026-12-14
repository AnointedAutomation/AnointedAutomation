// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;

namespace AnointedAutomation.A11yAudit
{
    /// <summary>
    /// The one list of every accessibility rule this kit runs, so a new rule is added in <see cref="NativeRules"/> and
    /// the engine, the report and the CI gate pick it up with no other change. The order is fixed, so the same bytes
    /// always give the same findings.
    /// </summary>
    public static class RuleRegistry
    {
        /// <summary>The page rules, in the order they run.</summary>
        private static readonly IA11yRule[] PageRuleList = ToArray(NativeRules.PageRuleList);

        /// <summary>The site rules, in the order they run.</summary>
        private static readonly ISiteRule[] SiteRuleList = ToArray(NativeRules.SiteRuleList);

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

        /// <summary>Copies a rule list into the fixed array the registry publishes.</summary>
        /// <typeparam name="TRule">The rule interface of the list.</typeparam>
        /// <param name="rules">The rules to copy.</param>
        /// <returns>The rules as an array.</returns>
        private static TRule[] ToArray<TRule>(IReadOnlyList<TRule> rules)
        {
            TRule[] copy = new TRule[rules.Count];
            for (int i = 0; i < rules.Count; i++)
            {
                copy[i] = rules[i];
            }

            return copy;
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
