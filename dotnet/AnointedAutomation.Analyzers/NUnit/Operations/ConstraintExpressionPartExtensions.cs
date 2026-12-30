// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

// Derived from NUnit.Analyzers 4.16.0, src/nunit.analyzers/Operations/ConstraintExpressionPartExtensions.cs, Copyright (c) NUnit, licensed under MIT. Modified by Anointed Automation: adapted to repository style.

using System.Linq;
using AnointedAutomation.Analyzers.NUnit.Constants;

namespace AnointedAutomation.Analyzers.NUnit.Operations
{
    internal static class ConstraintExpressionPartExtensions
    {
        public static bool HasCustomComparer(this ConstraintExpressionPart constraintPartExpression)
        {
            return constraintPartExpression.GetSuffixesNames().Any(s => s is NUnitFrameworkConstants.NameOfEqualConstraintUsing);
        }

        public static bool? IsTrueOrFalse(this ConstraintExpressionPart constraintExpressionPart)
        {
            int notCount = constraintExpressionPart.GetPrefixesNames().Count(name => name is NUnitFrameworkConstants.NameOfIsNot);
            bool not = notCount % 2 == 1;

            return constraintExpressionPart.GetConstraintName() switch
            {
                NUnitFrameworkConstants.NameOfIsTrue => !not,
                NUnitFrameworkConstants.NameOfIsFalse => not,
                _ => null,
            };
        }
    }
}
