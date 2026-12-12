// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

namespace AnointedAutomation.GrantKit.Mapping
{
    /// <summary>
    /// The stable codes a mapping and trimming run reports. A later issue uses these names and adds none.
    /// </summary>
    public static class FindingCodes
    {
        /// <summary>A required field has no value.</summary>
        public const string MissingRequired = "missing-required";

        /// <summary>The program data has no value at the source path.</summary>
        public const string PathNotFound = "path-not-found";

        /// <summary>The program data value is not the field's type.</summary>
        public const string TypeMismatch = "type-mismatch";

        /// <summary>The value is longer than the funder's limit.</summary>
        public const string OverLimit = "over-limit";

        /// <summary>The answer has not been reviewed recently enough.</summary>
        public const string StaleAnswer = "stale-answer";

        /// <summary>The text cannot be cut to the funder's limit without losing meaning.</summary>
        public const string TrimImpossible = "trim-impossible";

        /// <summary>The organization profile has a field the kit does not know.</summary>
        public const string ProfileUnknownField = "profile-unknown-field";

        /// <summary>The organization profile has an invalid employer identification number.</summary>
        public const string ProfileInvalidEin = "profile-invalid-ein";

        /// <summary>A sensitive value was kept out of the report.</summary>
        public const string SensitiveExcluded = "sensitive-excluded";

        /// <summary>More than one answer carries the field's bank tag, so the lowest id was used.</summary>
        public const string AmbiguousBankTag = "ambiguous-bank-tag";
    }
}
