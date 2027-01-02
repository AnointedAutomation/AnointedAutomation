// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.FlowAnalysis;
using Microsoft.CodeAnalysis.Operations;

namespace AnointedAutomation.Ownership.Analyzers
{
    /// <summary>
    /// Collects escape sites for lease-derived and owner-bound values in a method body.
    /// </summary>
    internal static class EscapeAnalysis
    {
        /// <summary>
        /// Scans a method body for values that escape their ownership scope.
        /// </summary>
        /// <param name="cfg">The control-flow graph of the method body.</param>
        /// <returns>The escape sites found in the body.</returns>
        internal static ImmutableArray<EscapeSite> Scan(ControlFlowGraph cfg)
        {
            IMethodSymbol? methodSymbol = OwnershipFlowAnalysis.GetMethodSymbol(cfg);
            IOperation root = cfg.OriginalOperation;
            HashSet<ISymbol> ownerSymbols = new HashSet<ISymbol>(SymbolEqualityComparer.Default);
            HashSet<ISymbol> leaseSymbols = new HashSet<ISymbol>(SymbolEqualityComparer.Default);
            CollectClassifiedSymbols(root, ownerSymbols, leaseSymbols);
            if (methodSymbol != null)
            {
                ClassifyParameters(methodSymbol, ownerSymbols, leaseSymbols);
            }

            HashSet<ISymbol> leaseDerivedSymbols = new HashSet<ISymbol>(SymbolEqualityComparer.Default);
            bool changed = true;
            while (changed)
            {
                changed = CollectLeaseDerivedSymbols(root, leaseSymbols, leaseDerivedSymbols);
            }

            List<EscapeSite> escapes = new List<EscapeSite>();
            ScanOperation(
                root,
                methodSymbol,
                ownerSymbols,
                leaseSymbols,
                leaseDerivedSymbols,
                escapes,
                new HashSet<ISymbol>(SymbolEqualityComparer.Default));

            return escapes.ToImmutableArray();
        }

        private static void AddEscape(List<EscapeSite> escapes, EscapeSite site)
        {
            foreach (EscapeSite existing in escapes)
            {
                if (existing.Kind == site.Kind
                    && existing.ValueKind == site.ValueKind
                    && existing.Location.SourceSpan.Equals(site.Location.SourceSpan)
                    && existing.Location.SourceTree == site.Location.SourceTree)
                {
                    return;
                }
            }

            escapes.Add(site);
        }

        private static void Classify(
            ITypeSymbol? type,
            ISymbol symbol,
            HashSet<ISymbol> ownerSymbols,
            HashSet<ISymbol> leaseSymbols)
        {
            if (OwnershipSymbols.IsOwnerType(type))
            {
                ownerSymbols.Add(symbol);
            }
            else if (OwnershipSymbols.IsLeaseType(type))
            {
                leaseSymbols.Add(symbol);
            }
        }

        private static void ClassifyParameters(
            IMethodSymbol methodSymbol,
            HashSet<ISymbol> ownerSymbols,
            HashSet<ISymbol> leaseSymbols)
        {
            foreach (IParameterSymbol parameter in methodSymbol.Parameters)
            {
                Classify(parameter.Type, parameter, ownerSymbols, leaseSymbols);
            }
        }

        private static void CollectClassifiedSymbols(
            IOperation operation,
            HashSet<ISymbol> ownerSymbols,
            HashSet<ISymbol> leaseSymbols)
        {
            if (operation is IVariableDeclaratorOperation declarator)
            {
                Classify(declarator.Symbol.Type, declarator.Symbol, ownerSymbols, leaseSymbols);
            }
            else if (operation is IAnonymousFunctionOperation anonymousFunction)
            {
                ClassifyParameters(anonymousFunction.Symbol, ownerSymbols, leaseSymbols);
            }
            else if (operation is ILocalFunctionOperation localFunction)
            {
                ClassifyParameters(localFunction.Symbol, ownerSymbols, leaseSymbols);
            }

            foreach (IOperation child in operation.ChildOperations)
            {
                CollectClassifiedSymbols(child, ownerSymbols, leaseSymbols);
            }
        }

