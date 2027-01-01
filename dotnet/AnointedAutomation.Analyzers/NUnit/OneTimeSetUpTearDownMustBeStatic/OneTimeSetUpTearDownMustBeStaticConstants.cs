// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

// Derived from NUnit.Analyzers 4.16.0, src/nunit.analyzers/OneTimeSetUpTearDownMustBeStatic/OneTimeSetUpTearDownMustBeStaticConstants.cs, Copyright (c) NUnit project, licensed under MIT. Modified by Anointed Automation: renamed to AA ids, adapted to repository style.
namespace AnointedAutomation.Analyzers.NUnit.OneTimeSetUpTearDownMustBeStatic
{
    internal static class OneTimeSetUpTearDownMustBeStaticConstants
    {
        internal const string Title = "OneTimeSetUp and OneTimeTearDown methods must be static with InstancePerTestCase";
        internal const string Message = "OneTimeSetUp and OneTimeTearDown methods must be static when using LifeCycle.InstancePerTestCase";
        internal const string Description = "OneTimeSetUp and OneTimeTearDown methods must be static when the fixture lifecycle is InstancePerTestCase.";
    }
}
