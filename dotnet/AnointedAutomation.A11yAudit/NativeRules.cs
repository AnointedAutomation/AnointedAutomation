// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Linq;
using AnointedAutomation.A11yAudit.Rules;

namespace AnointedAutomation.A11yAudit
{
    /// <summary>
    /// The one list of the kit's native rules (#852 and #853), sorted by id. <see cref="RuleRegistry"/> publishes it, so
    /// the engine, the report and the CI gate read the same rules in the same order and two runs over the same bytes
    /// always agree.
    /// </summary>
    internal static class NativeRules
    {
        /// <summary>The page rules, sorted by id.</summary>
        internal static readonly IReadOnlyList<IA11yRule> PageRuleList = CombinePageRules();

        /// <summary>The site rules, sorted by id.</summary>
        internal static readonly IReadOnlyList<ISiteRule> SiteRuleList = new ISiteRule[]
        {
            new ConsistentHelpSiteRule()
        };

        /// <summary>Collects every rule group into one list, ordered by rule id.</summary>
        /// <returns>The page rules, sorted by id.</returns>
        private static IReadOnlyList<IA11yRule> CombinePageRules()
        {
            List<IA11yRule> rules = new List<IA11yRule>();
            rules.AddRange(AriaRulesGroup.All);
            rules.AddRange(HtmlLangRulesGroup.All);
            rules.AddRange(InputPurposeRulesGroup.All);
            rules.AddRange(NameAndLinkRulesGroup.All);
            rules.AddRange(StructureAndSiteRulesGroup.All);
            rules.AddRange(TableRulesGroup.All);
            rules.AddRange(TextAndNameRulesGroup.All);
            rules.AddRange(Wcag22RulesGroup.All);
            return rules.OrderBy(rule => rule.Rule.Id, StringComparer.Ordinal).ToArray();
        }
    }
}