        private static bool CollectLeaseDerivedSymbols(
            IOperation operation,
            HashSet<ISymbol> leaseSymbols,
            HashSet<ISymbol> leaseDerivedSymbols)
        {
            bool changed = MarkLeaseDerived(operation, leaseSymbols, leaseDerivedSymbols);
            foreach (IOperation child in operation.ChildOperations)
            {
                changed |= CollectLeaseDerivedSymbols(child, leaseSymbols, leaseDerivedSymbols);
            }

            return changed;
        }

        private static EscapeSite CreateSite(EscapeSiteKind kind, IOperation value, EscapeValueKind valueKind)
        {
            return new EscapeSite(kind, value.Syntax.GetLocation(), valueKind)
            {
                IsCopy = valueKind == EscapeValueKind.Lease && OwnershipSymbols.IsCopyType(value.Type),
                Operation = value
            };
        }

        private static ESymbolKind GetExpressionKind(
            IOperation operation,
            HashSet<ISymbol> ownerSymbols,
            HashSet<ISymbol> leaseSymbols,
            HashSet<ISymbol> leaseDerivedSymbols,
            HashSet<ISymbol> suppressedOuterSymbols)
        {
            if (IsLeaseDerived(operation, leaseSymbols, leaseDerivedSymbols, suppressedOuterSymbols))
            {
                return ESymbolKind.Lease;
            }

            if (IsOwnerBound(operation, ownerSymbols, suppressedOuterSymbols))
            {
                return ESymbolKind.Owner;
            }

            return ESymbolKind.None;
        }

        private static ESymbolKind GetSymbolKind(
            ISymbol symbol,
            HashSet<ISymbol> ownerSymbols,
            HashSet<ISymbol> leaseSymbols,
            HashSet<ISymbol> leaseDerivedSymbols)
        {
            if (leaseSymbols.Contains(symbol) || leaseDerivedSymbols.Contains(symbol))
            {
                return ESymbolKind.Lease;
            }

            if (ownerSymbols.Contains(symbol))
            {
                return ESymbolKind.Owner;
            }

            return ESymbolKind.None;
        }

        private static bool HasReturnOwnershipAttribute(IMethodSymbol methodSymbol)
        {
            return methodSymbol.GetReturnTypeAttributes().Any(attribute => OwnershipSymbols.IsOwnershipAttribute(attribute, "ReturnsOwnership"));
        }

        private static bool IsDeclaredInside(ISymbol symbol, SyntaxNode functionSyntax)
        {
            foreach (SyntaxReference reference in symbol.DeclaringSyntaxReferences)
            {
                if (reference.SyntaxTree == functionSyntax.SyntaxTree && functionSyntax.Span.Contains(reference.Span))
                {
                    return true;
                }
            }

            return false;
        }

        private static bool IsLeaseDerived(
            IOperation operation,
            HashSet<ISymbol> leaseSymbols,
            HashSet<ISymbol> leaseDerivedSymbols,
            HashSet<ISymbol>? suppressedOuterSymbols = null)
        {
            if (operation is IConversionOperation conversion)
            {
                return IsLeaseDerived(conversion.Operand, leaseSymbols, leaseDerivedSymbols, suppressedOuterSymbols);
            }

            if (operation is IParenthesizedOperation parenthesized)
            {
                return IsLeaseDerived(parenthesized.Operand, leaseSymbols, leaseDerivedSymbols, suppressedOuterSymbols);
            }

            if (operation is IConditionalOperation conditional)
            {
                return IsLeaseDerivedConditional(conditional, leaseSymbols, leaseDerivedSymbols, suppressedOuterSymbols);
            }

            if (operation is ILocalReferenceOperation localReference)
            {
                return IsTrackedLease(localReference.Local, leaseSymbols, leaseDerivedSymbols, suppressedOuterSymbols);
            }

            if (operation is IParameterReferenceOperation parameterReference)
            {
                return IsTrackedLease(parameterReference.Parameter, leaseSymbols, leaseDerivedSymbols, suppressedOuterSymbols);
            }

            if (operation is IPropertyReferenceOperation propertyReference)
            {
                return IsLeaseDerivedProperty(propertyReference, leaseSymbols, leaseDerivedSymbols, suppressedOuterSymbols);
            }

            if (operation is IFieldReferenceOperation fieldReference)
            {
                return IsLeaseDerivedField(fieldReference, leaseSymbols, leaseDerivedSymbols, suppressedOuterSymbols);
            }

            if (operation is IArrayElementReferenceOperation arrayElement)
            {
                return IsLeaseDerived(arrayElement.ArrayReference, leaseSymbols, leaseDerivedSymbols, suppressedOuterSymbols);
            }

            return false;
        }

