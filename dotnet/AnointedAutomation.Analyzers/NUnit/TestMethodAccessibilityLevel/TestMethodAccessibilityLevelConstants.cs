// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

// Derived from NUnit.Analyzers 4.16.0, src/nunit.analyzers/TestMethodAccessibilityLevel/TestMethodAccessibilityLevelConstants.cs, Copyright (c) NUnit project, licensed under MIT. Modified by Anointed Automation: renamed to AA ids, adapted to repository style.
namespace AnointedAutomation.Analyzers.NUnit.TestMethodAccessibilityLevel
{
    internal static class TestMethodAccessibilityLevelConstants
    {
        internal const string TestMethodIsNotPublicTitle = "The test or setup/teardown method is not public";
        internal const string TestMethodIsNotPublicMessage = "The test or setup/teardown method is not public and cannot be run";
        internal const string TestMethodIsNotPublicDescription = "The test or setup/teardown method is not public.";
    }
}
