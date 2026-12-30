// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Diagnostics;
using Microsoft.CodeAnalysis.Operations;

namespace AnointedAutomation.Ownership.Analyzers.Rules
{
    /// <summary>
    /// AA1012: a raw pointer derived from a region lease must not escape the lease.
    /// </summary>
    internal sealed class PointerEscapeRule : IOwnershipRule
    {
        private static readonly string RegionLeaseTypeName = "AnointedAutomation.NativeMemory.RegionLease";

        /// <summary>
        /// Checks the ownership flow result for pointer escape.
        /// </summary>
        /// <param name="result">The ownership flow result.</param>
        /// <param name="context">The operation block analysis context.</param>
        public void Check(OwnershipFlowResult result, OperationBlockAnalysisContext context)
        {
            if (context.OperationBlocks.Length == 0)
            {
                return;
            }

            List<IOperation> allOperations = new List<IOperation>();
            foreach (IOperation block in context.OperationBlocks)
            {
                CollectOperations(block, allOperations);
            }

            Dictionary<ISymbol, ISymbol> pointerLocals = new Dictionary<ISymbol, ISymbol>(SymbolEqualityComparer.Default);
            HashSet<ISymbol> leaseSymbols = new HashSet<ISymbol>(SymbolEqualityComparer.Default);
            foreach (IOperation operation in allOperations)
            {
                RegisterPointerLocals(operation, pointerLocals, leaseSymbols);
            }

            if (pointerLocals.Count == 0)
            {
                return;
            }

            bool strict = IsStrict(context);
            HashSet<ISymbol> endedLeases = new HashSet<ISymbol>(SymbolEqualityComparer.Default);

            foreach (IOperation operation in context.OperationBlocks)
            {
                if (operation.Kind == OperationKind.Invalid)
                {
                    continue;
                }

                bool unsafeContext = IsUnsafeContext(operation);
                bool involvesPointer = InvolvesPointerLocal(operation, pointerLocals);
                if (!unsafeContext && involvesPointer)
                {
                    continue;
                }

                bool report = ShouldReport(operation, pointerLocals, strict, endedLeases);

                if (report)
                {
                    Diagnostic diagnostic = Diagnostic.Create(
                        OwnershipAnalyzer.Rule13,
                        operation.Syntax.GetLocation());
                    context.ReportDiagnostic(diagnostic);
                }

                UpdateEndedLeases(operation, endedLeases, leaseSymbols);
            }
        }

        private static void CollectOperations(IOperation operation, List<IOperation> list)
        {
            list.Add(operation);
            foreach (IOperation child in operation.ChildOperations)
            {
                CollectOperations(child, list);
            }
        }

        private static ISymbol? GetLeaseForOperation(IOperation operation, Dictionary<ISymbol, ISymbol> pointerLocals)
        {
            if (operation is ILocalReferenceOperation localReference && pointerLocals.TryGetValue(localReference.Local, out ISymbol? lease))
            {
                return lease;
            }

            foreach (IOperation child in operation.ChildOperations)
            {
                ISymbol? found = GetLeaseForOperation(child, pointerLocals);
                if (found != null)
                {
                    return found;
                }
            }

            return null;
        }

        private static ISymbol? GetLeaseFromExpression(IOperation? expression, Dictionary<ISymbol, ISymbol> pointerLocals)
        {
            if (expression == null)
            {
                return null;
            }

            ISymbol? result = TryCastAddress(expression, pointerLocals);
            if (result != null)
            {
                return result;
            }

            result = TryBinaryPointer(expression, pointerLocals);
            if (result != null)
            {
                return result;
            }

            result = TryAddressOfValue(expression, pointerLocals);
            if (result != null)
            {
                return result;
            }

            if (expression is ILocalReferenceOperation localReference && pointerLocals.TryGetValue(localReference.Local, out ISymbol? existingLease))
            {
                return existingLease;
            }

            return null;
        }

        private static bool HasSource(IMethodSymbol? method)
        {
            return method != null && method.DeclaringSyntaxReferences.Length > 0;
        }

        private static bool InvolvesPointerLocal(IOperation? operation, Dictionary<ISymbol, ISymbol> pointerLocals)
        {
            if (operation == null)
            {
                return false;
            }

            if (operation is ILocalReferenceOperation localReference && pointerLocals.ContainsKey(localReference.Local))
            {
                return true;
            }

            return operation.ChildOperations.Any(child => InvolvesPointerLocal(child, pointerLocals));
        }

