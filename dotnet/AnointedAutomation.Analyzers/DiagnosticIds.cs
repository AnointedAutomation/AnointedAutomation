// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;

namespace AnointedAutomation.Analyzers
{
    /// <summary>
    /// The diagnostic ids of the Anointed Automation analyzers. The analyzer project and the code-fix project share
    /// this file (the code-fix project links it), so an id is written once.
    /// </summary>
    public static class DiagnosticIds
    {
        /// <summary>
        /// The category every diagnostic in this package reports under.
        /// </summary>
        public const string Category = "AnointedAutomation.Rules";

        /// <summary>
        /// The id of the error a rule reports when an option value cannot be read. It is not a rule: it never fires on
        /// source, only on a malformed .editorconfig value.
        /// </summary>
        public const string InvalidOption = "AA9000";

        /// <summary>
        /// The id reserved for the first rule. The rule issue declares its descriptor and its title; the id does not
        /// change.
        /// </summary>
        public const string Rule1 = "AA0001";

        /// <summary>Order sections, accessibility groups and events.</summary>
        public const string Rule11 = "AA0011";

        /// <summary>Alphabetize fields within each group.</summary>
        public const string Rule12 = "AA0012";

        /// <summary>Alphabetize properties within each accessibility group.</summary>
        public const string Rule13 = "AA0013";

        /// <summary>Alphabetize methods within each accessibility group.</summary>
        public const string Rule14 = "AA0014";

        /// <summary>Place instance value fields before reference fields.</summary>
        public const string Rule15 = "AA0015";

        /// <summary>Order constructors by increasing parameter count.</summary>
        public const string Rule16 = "AA0016";

        /// <summary>Keep overloads together within each accessibility group.</summary>
        public const string Rule17 = "AA0017";

        /// <summary>Alphabetize nested types.</summary>
        public const string Rule18 = "AA0018";

        /// <summary>Keep a method, constructor, local function or delegate to the maximum parameter count, unless a smaller overload exists.</summary>
        public const string Rule19 = "AA0019";

        /// <summary>
        /// The id reserved for the second rule.
        /// </summary>
        public const string Rule2 = "AA0002";

        /// <summary>
        /// The id reserved for the third rule.
        /// </summary>
        public const string Rule3 = "AA0003";

        /// <summary>
        /// The id reserved for the fourth rule.
        /// </summary>
        public const string Rule4 = "AA0004";

        /// <summary>
        /// The id reserved for the fifth rule.
        /// </summary>
        public const string Rule5 = "AA0005";

        /// <summary>
        /// The id reserved for the sixth rule.
        /// </summary>
        public const string Rule6 = "AA0006";

        /// <summary>
        /// The id reserved for the seventh rule.
        /// </summary>
        public const string Rule7 = "AA0007";

        /// <summary>Suppress nullable warnings after a NUnit null assertion (replaces NUnit3001).</summary>
        public const string Rule301 = "AA0301";

        /// <summary>Suppress CS8618 when a field or property is initialized in SetUp or OneTimeSetUp (replaces NUnit3002).</summary>
        public const string Rule302 = "AA0302";

        /// <summary>Suppress CA1812 for an NUnit test fixture or test data source (replaces NUnit3003).</summary>
        public const string Rule303 = "AA0303";

        /// <summary>Suppress CA1001 for an NUnit fixture that disposes its fields in TearDown (replaces NUnit3004).</summary>
        public const string Rule304 = "AA0304";
    }
}
