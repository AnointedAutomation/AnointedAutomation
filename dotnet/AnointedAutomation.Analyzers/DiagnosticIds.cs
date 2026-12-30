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

        /// <summary>
        /// The category every NUnit ported diagnostic reports under.
        /// </summary>
        public const string NUnitCategory = "AnointedAutomation.NUnit";

        /// <summary>Consider using Assert.That(actual, Is.EqualTo(expected)) instead of ClassicAssert.AreEqual(expected, actual).</summary>
        public const string Rule2005 = "AA0205";

        /// <summary>Consider using Assert.That(actual, Is.Not.EqualTo(expected)) instead of ClassicAssert.AreNotEqual(expected, actual).</summary>
        public const string Rule2006 = "AA0206";

        /// <summary>The actual value should not be a constant.</summary>
        public const string Rule2007 = "AA0207";

        /// <summary>Incorrect IgnoreCase usage.</summary>
        public const string Rule2008 = "AA0208";

        /// <summary>The same value has been provided as both the actual and the expected argument.</summary>
        public const string Rule2009 = "AA0209";

        /// <summary>Consider using Assert.That(actual, Is.SameAs(expected)) instead of ClassicAssert.AreSame(expected, actual).</summary>
        public const string Rule2015 = "AA0215";

        /// <summary>Incompatible types for SameAs constraint.</summary>
        public const string Rule2020 = "AA0220";

        /// <summary>Incompatible types for EqualTo constraint.</summary>
        public const string Rule2021 = "AA0221";

        /// <summary>Missing property required for constraint.</summary>
        public const string Rule2022 = "AA0222";

        /// <summary>Invalid NullConstraint usage.</summary>
        public const string Rule2023 = "AA0223";

        /// <summary>Wrong actual type used with String Constraint.</summary>
        public const string Rule2024 = "AA0224";

        /// <summary>Wrong actual type used with the SomeItemsConstraint with EqualConstraint.</summary>
        public const string Rule2026 = "AA0226";

        /// <summary>Consider using Assert.That(actual, Is.Not.SameAs(expected)) instead of ClassicAssert.AreNotSame(expected, actual).</summary>
        public const string Rule2031 = "AA0231";

        /// <summary>Non-reference types for SameAs constraint.</summary>
        public const string Rule2040 = "AA0240";

        /// <summary>Incompatible types for comparison constraint.</summary>
        public const string Rule2041 = "AA0241";

        /// <summary>Non-delegate actual parameter.</summary>
        public const string Rule2044 = "AA0244";

        /// <summary>Incompatible types for Within constraint.</summary>
        public const string Rule2047 = "AA0247";

        /// <summary>Consider using Assert.That(...) instead of StringAssert(...).</summary>
        public const string Rule2048 = "AA0248";

        /// <summary>Consider using Assert.That(...) instead of CollectionAssert(...).</summary>
        public const string Rule2049 = "AA0249";

        /// <summary>NUnit 4 no longer supports string.Format specification.</summary>
        public const string Rule2050 = "AA0250";

        /// <summary>The constraint is misused.</summary>
        public const string Rule2058 = "AA0258";

        /// <summary>Task result of method should be used.</summary>
        public const string Rule2059 = "AA0259";
    }
}
