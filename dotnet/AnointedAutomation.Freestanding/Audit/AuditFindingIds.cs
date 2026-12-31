// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

namespace AnointedAutomation.Freestanding.Audit
{
    /// <summary>
    /// Diagnostic ids reported by the freestanding image auditor.
    /// </summary>
    public static class AuditFindingIds
    {
        /// <summary>The image contains a dynamic segment or section.</summary>
        public const string DynamicSegmentOrSection = "AA2201";

        /// <summary>The flat image bytes differ from the ELF loadable bytes.</summary>
        public const string FlatImageDiffersFromElf = "AA2207";

        /// <summary>A symbol name matches the forbidden list.</summary>
        public const string ForbiddenSymbol = "AA2206";

        /// <summary>An object symbol is not listed in the allowed symbols for its provenance object.</summary>
        public const string ObjectSymbolNotAllowed = "AA2205";

        /// <summary>The image contains a relocation section.</summary>
        public const string RelocationSection = "AA2202";

        /// <summary>The image contains an undefined symbol.</summary>
        public const string UndefinedSymbol = "AA2203";

        /// <summary>A symbol or loadable byte range is not covered by the link map.</summary>
        public const string UnmappedSymbolOrUncoveredBytes = "AA2204";
    }
}
