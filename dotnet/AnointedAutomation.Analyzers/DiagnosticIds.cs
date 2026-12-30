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

        /// <summary>The individual arguments provided by a TestCaseAttribute must match the type of the corresponding parameter of the method.</summary>
        public const string Rule101 = "AA0101";

        /// <summary>The TestCaseSource should use nameof operator to specify target.</summary>
        public const string Rule102 = "AA0102";

        /// <summary>The TestCaseAttribute provided too few arguments.</summary>
        public const string Rule103 = "AA0103";

        /// <summary>The TestCaseAttribute provided too many arguments.</summary>
        public const string Rule104 = "AA0104";

        /// <summary>The type of the value specified via ExpectedResult must match the return type of the method.</summary>
        public const string Rule105 = "AA0105";

        /// <summary>ExpectedResult must not be specified when the method returns void.</summary>
        public const string Rule106 = "AA0106";

        /// <summary>The method has non-void return type, but no result is expected in ExpectedResult.</summary>
        public const string Rule107 = "AA0107";

        /// <summary>Specifying ParallelScope.Self on assembly level has no effect.</summary>
        public const string Rule108 = "AA0108";

        /// <summary>One may not specify ParallelScope.Children on a non-parameterized test method.</summary>
        public const string Rule109 = "AA0109";

        /// <summary>One may not specify ParallelScope.Fixtures on a test method.</summary>
        public const string Rule110 = "AA0110";

        /// <summary>The TestCaseSource argument does not specify an existing member.</summary>
        public const string Rule111 = "AA0111";

        /// <summary>The async test method must have a non-void return type.</summary>
        public const string Rule112 = "AA0112";

        /// <summary>The async test method must have a non-generic Task return type when no result is expected.</summary>
        public const string Rule113 = "AA0113";

        /// <summary>The async test method must have a Task&lt;T&gt; return type when a result is expected.</summary>
        public const string Rule114 = "AA0114";

        /// <summary>The source type does not implement I(Async)Enumerable.</summary>
        public const string Rule115 = "AA0115";

        /// <summary>The source type does not have a default constructor.</summary>
        public const string Rule116 = "AA0116";

        /// <summary>The specified source is not static.</summary>
        public const string Rule117 = "AA0117";

        /// <summary>The number of parameters provided by the TestCaseSource does not match the number of parameters in the target method.</summary>
        public const string Rule118 = "AA0118";

        /// <summary>The source specified by the TestCaseSource does not return an I(Async)Enumerable or a type that implements I(Async)Enumerable.</summary>
        public const string Rule119 = "AA0119";

        /// <summary>The TestCaseSource provides parameters to a source - field or property - that expects no parameters.</summary>
        public const string Rule120 = "AA0120";
        /// <summary>The ValueSource should use nameof operator to specify target (replaces NUnit1021).</summary>
        public const string Rule121 = "AA0121";

        /// <summary>The specified source is not static (replaces NUnit1022).</summary>
        public const string Rule122 = "AA0122";

        /// <summary>The target method expects parameters which cannot be supplied by the ValueSource (replaces NUnit1023).</summary>
        public const string Rule123 = "AA0123";

        /// <summary>The source specified by the ValueSource does not return an I(Async)Enumerable (replaces NUnit1024).</summary>
        public const string Rule124 = "AA0124";

        /// <summary>The ValueSource argument does not specify an existing member (replaces NUnit1025).</summary>
        public const string Rule125 = "AA0125";

        /// <summary>The test or setup/teardown method is not public (replaces NUnit1026).</summary>
        public const string Rule126 = "AA0126";

        /// <summary>The test method has parameters, but no arguments are supplied by attributes (replaces NUnit1027).</summary>
        public const string Rule127 = "AA0127";

        /// <summary>The number of parameters provided by the TestCaseSource does not match the number of parameters in the test method (replaces NUnit1029).</summary>
        public const string Rule129 = "AA0129";

        /// <summary>The type of parameter provided by the TestCaseSource does not match the type of the parameter in the test method (replaces NUnit1030).</summary>
        public const string Rule130 = "AA0130";

        /// <summary>The individual arguments provided by a ValuesAttribute must match the type of the corresponding parameter (replaces NUnit1031).</summary>
        public const string Rule131 = "AA0131";

        /// <summary>An IDisposable field or property should be disposed in a TearDown method (replaces NUnit1032).</summary>
        public const string Rule132 = "AA0132";

        /// <summary>The Write methods on TestContext will be marked as obsolete and eventually removed (replaces NUnit1033).</summary>
        public const string Rule133 = "AA0133";

        /// <summary>Base TestFixtures should be abstract (replaces NUnit1034).</summary>
        public const string Rule134 = "AA0134";

        /// <summary>The step parameter to Range cannot be zero (replaces NUnit1035).</summary>
        public const string Rule135 = "AA0135";

        /// <summary>The value for from must be less than to when step is positive (replaces NUnit1036).</summary>
        public const string Rule136 = "AA0136";

        /// <summary>The value for from must be greater than to when step is negative (replaces NUnit1037).</summary>
        public const string Rule137 = "AA0137";

        /// <summary>The type of the attribute values does not match the parameter type (replaces NUnit1038).</summary>
        public const string Rule138 = "AA0138";

        /// <summary>OneTimeSetUp and OneTimeTearDown methods must be static with InstancePerTestCase (replaces NUnit1039).</summary>
        public const string Rule139 = "AA0139";
    }
}