        private static bool IsLeaseDerivedConditional(
            IConditionalOperation conditional,
            HashSet<ISymbol> leaseSymbols,
            HashSet<ISymbol> leaseDerivedSymbols,
            HashSet<ISymbol>? suppressedOuterSymbols)
        {
            if (conditional.WhenTrue == null || conditional.WhenFalse == null)
            {
                return false;
            }

            return IsLeaseDerived(conditional.WhenTrue, leaseSymbols, leaseDerivedSymbols, suppressedOuterSymbols)
                || IsLeaseDerived(conditional.WhenFalse, leaseSymbols, leaseDerivedSymbols, suppressedOuterSymbols);
        }

        private static bool IsLeaseDerivedField(
            IFieldReferenceOperation fieldReference,
            HashSet<ISymbol> leaseSymbols,
            HashSet<ISymbol> leaseDerivedSymbols,
            HashSet<ISymbol>? suppressedOuterSymbols)
        {
            return fieldReference.Instance != null
                && IsLeaseDerived(fieldReference.Instance, leaseSymbols, leaseDerivedSymbols, suppressedOuterSymbols);
        }

        private static bool IsLeaseDerivedProperty(
            IPropertyReferenceOperation propertyReference,
            HashSet<ISymbol> leaseSymbols,
            HashSet<ISymbol> leaseDerivedSymbols,
            HashSet<ISymbol>? suppressedOuterSymbols)
        {
            if (string.Equals(propertyReference.Property.Name, "Value", StringComparison.Ordinal)
                && IsLeaseRoot(propertyReference.Instance, leaseSymbols, leaseDerivedSymbols, suppressedOuterSymbols))
            {
                return true;
            }

            return propertyReference.Instance != null
                && IsLeaseDerived(propertyReference.Instance, leaseSymbols, leaseDerivedSymbols, suppressedOuterSymbols);
        }

        private static bool IsLeaseRoot(
            IOperation? operation,
            HashSet<ISymbol> leaseSymbols,
            HashSet<ISymbol> leaseDerivedSymbols,
            HashSet<ISymbol>? suppressedOuterSymbols)
        {
            if (operation is IConversionOperation conversion)
            {
                return IsLeaseRoot(conversion.Operand, leaseSymbols, leaseDerivedSymbols, suppressedOuterSymbols);
            }

            if (operation is IParenthesizedOperation parenthesized)
            {
                return IsLeaseRoot(parenthesized.Operand, leaseSymbols, leaseDerivedSymbols, suppressedOuterSymbols);
            }

            if (operation is ILocalReferenceOperation localReference)
            {
                return IsTrackedLease(localReference.Local, leaseSymbols, leaseDerivedSymbols, suppressedOuterSymbols);
            }

            if (operation is IParameterReferenceOperation parameterReference)
            {
                return IsTrackedLease(parameterReference.Parameter, leaseSymbols, leaseDerivedSymbols, suppressedOuterSymbols);
            }

            return false;
        }

        private static bool IsOwnerBound(
            IOperation operation,
            HashSet<ISymbol> ownerSymbols,
            HashSet<ISymbol> suppressedOuterSymbols)
        {
            if (operation is IConversionOperation conversion)
            {
                return IsOwnerBound(conversion.Operand, ownerSymbols, suppressedOuterSymbols);
            }

            if (operation is IParenthesizedOperation parenthesized)
            {
                return IsOwnerBound(parenthesized.Operand, ownerSymbols, suppressedOuterSymbols);
            }

            if (operation is IConditionalOperation conditional)
            {
                return IsOwnerBoundConditional(conditional, ownerSymbols, suppressedOuterSymbols);
            }

            if (operation is ILocalReferenceOperation localReference)
            {
                return IsTrackedOwner(localReference.Local, ownerSymbols, suppressedOuterSymbols);
            }

            if (operation is IParameterReferenceOperation parameterReference)
            {
                return IsTrackedOwner(parameterReference.Parameter, ownerSymbols, suppressedOuterSymbols);
            }

            return false;
        }