        private static bool IsAssignmentEscape(IAssignmentOperation assignment, Dictionary<ISymbol, ISymbol> pointerLocals)
        {
            bool fieldStore = assignment.Target is IFieldReferenceOperation && InvolvesPointerLocal(assignment.Value, pointerLocals);
            if (fieldStore)
            {
                return true;
            }

            return IsOutParameterStore(assignment, pointerLocals);
        }

        private static bool IsLeaseEndedUse(IOperation operation, Dictionary<ISymbol, ISymbol> pointerLocals, HashSet<ISymbol> endedLeases)
        {
            bool involvesPointer = InvolvesPointerLocal(operation, pointerLocals);
            if (!involvesPointer)
            {
                return false;
            }

            ISymbol? lease = GetLeaseForOperation(operation, pointerLocals);
            if (lease == null)
            {
                return false;
            }

            return endedLeases.Contains(lease);
        }

        private static bool IsLeaseType(ITypeSymbol? type)
        {
            if (type == null)
            {
                return false;
            }

            if (type is INamedTypeSymbol named)
            {
                string metadata = named.ConstructedFrom != null
                    ? named.ConstructedFrom.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat)
                    : named.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat);
                if (metadata.Contains("AnointedAutomation.Ownership.ReadLease`1")
                    || metadata.Contains("AnointedAutomation.Ownership.WriteLease`1"))
                {
                    return true;
                }
            }

