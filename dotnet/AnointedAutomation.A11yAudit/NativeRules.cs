// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System.Collections.Generic;
using AnointedAutomation.A11yAudit.Rules;

namespace AnointedAutomation.A11yAudit
{
    /// <summary>
    /// The one list of the kit's native rules (#852 and #853), in a fixed order. <see cref="RuleRegistry"/> publishes
    /// it, so the engine, the report and the CI gate read the same rules in the same order and two runs over the same
    /// bytes always agree.
    /// </summary>
    internal static class NativeRules
    {
        /// <summary>The page rules, in the order the engine runs them.</summary>
        internal static readonly IReadOnlyList<IA11yRule> PageRuleList = new IA11yRule[]
        {
            new ImgAltRule(),
            new InputImageAltRule(),
            new SvgNameRule(),
            new FrameTitleRule(),
            new ButtonNameRule(),
            new LinkNameRule(),
            new FormControlLabelRule(),
            new HtmlLangRule(),
            new PageTitleRule(),
            new HeadingOrderRule(),
            new EmptyHeadingRule(),
            new LandmarkMainRule(),
            new DuplicateIdRule(),
            new TableHeaderScopeRule(),
            new BypassBlocksRule(),
            new TargetSizeRule(),
            new RedundantEntryRule(),
            new AccessibleAuthenticationRule()
        };

        /// <summary>The site rules, in the order the engine runs them.</summary>
        internal static readonly IReadOnlyList<ISiteRule> SiteRuleList = new ISiteRule[]
        {
            new ConsistentHelpSiteRule()
        };
    }
}
