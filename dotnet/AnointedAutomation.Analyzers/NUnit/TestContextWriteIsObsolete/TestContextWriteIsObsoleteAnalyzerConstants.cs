// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

// Derived from NUnit.Analyzers 4.16.0, src/nunit.analyzers/TestContextWriteIsObsolete/TestContextWriteIsObsoleteAnalyzerConstants.cs, Copyright (c) NUnit project, licensed under MIT. Modified by Anointed Automation: renamed to AA ids, adapted to repository style.
namespace AnointedAutomation.Analyzers.NUnit.TestContextWriteIsObsolete
{
    internal static class TestContextWriteIsObsoleteAnalyzerConstants
    {
        public const string Title = "The Write methods on TestContext will be marked as Obsolete and eventually removed";
        public const string Message = "The Write methods are wrappers on TestContext.Out";
        public const string Description = "Direct Write calls should be replaced with Out.Write.";
    }
}
