// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Diagnostics;
using Microsoft.CodeAnalysis.Operations;

namespace AnointedAutomation.Ownership.Analyzers.Rules
{
    /// <summary>
    /// AA1011: reports an untracked alias of a tracked owner or lease local.
    /// </summary>
    internal sealed class UntrackedAliasRule : IOwnershipRule
    {
        /// <summary>
        /// Checks the ownership flow result for untracked aliases.
        /// </summary>
        /// <param name="result">The ownership flow result.</param>
        /// <param name="context">The operation block analysis context.</param>
        public void Check(OwnershipFlowResult result, OperationBlockAnalysisContext context)
        {
            foreach (IOperation operation in context.OperationBlocks)
            {
                CheckOperation(result, context, operation);
            }
        }

        private static void CheckInvocation(OwnershipFlowResult result, OperationBlockAnalysisContext context, IInvocationOperation invocation)
        {
            HashSet<ISymbol> seen = new HashSet<ISymbol>(SymbolEqualityComparer.Default);
            for (int i = 0; i < invocation.Arguments.Length; i++)
            {
                IOperation value = invocation.Arguments[i].Value;
                ILocalSymbol? local = GetTrackedAliasSource(result, value);
                if (local == null)
                {
                    continue;
                }

                if (seen.Add(local))
                {
                    continue;
                }

                context.ReportDiagnostic(Diagnostic.Create(
                    OwnershipDescriptors.UntrackedAlias,
                    value.Syntax.GetLocation(),
                    local.Name));
            }
        }

        private static void CheckOperation(OwnershipFlowResult result, OperationBlockAnalysisContext context, IOperation operation)
        {
            if (operation is IAssignmentOperation assignment)
            {
                CheckValue(result, context, assignment.Value, assignment.Value.Syntax.GetLocation());
            }
            else if (operation is IVariableDeclaratorOperation declarator)
            {
                if (declarator.Initializer != null)
                {
                    CheckValue(result, context, declarator.Initializer.Value, declarator.Initializer.Value.Syntax.GetLocation());
                }
            }
            else if (operation is IInvocationOperation invocation)
            {
                CheckInvocation(result, context, invocation);
            }
            else if (operation is ITupleOperation tuple)
            {
                CheckTuple(result, context, tuple);
            }

            foreach (IOperation child in operation.ChildOperations)
            {
                CheckOperation(result, context, child);
            }
        }

        private static void CheckTuple(OwnershipFlowResult result, OperationBlockAnalysisContext context, ITupleOperation tuple)
        {
            foreach (IOperation element in tuple.Elements)
            {
                ILocalSymbol? local = GetTrackedAliasSource(result, element);
                if (local == null)
                {
                    continue;
                }

                context.ReportDiagnostic(Diagnostic.Create(
                    OwnershipDescriptors.UntrackedAlias,
                    element.Syntax.GetLocation(),
                    local.Name));
            }
        }

        private static void CheckValue(OwnershipFlowResult result, OperationBlockAnalysisContext context, IOperation value, Location location)
        {
            ILocalSymbol? local = GetTrackedAliasSource(result, value);
            if (local == null)
            {
                return;
            }

            context.ReportDiagnostic(Diagnostic.Create(
                OwnershipDescriptors.UntrackedAlias,
                location,
                local.Name));
        }

        private static ILocalSymbol? GetTrackedAliasSource(OwnershipFlowResult result, IOperation? operation)
        {
            IOperation? current = Unwrap(operation);
            if (current is not ILocalReferenceOperation reference)
            {
                return null;
            }

            if (!IsTrackedOwnerOrLease(result, reference.Local))
            {
                return null;
            }

            return reference.Local;
        }

        private static bool IsMoveInvocation(IInvocationOperation invocation)
        {
            if (!string.Equals(invocation.TargetMethod.Name, "Move", StringComparison.Ordinal))
            {
                return false;
            }

            if (invocation.TargetMethod.ContainingType == null)
            {
                return false;
            }

            return IsOwnerOrLeaseType(invocation.TargetMethod.ContainingType);
        }

        private static bool IsOwnerOrLeaseType(ITypeSymbol type)
        {
            if (type is not INamedTypeSymbol named || named.ContainingNamespace == null)
            {
                return false;
            }

            string metadataName = named.MetadataName;
            if (!string.Equals(metadataName, "Owner`1", StringComparison.Ordinal)
                && !string.Equals(metadataName, "ReadLease`1", StringComparison.Ordinal)
                && !string.Equals(metadataName, "WriteLease`1", StringComparison.Ordinal))
            {
                return false;
            }

            INamespaceSymbol ns = named.ContainingNamespace;
            return string.Equals(ns.Name, "Ownership", StringComparison.Ordinal)
                && ns.ContainingNamespace != null
                && string.Equals(ns.ContainingNamespace.Name, "AnointedAutomation", StringComparison.Ordinal)
                && ns.ContainingNamespace.ContainingNamespace.IsGlobalNamespace;
        }

        private static bool IsTrackedOwnerOrLease(OwnershipFlowResult result, ILocalSymbol local)
        {
            if (result.Bindings.ContainsKey(local))
            {
                return true;
            }

            return IsOwnerOrLeaseType(local.Type);
        }

        private static IOperation? Unwrap(IOperation? operation)
        {
            while (operation is IConversionOperation conversion)
            {
                operation = conversion.Operand;
            }

            if (operation is IInvocationOperation invocation && IsMoveInvocation(invocation))
            {
                return null;
            }

            return operation;
        }
    }
}