        private static bool IsOwnerBoundConditional(
            IConditionalOperation conditional,
            HashSet<ISymbol> ownerSymbols,
            HashSet<ISymbol> suppressedOuterSymbols)
        {
            if (conditional.WhenTrue == null || conditional.WhenFalse == null)
            {
                return false;
            }

            return IsOwnerBound(conditional.WhenTrue, ownerSymbols, suppressedOuterSymbols)
                || IsOwnerBound(conditional.WhenFalse, ownerSymbols, suppressedOuterSymbols);
        }

        private static bool IsTrackedLease(
            ISymbol symbol,
            HashSet<ISymbol> leaseSymbols,
            HashSet<ISymbol> leaseDerivedSymbols,
            HashSet<ISymbol>? suppressedOuterSymbols)
        {
            if (suppressedOuterSymbols != null && suppressedOuterSymbols.Contains(symbol))
            {
                return false;
            }

            return leaseSymbols.Contains(symbol) || leaseDerivedSymbols.Contains(symbol);
        }

        private static bool IsTrackedOwner(
            ISymbol symbol,
            HashSet<ISymbol> ownerSymbols,
            HashSet<ISymbol> suppressedOuterSymbols)
        {
            if (suppressedOuterSymbols.Contains(symbol))
            {
                return false;
            }

            return ownerSymbols.Contains(symbol);
        }

        private static bool MarkLeaseDerived(
            IOperation operation,
            HashSet<ISymbol> leaseSymbols,
            HashSet<ISymbol> leaseDerivedSymbols)
        {
            ISymbol? target = null;
            IOperation? value = null;
            if (operation is IVariableDeclaratorOperation declarator && declarator.Initializer != null)
            {
                target = declarator.Symbol;
                value = declarator.Initializer.Value;
            }
            else if (operation is ISimpleAssignmentOperation assignment
                && assignment.Target is ILocalReferenceOperation localReference)
            {
                target = localReference.Local;
                value = assignment.Value;
            }

            if (target == null || value == null || !IsLeaseDerived(value, leaseSymbols, leaseDerivedSymbols))
            {
                return false;
            }

            return leaseDerivedSymbols.Add(target);
        }

        private static void ReportArgument(
            IArgumentOperation argument,
            bool metadataMethod,
            HashSet<ISymbol> ownerSymbols,
            HashSet<ISymbol> leaseSymbols,
            HashSet<ISymbol> leaseDerivedSymbols,
            List<EscapeSite> escapes,
            HashSet<ISymbol> suppressedOuterSymbols)
        {
            ESymbolKind kind = GetExpressionKind(
                argument.Value,
                ownerSymbols,
                leaseSymbols,
                leaseDerivedSymbols,
                suppressedOuterSymbols);
            if (kind == ESymbolKind.None)
            {
                return;
            }

            EscapeValueKind valueKind = ToEscapeValueKind(kind);
            IParameterSymbol? parameter = argument.Parameter;
            if (parameter != null && parameter.RefKind != RefKind.None)
            {
                ReportRefArgument(argument, parameter, valueKind, escapes);
                return;
            }

            if (!metadataMethod || parameter == null)
            {
                return;
            }

            if (valueKind == EscapeValueKind.Lease)
            {
                ReportLeaseMetadataArgument(argument.Value, parameter, escapes);
            }

            if (valueKind == EscapeValueKind.Owner)
            {
                ReportOwnerMetadataArgument(argument.Value, parameter, escapes);
            }
        }