            return string.Equals(type.ToDisplayString(), RegionLeaseTypeName, StringComparison.Ordinal);
        }

        private static bool IsOutParameterStore(IAssignmentOperation assignment, Dictionary<ISymbol, ISymbol> pointerLocals)
        {
            if (assignment.Target is not IParameterReferenceOperation parameterReference)
            {
                return false;
            }

            if (parameterReference.Parameter.RefKind != RefKind.Out && parameterReference.Parameter.RefKind != RefKind.Ref)
            {
                return false;
            }

            return InvolvesPointerLocal(assignment.Value, pointerLocals);
        }

        private static bool IsStrict(OperationBlockAnalysisContext context)
        {
            SyntaxTree tree = context.OperationBlocks[0].Syntax.SyntaxTree;
            AnalyzerConfigOptions options = context.Options.AnalyzerConfigOptionsProvider.GetOptions(tree);
            if (options.TryGetValue(OwnershipAnalyzer.StrictKey, out string? value))
            {
                return string.Equals(value, "true", StringComparison.OrdinalIgnoreCase);
            }

            return false;
        }

        private static bool IsUnsafeContext(IOperation operation)
        {
            MethodDeclarationSyntax? method = operation.Syntax.Ancestors().OfType<MethodDeclarationSyntax>().FirstOrDefault();
            if (method == null)
            {
                return false;
            }

            return method.Modifiers.Any(modifier => string.Equals(modifier.Text, "unsafe", StringComparison.Ordinal));
        }

        private static void MarkEndedFromArguments(IInvocationOperation invocation, HashSet<ISymbol> endedLeases, HashSet<ISymbol> leaseSymbols)
        {
            foreach (IOperation value in invocation.Arguments.Select(argument => argument.Value))
            {
                if (value is ILocalReferenceOperation localRef && leaseSymbols.Contains(localRef.Local))
                {
                    endedLeases.Add(localRef.Local);
                }
                if (value is IParameterReferenceOperation paramRef && leaseSymbols.Contains(paramRef.Parameter))
                {
                    endedLeases.Add(paramRef.Parameter);
                }
            }
        }

        private static void ProcessInvocation(IInvocationOperation invocation, HashSet<ISymbol> endedLeases, HashSet<ISymbol> leaseSymbols)
        {
            string name = invocation.TargetMethod.Name;
            bool isEnd = string.Equals(name, "End", StringComparison.Ordinal);
            bool isRelease = string.Equals(name, "Release", StringComparison.Ordinal);
            bool isDispose = string.Equals(name, "Dispose", StringComparison.Ordinal);
            if (!isEnd && !isRelease && !isDispose)
            {
                return;
            }

            MarkEndedFromArguments(invocation, endedLeases, leaseSymbols);

            if (isRelease)
            {
                foreach (ISymbol lease in leaseSymbols)
                {
                    endedLeases.Add(lease);
                }
            }
        }

        private static void RegisterPointerLocals(IOperation operation, Dictionary<ISymbol, ISymbol> pointerLocals, HashSet<ISymbol> leaseSymbols)
        {
            if (operation is IVariableDeclaratorOperation declarator
                && declarator.Symbol.Type is IPointerTypeSymbol
                && declarator.Initializer != null)
            {
                ISymbol? lease = GetLeaseFromExpression(declarator.Initializer.Value, pointerLocals);
                if (lease != null)
                {
                    pointerLocals[declarator.Symbol] = lease;
                    leaseSymbols.Add(lease);
                }
            }
            else if (operation is IAssignmentOperation assignment
                && assignment.Target is ILocalReferenceOperation localReference
                && localReference.Type is IPointerTypeSymbol)
            {
                ISymbol? lease = GetLeaseFromExpression(assignment.Value, pointerLocals);
                if (lease != null)
                {
                    pointerLocals[localReference.Local] = lease;
                    leaseSymbols.Add(lease);
                }
            }

            foreach (IOperation child in operation.ChildOperations)
            {
                RegisterPointerLocals(child, pointerLocals, leaseSymbols);
            }
        }

        private static bool ShouldReport(IOperation operation, Dictionary<ISymbol, ISymbol> pointerLocals, bool strict, HashSet<ISymbol> endedLeases)
        {
            if (operation is IReturnOperation returnOperation && InvolvesPointerLocal(returnOperation.ReturnedValue, pointerLocals))
            {
                return true;
            }

            if (operation is IAssignmentOperation assignment && IsAssignmentEscape(assignment, pointerLocals))
            {
                return true;
            }

            if (operation is IInvocationOperation invocation)
            {
                bool hasPointerArgument = invocation.Arguments.Any(argument => InvolvesPointerLocal(argument.Value, pointerLocals));
                if (hasPointerArgument && strict && !HasSource(invocation.TargetMethod))
                {
                    return true;
                }
            }

            return IsLeaseEndedUse(operation, pointerLocals, endedLeases);
        }

        private static ISymbol? TryAddressOfValue(IOperation expression, Dictionary<ISymbol, ISymbol> pointerLocals)
        {
            if (expression is not IUnaryOperation unary || expression.Kind != OperationKind.AddressOf)
            {
                return null;
            }

            if (unary.Operand is IMemberReferenceOperation memberReference && string.Equals(memberReference.Member.Name, "Value", StringComparison.Ordinal))
            {
                IOperation? receiver = memberReference.Instance;
                if (receiver is ILocalReferenceOperation localRef && IsLeaseType(localRef.Type))
                {
                    return localRef.Local;
                }
                if (receiver is IParameterReferenceOperation paramRef && IsLeaseType(paramRef.Type))
                {
                    return paramRef.Parameter;
                }
            }

            return GetLeaseFromExpression(unary.Operand, pointerLocals);
        }

        private static ISymbol? TryBinaryPointer(IOperation expression, Dictionary<ISymbol, ISymbol> pointerLocals)
        {
            if (expression is not IBinaryOperation binary || binary.Type is not IPointerTypeSymbol)
            {
                return null;
            }

            ISymbol? leftLease = GetLeaseFromExpression(binary.LeftOperand, pointerLocals);
            if (leftLease != null)
            {
                return leftLease;
            }

            return GetLeaseFromExpression(binary.RightOperand, pointerLocals);
        }

        private static ISymbol? TryCastAddress(IOperation expression, Dictionary<ISymbol, ISymbol> pointerLocals)
        {
            if (expression is not IConversionOperation conversion || conversion.Type is not IPointerTypeSymbol)
            {
                return null;
            }

            IOperation operand = conversion.Operand;
            if (operand is IMemberReferenceOperation memberReference && string.Equals(memberReference.Member.Name, "Address", StringComparison.Ordinal))
            {
                IOperation? receiver = memberReference.Instance;
                if (receiver is ILocalReferenceOperation localRef)
                {
                    return localRef.Local;
                }
                if (receiver is IParameterReferenceOperation paramRef)
                {
                    return paramRef.Parameter;
                }
            }

            return GetLeaseFromExpression(operand, pointerLocals);
        }

        private static void UpdateEndedLeases(IOperation operation, HashSet<ISymbol> endedLeases, HashSet<ISymbol> leaseSymbols)
        {
            List<IOperation> all = new List<IOperation>();
            CollectOperations(operation, all);
            foreach (IOperation item in all)
            {
                if (item is IInvocationOperation invocation)
                {
                    ProcessInvocation(invocation, endedLeases, leaseSymbols);
                }
            }
        }
    }
}