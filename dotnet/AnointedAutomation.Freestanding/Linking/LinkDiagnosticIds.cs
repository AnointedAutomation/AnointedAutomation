// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

namespace AnointedAutomation.Freestanding.Linking
{
    /// <summary>
    /// Diagnostic ids for the freestanding linker.
    /// </summary>
    public static class LinkDiagnosticIds
    {
        /// <summary>The entry symbol was not found.</summary>
        public const string EntryMissing = "AA2101";
        /// <summary>A referenced symbol was not found.</summary>
        public const string UnresolvedSymbol = "AA2102";
        /// <summary>The same symbol was defined more than once.</summary>
        public const string DuplicateSymbol = "AA2103";
        /// <summary>The object, section or relocation is not supported.</summary>
        public const string UnsupportedObject = "AA2104";
        /// <summary>A relocation could not be encoded.</summary>
        public const string RelocationOverflow = "AA2105";
        /// <summary>An object defined a global symbol that is not in its allowed list.</summary>
        public const string SymbolNotAllowed = "AA2106";
        /// <summary>An internal linker error occurred.</summary>
        public const string InternalError = "AA2199";
    }
}
