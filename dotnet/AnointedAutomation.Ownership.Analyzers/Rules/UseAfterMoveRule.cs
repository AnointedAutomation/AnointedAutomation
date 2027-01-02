// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Diagnostics;
using Microsoft.CodeAnalysis.Operations;

namespace AnointedAutomation.Ownership.Analyzers.Rules
{
    /// <summary>
    /// AA1001: use after move rule checker.
    /// </summary>
    internal sealed class UseAfterMoveRule : IOwnershipRule
    {
        /// <summary>
        /// Checks the ownership flow result for use after move.
        /// </summary>
        /// <param name="result">The ownership flow result.</param>
        /// <param name="context">The operation block analysis context.</param>
        public void Check(OwnershipFlowResult result, OperationBlockAnalysisContext context)
        {
            List<IOperation> operations = CollectOperations(context.OperationBlocks);
            operations.Sort((a, b) => a.Syntax.Span.Start.CompareTo(b.Syntax.Span.Start));

            HashSet<ISymbol> moved = new HashSet<ISymbol>(SymbolEqualityComparer.Default);
            foreach (IOperation operation in operations)
            {
                ProcessOperation(operation, moved, context);
            }
        }

        private static void Collect(IOperation operation, List<IOperation> operations)
        {
            if (operation == null || operation.Syntax == null)
            {
                return;
            }

            operations.Add(operation);
            foreach (IOperation child in operation.ChildOperations)
            {
                Collect(child, operations);
            }
        }

        private static List<IOperation> CollectOperations(ImmutableArray<IOperation> blocks)
        {
            List<IOperation> operations = new List<IOperation>();
            foreach (IOperation block in blocks)
            {
                Collect(block, operations);
            }

            return operations;
        }

        private static ISymbol? GetReceiverSymbol(IOperation? instance)
        {
            if (instance is ILocalReferenceOperation localReference)
            {
                return localReference.Local;
            }

            if (instance is IParameterReferenceOperation parameterReference)
            {
                return parameterReference.Parameter;
            }

            if (instance is IFieldReferenceOperation fieldReference)
            {
                return fieldReference.Field;
            }

            return null;
        }

        private static void ProcessOperation(IOperation operation, HashSet<ISymbol> moved, OperationBlockAnalysisContext context)
        {
            if (operation is IInvocationOperation invocation &&
                string.Equals(invocation.TargetMethod.Name, "Move", StringComparison.Ordinal))
            {
                ISymbol? receiver = GetReceiverSymbol(invocation.Instance);
                if (receiver != null)
                {
                    moved.Add(receiver);
                }

                return;
            }

            if (operation is IPropertyReferenceOperation propertyReference &&
                string.Equals(propertyReference.Property.Name, "Value", StringComparison.Ordinal))
            {
                ISymbol? receiver = GetReceiverSymbol(propertyReference.Instance);
                if (receiver != null && moved.Contains(receiver))
                {
                    Diagnostic diagnostic = Diagnostic.Create(
                        OwnershipAnalyzer.Rule2,
                        propertyReference.Syntax.GetLocation(),
                        "Use after move");

                    context.ReportDiagnostic(diagnostic);
                }
            }
        }
    }
}