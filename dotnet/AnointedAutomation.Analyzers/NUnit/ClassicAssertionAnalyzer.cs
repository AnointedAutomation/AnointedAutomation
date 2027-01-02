// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

// Derived from NUnit.Analyzers 4.16.0, src/nunit.analyzers/ClassicAssertionAnalyzer.cs, Copyright (c) NUnit, licensed under MIT. Modified by Anointed Automation: adapted to repository style.

using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Operations;
using AnointedAutomation.Analyzers.NUnit.Extensions;

namespace AnointedAutomation.Analyzers.NUnit
{
    /// <summary>
    /// Base class for analyzers that recognize classic NUnit assert methods.
    /// </summary>
    public abstract class ClassicAssertionAnalyzer : BaseAssertionAnalyzer
    {
        /// <summary>
        /// Decides whether the invocation is a classic assert when requested, or a modern assert otherwise.
        /// </summary>
        /// <param name="hasClassicAssert">Whether classic assert methods are part of the NUnit version.</param>
        /// <param name="invocationOperation">The invocation to inspect.</param>
        /// <returns>True when the invocation is an assert.</returns>
        protected override bool IsAssert(bool hasClassicAssert, IInvocationOperation invocationOperation)
        {
            INamedTypeSymbol containingType = invocationOperation.TargetMethod.ContainingType;

            return hasClassicAssert ? containingType.IsClassicAssert() : containingType.IsAssert();
        }
    }
}
