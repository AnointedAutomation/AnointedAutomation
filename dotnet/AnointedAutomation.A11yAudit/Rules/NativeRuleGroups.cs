// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System.Collections.Generic;

namespace AnointedAutomation.A11yAudit.Rules
{
    /// <summary>The rules defined in <c>AriaRules.cs</c>.</summary>
    internal static class AriaRulesGroup
    {
        /// <summary>The rules of this group.</summary>
        internal static readonly IReadOnlyList<IA11yRule> All = new IA11yRule[]
        {
            new AriaAllowedRoleRule(),
            new AriaHiddenFocusableRule(),
            new AriaRequiredAttrRule(),
            new AriaValidAttrRule(),
            new AriaValidAttrValueRule()
        };
    }

    /// <summary>The rules defined in <c>HtmlLangValidRule.cs</c>.</summary>
    internal static class HtmlLangRulesGroup
    {
        /// <summary>The rules of this group.</summary>
        internal static readonly IReadOnlyList<IA11yRule> All = new IA11yRule[]
        {
            new HtmlLangValidRule()
        };
    }

    /// <summary>The rules defined in <c>InputPurposeRules.cs</c>.</summary>
    internal static class InputPurposeRulesGroup
    {
        /// <summary>The rules of this group.</summary>
        internal static readonly IReadOnlyList<IA11yRule> All = new IA11yRule[]
        {
            new AutocompleteValidRule(),
            new LabelContentNameMismatchRule()
        };
    }

    /// <summary>The rules defined in <c>NameAndLinkRules.cs</c>.</summary>
    internal static class NameAndLinkRulesGroup
    {
        /// <summary>The rules of this group.</summary>
        internal static readonly IReadOnlyList<IA11yRule> All = new IA11yRule[]
        {
            new AreaAltRule(),
            new EmptyLinkRule(),
            new ObjectAltRule()
        };
    }

    /// <summary>The rules defined in <c>StructureAndSiteRules.cs</c>.</summary>
    internal static class StructureAndSiteRulesGroup
    {
        /// <summary>The rules of this group.</summary>
        internal static readonly IReadOnlyList<IA11yRule> All = new IA11yRule[]
        {
            new BypassRule(),
            new DuplicateIdRule(),
            new EmptyHeadingRule(),
            new HeadingOrderRule(),
            new LandmarkOneMainRule(),
            new LandmarkUniqueRule(),
            new PageHasHeadingOneRule(),
            new RegionRule(),
            new SkipLinkTargetRule()
        };
    }

    /// <summary>The rules defined in <c>TableRules.cs</c>.</summary>
    internal static class TableRulesGroup
    {
        /// <summary>The rules of this group.</summary>
        internal static readonly IReadOnlyList<IA11yRule> All = new IA11yRule[]
        {
            new ListItemRule(),
            new ListRule(),
            new ScopeAttrValidRule(),
            new TableCaptionRule(),
            new TdHeadersAttrRule(),
            new ThHasDataCellsRule()
        };
    }

    /// <summary>The rules defined in <c>TextAndNameRules.cs</c>.</summary>
    internal static class TextAndNameRulesGroup
    {
        /// <summary>The rules of this group.</summary>
        internal static readonly IReadOnlyList<IA11yRule> All = new IA11yRule[]
        {
            new ButtonNameRule(),
            new FormControlLabelRule(),
            new FrameTitleRule(),
            new HtmlLangRule(),
            new ImgAltRule(),
            new InputImageAltRule(),
            new LinkNameRule(),
            new PageTitleRule(),
            new SvgNameRule()
        };
    }

    /// <summary>The rules defined in <c>Wcag22Rules.cs</c>.</summary>
    internal static class Wcag22RulesGroup
    {
        /// <summary>The rules of this group.</summary>
        internal static readonly IReadOnlyList<IA11yRule> All = new IA11yRule[]
        {
            new AccessibleAuthenticationRule(),
            new BlinkRule(),
            new DraggingMovementsRule(),
            new FocusNotObscuredRule(),
            new LinkInTextBlockRule(),
            new MarqueeRule(),
            new MetaRefreshRule(),
            new MetaViewportRule(),
            new RedundantEntryRule(),
            new TabindexRule(),
            new TargetSizeRule()
        };
    }
}
