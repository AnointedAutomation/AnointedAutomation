// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

// Derived from NUnit.Analyzers 4.16.0, src/nunit.analyzers/Operations/ConstraintExpressionExtensions.cs, Copyright (c) NUnit, licensed under MIT. Modified by Anointed Automation: adapted to repository style.

namespace AnointedAutomation.Analyzers.NUnit.Operations
{
    internal static class ConstraintExpressionExtensions
    {
        public static bool? IsTrueOrFalse(this ConstraintExpression constraintExpression)
        {
            return constraintExpression.ConstraintParts.Length switch
            {
                0 => true,
                1 => constraintExpression.ConstraintParts[0].IsTrueOrFalse(),
                _ => null
            };
        }
    }
}
