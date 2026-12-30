// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

// Derived from NUnit.Analyzers 4.16.0, src/nunit.analyzers/Constants/NUnitFrameworkConstants.cs, NUnitLegacyFrameworkConstants.cs and NUnitV4FrameworkConstants.cs, Copyright (c) NUnit Project, licensed under MIT. Modified by Anointed Automation: renamed to AA0301-AA0304, adapted to repository style.

using System;

namespace AnointedAutomation.Analyzers.NUnit
{
    /// <summary>
    /// The NUnit names the ported suppressors read from metadata, so the analyzer package has no reference to
    /// NUnit itself.
    /// </summary>
    internal static class NUnitConstants
    {
        internal const string NameOfAssert = "Assert";
        internal const string NameOfAssume = "Assume";
        internal const string NameOfAssertThat = "That";
        internal const string NameOfAssertCatch = "Catch";
        internal const string NameOfAssertCatchAsync = "CatchAsync";
        internal const string NameOfAssertThrows = "Throws";
        internal const string NameOfAssertThrowsAsync = "ThrowsAsync";
        internal const string NameOfMultiple = "Multiple";
        internal const string NameOfMultipleAsync = "MultipleAsync";
        internal const string NameOfEnterMultipleScope = "EnterMultipleScope";
        internal const string NameOfSetUpAttribute = "SetUpAttribute";
        internal const string NameOfOneTimeSetUpAttribute = "OneTimeSetUpAttribute";
        internal const string NameOfTearDownAttribute = "TearDownAttribute";
        internal const string NameOfOneTimeTearDownAttribute = "OneTimeTearDownAttribute";

        internal const string NameOfClassicAssert = "ClassicAssert";
        internal const string NameOfAssertNotNull = "NotNull";
        internal const string NameOfAssertIsNotNull = "IsNotNull";
        internal const string NameOfAssertTrue = "True";
        internal const string NameOfAssertIsTrue = "IsTrue";

        internal const string FullNameOfTypeTestCaseSourceAttribute = "NUnit.Framework.TestCaseSourceAttribute";
        internal const string FullNameOfTypeTestFixtureSourceAttribute = "NUnit.Framework.TestFixtureSourceAttribute";
        internal const string FullNameOfTypeOneTimeSetUpAttribute = "NUnit.Framework.OneTimeSetUpAttribute";
        internal const string FullNameOfTypeOneTimeTearDownAttribute = "NUnit.Framework.OneTimeTearDownAttribute";
        internal const string FullNameOfTypeSetUpAttribute = "NUnit.Framework.SetUpAttribute";
        internal const string FullNameOfTypeTearDownAttribute = "NUnit.Framework.TearDownAttribute";
        internal const string FullNameOfFixtureLifeCycleAttribute = "NUnit.Framework.FixtureLifeCycleAttribute";
        internal const string FullNameOfLifeCycle = "NUnit.Framework.LifeCycle";
        internal const string FullNameOfTypeISimpleTestBuilder = "NUnit.Framework.Interfaces.ISimpleTestBuilder";
        internal const string FullNameOfTypeITestBuilder = "NUnit.Framework.Interfaces.ITestBuilder";
        internal const string FullNameOfTypeIFixtureBuilder = "NUnit.Framework.Interfaces.IFixtureBuilder";

        internal const string AdditionalOneTimeSetUpKey = "dotnet_diagnostic.NUnit.additional_one_time_setup_methods";
        internal const string AdditionalOneTimeTearDownKey = "dotnet_diagnostic.NUnit.additional_one_time_teardown_methods";
        internal const string AdditionalSetUpKey = "dotnet_diagnostic.NUnit.additional_setup_methods";
        internal const string AdditionalTearDownKey = "dotnet_diagnostic.NUnit.additional_teardown_methods";
        internal const string SearchAllCodeKey = "dotnet_diagnostic.NUnit3003.search_all_code_for_use_as_data_source";

        internal static readonly char[] AdditionalMethodsSeparators = { ',', ';', ' ' };

        internal static bool EqualsOrdinal(string? left, string right)
        {
            return string.Equals(left, right, StringComparison.Ordinal);
        }
    }
}