        private static void ReportCaptures(
            IOperation operation,
            SyntaxNode functionSyntax,
            HashSet<ISymbol> ownerSymbols,
            HashSet<ISymbol> leaseSymbols,
            HashSet<ISymbol> leaseDerivedSymbols,
            HashSet<ISymbol> capturedOuterSymbols,
            List<EscapeSite> escapes)
        {
            if (operation is ILocalReferenceOperation localReference)
            {
                ISymbol localSymbol = localReference.Local;
                ESymbolKind localKind = GetSymbolKind(localSymbol, ownerSymbols, leaseSymbols, leaseDerivedSymbols);
                if (localKind != ESymbolKind.None && !IsDeclaredInside(localSymbol, functionSyntax))
                {
                    EscapeValueKind localValueKind = ToEscapeValueKind(localKind);
                    AddEscape(
                        escapes,
                        new EscapeSite(EscapeSiteKind.Capture, localReference.Syntax.GetLocation(), localValueKind)
                        {
                            IsCopy = localValueKind == EscapeValueKind.Lease && OwnershipSymbols.IsCopyType(localReference.Type)
                        });
                    capturedOuterSymbols.Add(localSymbol);
                }
            }
            else if (operation is IParameterReferenceOperation parameterReference)
            {
                ISymbol parameterSymbol = parameterReference.Parameter;
                ESymbolKind parameterKind = GetSymbolKind(parameterSymbol, ownerSymbols, leaseSymbols, leaseDerivedSymbols);
                if (parameterKind != ESymbolKind.None && !IsDeclaredInside(parameterSymbol, functionSyntax))
                {
                    EscapeValueKind parameterValueKind = ToEscapeValueKind(parameterKind);
                    AddEscape(
                        escapes,
                        new EscapeSite(EscapeSiteKind.Capture, parameterReference.Syntax.GetLocation(), parameterValueKind)
                        {
                            IsCopy = parameterValueKind == EscapeValueKind.Lease && OwnershipSymbols.IsCopyType(parameterReference.Type)
                        });
                    capturedOuterSymbols.Add(parameterSymbol);
                }
            }

            foreach (IOperation child in operation.ChildOperations)
            {
                ReportCaptures(
                    child,
                    functionSyntax,
                    ownerSymbols,
                    leaseSymbols,
                    leaseDerivedSymbols,
                    capturedOuterSymbols,
                    escapes);
            }
        }

        private static void ReportFieldStore(
            IFieldSymbol? field,
            IOperation value,
            HashSet<ISymbol> ownerSymbols,
            HashSet<ISymbol> leaseSymbols,
            HashSet<ISymbol> leaseDerivedSymbols,
            List<EscapeSite> escapes,
            HashSet<ISymbol> suppressedOuterSymbols)
        {
            ESymbolKind kind = GetExpressionKind(
                value,
                ownerSymbols,
                leaseSymbols,
                leaseDerivedSymbols,
                suppressedOuterSymbols);
            if (kind == ESymbolKind.None)
            {
                return;
            }

            EscapeValueKind valueKind = ToEscapeValueKind(kind);
            EscapeSite site = CreateSite(EscapeSiteKind.FieldStore, value, valueKind);
            if (valueKind == EscapeValueKind.Owner && field != null)
            {
                site.IsAccepted = OwnershipSymbols.HasOwnershipAttribute(field, "OwnedField");
            }

            AddEscape(escapes, site);
        }

        private static void ReportInvocation(
            IInvocationOperation invocation,
            HashSet<ISymbol> ownerSymbols,
            HashSet<ISymbol> leaseSymbols,
            HashSet<ISymbol> leaseDerivedSymbols,
            List<EscapeSite> escapes,
            HashSet<ISymbol> suppressedOuterSymbols)
        {
            if (invocation.TargetMethod == null)
            {
                return;
            }

            bool metadataMethod = invocation.TargetMethod.DeclaringSyntaxReferences.IsEmpty;
            foreach (IArgumentOperation argument in invocation.Arguments.Where(argument => argument.Kind != OperationKind.Invalid))
            {
                ReportArgument(
                    argument,
                    metadataMethod,
                    ownerSymbols,
                    leaseSymbols,
                    leaseDerivedSymbols,
                    escapes,
                    suppressedOuterSymbols);
            }
        }

