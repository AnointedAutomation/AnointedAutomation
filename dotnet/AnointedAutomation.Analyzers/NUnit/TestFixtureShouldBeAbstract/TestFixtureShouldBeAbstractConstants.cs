// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

// Derived from NUnit.Analyzers 4.16.0, src/nunit.analyzers/TestFixtureShouldBeAbstract/TestFixtureShouldBeAbstractConstants.cs, Copyright (c) NUnit project, licensed under MIT. Modified by Anointed Automation: renamed to AA ids, adapted to repository style.
namespace AnointedAutomation.Analyzers.NUnit.TestFixtureShouldBeAbstract
{
    internal static class TestFixtureShouldBeAbstractConstants
    {
        internal const string Title = "Base TestFixtures should be abstract";
        internal const string Message = "Class {0} is used as a base class and should be abstract";
        internal const string Description = "Base TestFixtures should be abstract to prevent base class tests executing separately.";
    }
}
