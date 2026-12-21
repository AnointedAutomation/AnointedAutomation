// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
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
        internal static readonly IReadOnlyList<IA11yRule> PageRuleList = Combine(CreateFirstPageRules(), CreateSecondPageRules());

        /// <summary>The site rules, sorted by id.</summary>
        internal static readonly IReadOnlyList<ISiteRule> SiteRuleList = new ISiteRule[]
        {
            new ConsistentHelpSiteRule()
        };

        /// <summary>Joins two rule arrays in order.</summary>
        /// <param name="first">The rules that come first.</param>
        /// <param name="second">The rules that come after.</param>
        /// <returns>The combined rules.</returns>
        private static IA11yRule[] Combine(IA11yRule[] first, IA11yRule[] second)
        {
            IA11yRule[] combined = new IA11yRule[first.Length + second.Length];
            Array.Copy(first, 0, combined, 0, first.Length);
            Array.Copy(second, 0, combined, first.Length, second.Length);
            return combined;
        }

        /// <summary>Builds the first half of the sorted page rules.</summary>
        /// <returns>The first page rules.</returns>
        private static IA11yRule[] CreateFirstPageRules()
        {
            return new IA11yRule[]
            {
                new AccessibleAuthenticationRule(),
                new AreaAltRule(),
                new AriaAllowedRoleRule(),
                new AriaHiddenFocusableRule(),
                new AriaRequiredAttrRule(),
                new AriaValidAttrRule(),
                new AriaValidAttrValueRule(),
                new AutocompleteValidRule(),
                new BlinkRule(),
                new ButtonNameRule(),
                new BypassRule(),
                new DraggingMovementsRule(),
                new DuplicateIdRule(),
                new EmptyHeadingRule(),
                new EmptyLinkRule(),
                new FocusNotObscuredRule(),
                new FormControlLabelRule(),
                new FrameTitleRule(),
                new HeadingOrderRule(),
                new HtmlLangRule(),
                new HtmlLangValidRule(),
                new ImgAltRule(),
                new InputImageAltRule()
            };
        }

        /// <summary>Builds the second half of the sorted page rules.</summary>
        /// <returns>The remaining page rules.</returns>
        private static IA11yRule[] CreateSecondPageRules()
        {
            return new IA11yRule[]
            {
                new LabelContentNameMismatchRule(),
                new LandmarkOneMainRule(),
                new LandmarkUniqueRule(),
                new LinkInTextBlockRule(),
                new LinkNameRule(),
                new ListRule(),
                new ListItemRule(),
                new MarqueeRule(),
                new MetaRefreshRule(),
                new MetaViewportRule(),
                new ObjectAltRule(),
                new PageHasHeadingOneRule(),
                new PageTitleRule(),
                new RegionRule(),
                new RedundantEntryRule(),
                new ScopeAttrValidRule(),
                new SkipLinkTargetRule(),
                new SvgNameRule(),
                new TableCaptionRule(),
                new TabindexRule(),
                new TargetSizeRule(),
                new TdHeadersAttrRule(),
                new ThHasDataCellsRule()
            };
        }
    }
}
