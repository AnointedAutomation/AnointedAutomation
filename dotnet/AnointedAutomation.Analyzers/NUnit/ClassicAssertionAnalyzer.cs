// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

// Derived from NUnit.Analyzers 4.16.0, src/nunit.analyzers/ClassicAssertionAnalyzer.cs, Copyright (c) NUnit, licensed under MIT. Modified by Anointed Automation: adapted to repository style.

using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Operations;
using AnointedAutomation.Analyzers.NUnit.Extensions;

namespace AnointedAutomation.Analyzers.NUnit
{
    public abstract class ClassicAssertionAnalyzer : BaseAssertionAnalyzer
    {
        protected override bool IsAssert(bool hasClassicAssert, IInvocationOperation invocationOperation)
        {
            INamedTypeSymbol containingType = invocationOperation.TargetMethod.ContainingType;

            return hasClassicAssert ? containingType.IsClassicAssert() : containingType.IsAssert();
        }
    }
}
