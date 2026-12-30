// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

// Derived from NUnit.Analyzers 4.16.0, src/nunit.analyzers/ValuesUsage/ValuesUsageAnalyzerConstants.cs, Copyright (c) NUnit project, licensed under MIT. Modified by Anointed Automation: renamed to AA ids, adapted to repository style.
namespace AnointedAutomation.Analyzers.NUnit.ValuesUsage
{
    internal static class ValuesUsageAnalyzerConstants
    {
        internal const string ParameterTypeMismatchTitle = "The individual arguments provided by a ValuesAttribute must match the type of the corresponding parameter of the method";
        internal const string ParameterTypeMismatchMessage = "The value of the argument at position '{0}' of type {1} cannot be assigned to the parameter '{2}' of type {3}";
        internal const string ParameterTypeMismatchDescription = "The individual arguments provided by a ValuesAttribute must match the type of the corresponding parameter of the method.";
    }
}
