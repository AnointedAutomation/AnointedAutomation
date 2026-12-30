// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

// Derived from NUnit.Analyzers 4.16.0, src/nunit.analyzers/DisposeFieldsAndPropertiesInTearDown/DisposeFieldsAndPropertiesInTearDownConstants.cs, Copyright (c) NUnit project, licensed under MIT. Modified by Anointed Automation: renamed to AA ids, adapted to repository style.
namespace AnointedAutomation.Analyzers.NUnit.DisposeFieldsInTearDown
{
    internal static class DisposeFieldsAndPropertiesInTearDownConstants
    {
        internal const string FieldOrPropertyIsNotDisposedInTearDownTitle = "An IDisposable field/property should be Disposed in a TearDown method";
        internal const string FieldOrPropertyIsNotDisposedInTearDownDescription = "An IDisposable field/property should be Disposed in a TearDown method.";
        internal const string FieldOrPropertyIsNotDisposedInTearDownMessageFormat = "The {0} {1} should be Disposed in a method annotated with [{2}]";
    }
}
