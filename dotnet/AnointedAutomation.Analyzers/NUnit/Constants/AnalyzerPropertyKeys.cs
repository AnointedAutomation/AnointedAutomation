// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

// Derived from NUnit.Analyzers 4.16.0, src/nunit.analyzers/Constants/AnalyzerPropertyKeys.cs, Copyright (c) NUnit project, licensed under MIT. Modified by Anointed Automation: renamed to AA ids, adapted to repository style.
namespace AnointedAutomation.Analyzers.NUnit.Constants
{
    internal static class AnalyzerPropertyKeys
    {
        internal const string ModelName = nameof(AnalyzerPropertyKeys.ModelName);
        internal const string ArgsIsArray = nameof(AnalyzerPropertyKeys.ArgsIsArray);
        internal const string MinimumNumberOfArguments = nameof(AnalyzerPropertyKeys.MinimumNumberOfArguments);

        internal const string SupportsEnterMultipleScope = nameof(AnalyzerPropertyKeys.SupportsEnterMultipleScope);

        internal const string SpecificConstraint = nameof(AnalyzerPropertyKeys.SpecificConstraint);

        internal const string IsAsync = nameof(AnalyzerPropertyKeys.IsAsync);
        internal const string IsTaskT = nameof(AnalyzerPropertyKeys.IsTaskT);

        internal const string IsEmptyCandidate = nameof(AnalyzerPropertyKeys.IsEmptyCandidate);
    }
}
