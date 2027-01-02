// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;

namespace AnointedAutomation.Ownership.Analyzers
{
    /// <summary>
    /// The diagnostic ids of the AnointedAutomation.Ownership.Analyzers package.
    /// </summary>
    public static class OwnershipDiagnosticIds
    {
        /// <summary>
        /// The category every diagnostic in this package reports under.
        /// </summary>
        public const string Category = "AnointedAutomation.Ownership";

        /// <summary>
        /// The id used when ownership analysis fails during required validation (AA1000).
        /// </summary>
        public const string InvalidConfiguration = "AA1000";

        /// <summary>
        /// The id reserved for the first rule: AA1000 invalid ownership configuration.
        /// </summary>
        public const string Rule1 = "AA1000";

        /// <summary>
        /// The id reserved for the tenth rule: AA1009 transition conflict.
        /// </summary>
        public const string Rule10 = "AA1009";

        /// <summary>
        /// The id reserved for the eleventh rule: AA1010 shared read.
        /// </summary>
        public const string Rule11 = "AA1010";

        /// <summary>
        /// The id reserved for the twelfth rule: AA1011 implicit copy.
        /// </summary>
        public const string Rule12 = "AA1011";

        /// <summary>
        /// The id reserved for the thirteenth rule: AA1012 lease stale.
        /// </summary>
        public const string Rule13 = "AA1012";

        /// <summary>
        /// The id reserved for the fourteenth rule: AA1013 generation mismatch.
        /// </summary>
        public const string Rule14 = "AA1013";

        /// <summary>
        /// The id reserved for the fifteenth rule: AA1014 abandoned field.
        /// </summary>
        public const string Rule15 = "AA1014";

        /// <summary>
        /// The id reserved for the sixteenth rule: AA1015 moved struct.
        /// </summary>
        public const string Rule16 = "AA1015";

        /// <summary>
        /// The id reserved for the second rule: AA1001 use after move.
        /// </summary>
        public const string Rule2 = "AA1001";

        /// <summary>
        /// The id reserved for the third rule: AA1002 use after release.
        /// </summary>
        public const string Rule3 = "AA1002";

        /// <summary>
        /// The id reserved for the fourth rule: AA1003 double release.
        /// </summary>
        public const string Rule4 = "AA1003";

        /// <summary>
        /// The id reserved for the fifth rule: AA1004 abandoned owner.
        /// </summary>
        public const string Rule5 = "AA1004";

        /// <summary>
        /// The id reserved for the sixth rule: AA1005 implicit alias.
        /// </summary>
        public const string Rule6 = "AA1005";

        /// <summary>
        /// The id reserved for the seventh rule: AA1006 uncertain state.
        /// </summary>
        public const string Rule7 = "AA1006";

        /// <summary>
        /// The id reserved for the eighth rule: AA1007 exclusive write.
        /// </summary>
        public const string Rule8 = "AA1007";

        /// <summary>
        /// The id reserved for the ninth rule: AA1008 unreleased owner exit.
        /// </summary>
        public const string Rule9 = "AA1008";
    }
}