// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

// Derived from nunit.analyzers 4.16.0, src/nunit.analyzers/SourceCommon/SourceCommonConstants.cs, Copyright (c) NUnit, licensed under MIT. Modified by Anointed Automation: adapted to repository style.

namespace AnointedAutomation.Analyzers.NUnit
{
    internal static class SourceCommonConstants
    {
        internal const string PropertyKeyNameOfTarget = nameof(PropertyKeyNameOfTarget);
        internal const string ConsiderNameOfInsteadOfStringConstantMessage = "Consider using nameof({0}) instead of \"{1}\"";
        internal const string SourceIsNotStaticTitle = "The specified source is not static";
        internal const string SourceIsNotStaticMessage = "The specified source '{0}' is not static";
        internal const string SourceIsNotStaticDescription = "The specified source must be static.";
    }
}
