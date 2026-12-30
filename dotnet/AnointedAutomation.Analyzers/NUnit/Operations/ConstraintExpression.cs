// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

// Derived from NUnit.Analyzers 4.16.0, src/nunit.analyzers/Operations/ConstraintExpression.cs, Copyright (c) NUnit, licensed under MIT. Modified by Anointed Automation: adapted to repository style.

using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Operations;
using AnointedAutomation.Analyzers.NUnit.Constants;
using AnointedAutomation.Analyzers.NUnit.Extensions;

namespace AnointedAutomation.Analyzers.NUnit.Operations
{
    internal class ConstraintExpression
    {
        private readonly IOperation? expressionOperation;
        private ConstraintExpressionPart[]? constraintParts;

        public ConstraintExpression(IOperation? expressionOperation)
        {
            this.expressionOperation = expressionOperation;
        }

        public IOperation? Operation => this.expressionOperation;

        public ConstraintExpressionPart[] ConstraintParts
        {
            get
            {
                if (this.constraintParts == null)
                {
                    this.constraintParts = this.expressionOperation == null
                        ? Array.Empty<ConstraintExpressionPart>()
                        : SplitConstraintByOperators(this.expressionOperation)
                            .Select(part => new ConstraintExpressionPart(part))
                            .ToArray();
                }

                return this.constraintParts;
            }
        }

        private static IEnumerable<List<IOperation>> SplitConstraintByOperators(IOperation constraintExpression)
        {
            return SplitConstraintByBinaryOperators(constraintExpression)
                .SelectMany(e => SplitConstraintByConstraintExpressionOperators(e));
        }

        private static IEnumerable<List<IOperation>> SplitConstraintByBinaryOperators(IOperation constraintExpression)
        {
            if (constraintExpression is IConversionOperation conversion)
            {
                constraintExpression = conversion.Operand;
            }

            if (constraintExpression is IBinaryOperation binaryOperation)
            {
                foreach (List<IOperation> leftPart in SplitConstraintByBinaryOperators(binaryOperation.LeftOperand).Select(e => new List<IOperation>(e)))
                {
                    yield return leftPart;
                }

                foreach (List<IOperation> rightPart in SplitConstraintByBinaryOperators(binaryOperation.RightOperand).Select(e => new List<IOperation>(e)))
                {
                    yield return rightPart;
                }
            }
            else
            {
                yield return new List<IOperation> { constraintExpression };
            }
        }

        private static IEnumerable<List<IOperation>>
            SplitConstraintByConstraintExpressionOperators(List<IOperation> constraintExpression)
        {
            List<IOperation> currentPartOperations = new List<IOperation>();

            foreach (IOperation callChainPart in constraintExpression)
            {
                if (IsConstraintExpressionOperator(callChainPart))
                {
                    yield return currentPartOperations;
                    currentPartOperations = new List<IOperation>();
                }
                else
                {
                    currentPartOperations.Add(callChainPart);
                }
            }

            yield return currentPartOperations;
        }

        private static bool IsConstraintExpressionOperator(IOperation operation)
        {
            if (operation is IPropertyReferenceOperation propertyReference)
            {
                string name = propertyReference.Property.Name;

                if (string.Equals(name, NUnitFrameworkConstants.NameOfConstraintExpressionAnd, StringComparison.Ordinal)
                    || string.Equals(name, NUnitFrameworkConstants.NameOfConstraintExpressionOr, StringComparison.Ordinal))
                {
                    return true;
                }
                else if (string.Equals(name, NUnitFrameworkConstants.NameOfConstraintExpressionWith, StringComparison.Ordinal))
                {
                    if (string.Equals(propertyReference.Property.ContainingType.Name, NUnitFrameworkConstants.NameOfConstraint, StringComparison.Ordinal))
                    {
                        return true;
                    }
                }
            }

            return false;
        }
    }
}
