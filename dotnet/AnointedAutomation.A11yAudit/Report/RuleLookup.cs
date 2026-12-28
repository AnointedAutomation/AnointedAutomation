// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Globalization;
using System.Net;
using System.Text;

namespace AnointedAutomation.A11yAudit.Report
{
    internal static class RuleLookup
    {
        /// <summary>Finds a rule of the kit by id, or null for an imported axe rule.</summary>
        /// <param name="ruleId">The rule id.</param>
        /// <returns>The rule, or null.</returns>
        internal static A11yRule? TryFindRule(string ruleId)
        {
            IReadOnlyList<A11yRule> rules = RuleRegistry.AllRules();
            for (int i = 0; i < rules.Count; i++)
            {
                if (string.Equals(rules[i].Id, ruleId, StringComparison.Ordinal))
                {
                    return rules[i];
                }
            }

            return null;
        }
    }
}