        private static void ReportLeaseMetadataArgument(
            IOperation value,
            IParameterSymbol parameter,
            List<EscapeSite> escapes)
        {
            if (parameter.ScopedKind != ScopedKind.None)
            {
                return;
            }

            AddEscape(escapes, CreateSite(EscapeSiteKind.MetadataCall, value, EscapeValueKind.Lease));
        }

        private static void ReportOutParameterStore(
            IParameterSymbol outParameter,
            IOperation value,
            HashSet<ISymbol> ownerSymbols,
            HashSet<ISymbol> leaseSymbols,
            HashSet<ISymbol> leaseDerivedSymbols,
            List<EscapeSite> escapes,
            HashSet<ISymbol> suppressedOuterSymbols)
        {
            ESymbolKind kind = GetExpressionKind(
                value,
                ownerSymbols,
                leaseSymbols,
                leaseDerivedSymbols,
                suppressedOuterSymbols);
            if (kind == ESymbolKind.None)
            {
                return;
            }

            EscapeValueKind valueKind = ToEscapeValueKind(kind);
            EscapeSite site = CreateSite(EscapeSiteKind.OutParameter, value, valueKind);
            if (valueKind == EscapeValueKind.Owner)
            {
                site.IsAccepted = OwnershipSymbols.HasOwnershipAttribute(outParameter, "TransfersOwnership");
            }

            AddEscape(escapes, site);
        }

        private static void ReportOwnerMetadataArgument(
            IOperation value,
            IParameterSymbol parameter,
            List<EscapeSite> escapes)
        {
            if (OwnershipSymbols.HasOwnershipAttribute(parameter, "TransfersOwnership"))
            {
                return;
            }

            AddEscape(escapes, CreateSite(EscapeSiteKind.MetadataCall, value, EscapeValueKind.Owner));
        }

        private static void ReportRefArgument(
            IArgumentOperation argument,
            IParameterSymbol parameter,
            EscapeValueKind valueKind,
            List<EscapeSite> escapes)
        {
            EscapeSite site = CreateSite(EscapeSiteKind.OutParameter, argument.Value, valueKind);
            if (valueKind == EscapeValueKind.Owner)
            {
                site.IsAccepted = OwnershipSymbols.HasOwnershipAttribute(parameter, "TransfersOwnership");
            }

            AddEscape(escapes, site);
        }

        private static void ReportReturn(
            IReturnOperation returnOperation,
            IMethodSymbol? methodSymbol,
            HashSet<ISymbol> ownerSymbols,
            HashSet<ISymbol> leaseSymbols,
            HashSet<ISymbol> leaseDerivedSymbols,
            List<EscapeSite> escapes,
            HashSet<ISymbol> suppressedOuterSymbols)
        {
            IOperation? value = returnOperation.ReturnedValue;
            if (value == null)
            {
                return;
            }

            ESymbolKind kind = GetExpressionKind(
                value,
                ownerSymbols,
                leaseSymbols,
                leaseDerivedSymbols,
                suppressedOuterSymbols);
            if (kind == ESymbolKind.None)
            {
                return;
            }

            EscapeValueKind valueKind = ToEscapeValueKind(kind);
            EscapeSite site = CreateSite(EscapeSiteKind.Return, value, valueKind);
            if (valueKind == EscapeValueKind.Owner && methodSymbol != null)
            {
                site.IsAccepted = OwnershipSymbols.HasOwnershipAttribute(methodSymbol, "ReturnsOwnership")
                    || HasReturnOwnershipAttribute(methodSymbol);
            }

            AddEscape(escapes, site);
        }

