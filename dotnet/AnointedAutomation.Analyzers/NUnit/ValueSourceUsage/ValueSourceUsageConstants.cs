// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

// Derived from NUnit.Analyzers 4.16.0, src/nunit.analyzers/ValueSourceUsage/ValueSourceUsageConstants.cs, Copyright (c) NUnit project, licensed under MIT. Modified by Anointed Automation: renamed to AA ids, adapted to repository style.
namespace AnointedAutomation.Analyzers.NUnit.ValueSourceUsage
{
    internal static class ValueSourceUsageConstants
    {
        internal const string SourceDoesNotSpecifyAnExistingMemberTitle = "The ValueSource argument does not specify an existing member";
        internal const string SourceDoesNotSpecifyAnExistingMemberMessage = "The ValueSource argument '{0}' does not specify an existing member";
        internal const string SourceDoesNotSpecifyAnExistingMemberDescription = "The ValueSource argument does not specify an existing member. This will lead to an error at run-time.";

        internal const string ConsiderNameOfInsteadOfStringConstantAnalyzerTitle = "The ValueSource should use nameof operator to specify target";
        internal const string ConsiderNameOfInsteadOfStringConstantDescription = "The ValueSource should use nameof operator to specify target.";


        internal const string MethodExpectParametersTitle = "The target method expects parameters which cannot be supplied by the ValueSource";
        internal const string MethodExpectParametersMessage = "The ValueSource cannot supply parameters, but the target method expects '{0}' parameter(s)";
        internal const string MethodExpectParametersDescription = "The target method expects parameters which cannot be supplied by the ValueSource.";

        internal const string SourceDoesNotReturnIEnumerableTitle = "The source specified by the ValueSource does not return an I(Async)Enumerable or a type that implements I(Async)Enumerable";
        internal const string SourceDoesNotReturnIEnumerableMessage = "The ValueSource does not return an I(Async)Enumerable or a type that implements I(Async)Enumerable. Instead it returns a '{0}'.";
        internal const string SourceDoesNotReturnIEnumerableDescription = "The source specified by the ValueSource must return an I(Async)Enumerable or a type that implements I(Async)Enumerable.";
    }
}
