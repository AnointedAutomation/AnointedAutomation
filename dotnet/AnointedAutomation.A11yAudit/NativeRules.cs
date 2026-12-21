// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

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
        internal static readonly IReadOnlyList<IA11yRule> PageRuleList = (IA11yRule[])
        [
            new AccessibleAuthenticationRule(),
            new AreaAltRule(),
            .. CreateAriaRules(),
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
            .. CreateDocumentRules(),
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
        ];

        /// <summary>The site rules, sorted by id.</summary>
        internal static readonly IReadOnlyList<ISiteRule> SiteRuleList = new ISiteRule[]
        {
            new ConsistentHelpSiteRule()
        };

        private static IA11yRule[] CreateAriaRules()
        {
            return new IA11yRule[]
            {
                new AriaAllowedRoleRule(),
                new AriaHiddenFocusableRule(),
                new AriaRequiredAttrRule(),
                new AriaValidAttrRule(),
                new AriaValidAttrValueRule(),
            };
        }

        private static IA11yRule[] CreateDocumentRules()
        {
            return new IA11yRule[]
            {
                new HeadingOrderRule(),
                new HtmlLangRule(),
                new HtmlLangValidRule(),
                new ImgAltRule(),
                new InputImageAltRule(),
                new LabelContentNameMismatchRule(),
                new LandmarkOneMainRule(),
                new LandmarkUniqueRule(),
            };
        }
    }
}