        private static void ReportStore(
            IOperation target,
            IOperation value,
            HashSet<ISymbol> ownerSymbols,
            HashSet<ISymbol> leaseSymbols,
            HashSet<ISymbol> leaseDerivedSymbols,
            List<EscapeSite> escapes,
            HashSet<ISymbol> suppressedOuterSymbols)
        {
            if (target is IParameterReferenceOperation parameterReference)
            {
                if (parameterReference.Parameter.RefKind != RefKind.None)
                {
                    ReportOutParameterStore(
                        parameterReference.Parameter,
                        value,
                        ownerSymbols,
                        leaseSymbols,
                        leaseDerivedSymbols,
                        escapes,
                        suppressedOuterSymbols);
                }

                return;
            }

            if (target is IFieldReferenceOperation fieldReference)
            {
                ReportFieldStore(
                    fieldReference.Field,
                    value,
                    ownerSymbols,
                    leaseSymbols,
                    leaseDerivedSymbols,
                    escapes,
                    suppressedOuterSymbols);
                return;
            }

            if (target is IPropertyReferenceOperation || target is IArrayElementReferenceOperation)
            {
                ReportFieldStore(
                    null,
                    value,
                    ownerSymbols,
                    leaseSymbols,
                    leaseDerivedSymbols,
                    escapes,
                    suppressedOuterSymbols);
            }
        }

        private static void ScanNestedFunction(
            IBlockOperation? body,
            SyntaxNode functionSyntax,
            HashSet<ISymbol> ownerSymbols,
            HashSet<ISymbol> leaseSymbols,
            HashSet<ISymbol> leaseDerivedSymbols,
            List<EscapeSite> escapes)
        {
            if (body == null)
            {
                return;
            }

            HashSet<ISymbol> capturedOuterSymbols = new HashSet<ISymbol>(SymbolEqualityComparer.Default);
            ReportCaptures(
                body,
                functionSyntax,
                ownerSymbols,
                leaseSymbols,
                leaseDerivedSymbols,
                capturedOuterSymbols,
                escapes);

            ScanOperation(
                body,
                null,
                ownerSymbols,
                leaseSymbols,
                leaseDerivedSymbols,
                escapes,
                capturedOuterSymbols);
        }

        private static void ScanOperation(
            IOperation operation,
            IMethodSymbol? methodSymbol,
            HashSet<ISymbol> ownerSymbols,
            HashSet<ISymbol> leaseSymbols,
            HashSet<ISymbol> leaseDerivedSymbols,
            List<EscapeSite> escapes,
            HashSet<ISymbol> suppressedOuterSymbols)
        {
            if (operation.Kind == OperationKind.Invalid)
            {
                return;
            }

            if (operation is IAnonymousFunctionOperation anonymousFunction)
            {
                ScanNestedFunction(
                    anonymousFunction.Body,
                    anonymousFunction.Syntax,
                    ownerSymbols,
                    leaseSymbols,
                    leaseDerivedSymbols,
                    escapes);
                return;
            }

            if (operation is ILocalFunctionOperation localFunction)
            {
                if (!localFunction.Symbol.IsStatic)
                {
                    ScanNestedFunction(
                        localFunction.Body,
                        localFunction.Syntax,
                        ownerSymbols,
                        leaseSymbols,
                        leaseDerivedSymbols,
                        escapes);
                }

                return;
            }

            if (operation is IReturnOperation returnOperation)
            {
                ReportReturn(
                    returnOperation,
                    methodSymbol,
                    ownerSymbols,
                    leaseSymbols,
                    leaseDerivedSymbols,
                    escapes,
                    suppressedOuterSymbols);
            }
            else if (operation is ISimpleAssignmentOperation assignment)
            {
                ReportStore(
                    assignment.Target,
                    assignment.Value,
                    ownerSymbols,
                    leaseSymbols,
                    leaseDerivedSymbols,
                    escapes,
                    suppressedOuterSymbols);
            }
            else if (operation is IInvocationOperation invocation)
            {
                ReportInvocation(
                    invocation,
                    ownerSymbols,
                    leaseSymbols,
                    leaseDerivedSymbols,
                    escapes,
                    suppressedOuterSymbols);
            }

            foreach (IOperation child in operation.ChildOperations)
            {
                ScanOperation(
                    child,
                    methodSymbol,
                    ownerSymbols,
                    leaseSymbols,
                    leaseDerivedSymbols,
                    escapes,
                    suppressedOuterSymbols);
            }
        }

        private static EscapeValueKind ToEscapeValueKind(ESymbolKind kind)
        {
            return kind == ESymbolKind.Lease ? EscapeValueKind.Lease : EscapeValueKind.Owner;
        }

        private enum ESymbolKind
        {
            None = 0,
            Lease = 1,
            Owner = 2
        }
    }
}
