// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

namespace AnointedAutomation.GrantKit.Mapping
{
    /// <summary>The code of every finding a map or a trim can report. The codes are the wire format, so they never
    /// change.</summary>
    public static class FindingCodes
    {
        /// <summary>An optional field's source path reaches no value.</summary>
        public const string PathNotFound = "path-not-found";

        /// <summary>A required field has no value: its path, its transform or its bank tag gives none.</summary>
        public const string MissingRequired = "missing-required";

        /// <summary>The value is not the shape the field or its transform reads.</summary>
        public const string TypeMismatch = "type-mismatch";

        /// <summary>The text is longer than the field's limit.</summary>
        public const string OverLimit = "over-limit";

        /// <summary>The bank answer the field used is older than the configured age.</summary>
        public const string StaleAnswer = "stale-answer";

        /// <summary>Several bank answers carry the field's tag, so the map used the one with the lowest id.</summary>
        public const string AmbiguousBankTag = "ambiguous-bank-tag";

        /// <summary>The trimmer cannot cut the text to the limit without cutting the first sentence.</summary>
        public const string TrimImpossible = "trim-impossible";
    }
}
