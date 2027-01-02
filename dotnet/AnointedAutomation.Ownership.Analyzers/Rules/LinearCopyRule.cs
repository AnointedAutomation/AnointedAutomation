// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Immutable;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Diagnostics;
using Microsoft.CodeAnalysis.Operations;

namespace AnointedAutomation.Ownership.Analyzers.Rules
{
    /// <summary>
    /// AA1015: reports an implicit copy of a value of a struct type carrying [Linear].
    /// </summary>
    internal sealed class LinearCopyRule : IOwnershipRule
    {
        /// <summary>
        /// Checks the ownership flow result for implicit linear copies.
        /// </summary>
        /// <param name="result">The ownership flow result.</param>
        /// <param name="context">The operation block analysis context.</param>
        public void Check(OwnershipFlowResult result, OperationBlockAnalysisContext context)
        {
            IMethodSymbol? method = context.OwningSymbol as IMethodSymbol;
            if (method != null && IsLinearType(method.ContainingType))
            {
                return;
            }

            foreach (IOperation operation in context.OperationBlocks)
            {
                CheckOperation(context, operation, method);
            }
        }

        private static void CheckArgument(OperationBlockAnalysisContext context, IArgumentOperation argument)
        {
            if (argument.Parameter == null || argument.Parameter.RefKind != RefKind.None)
            {
                return;
            }

            CheckCopiedValue(context, argument.Value);
        }

        private static void CheckCopiedValue(OperationBlockAnalysisContext context, IOperation value)
        {
            IOperation? current = value;
            while (current is IConversionOperation conversion)
            {
                current = conversion.Operand;
            }

            if (current is not ILocalReferenceOperation localReference)
            {
                return;
            }

            if (!IsLinearType(localReference.Local.Type))
            {
                return;
            }

            context.ReportDiagnostic(Diagnostic.Create(
                OwnershipDescriptors.LinearCopy,
                localReference.Syntax.GetLocation(),
                localReference.Local.Name));
        }

        private static void CheckOperation(OperationBlockAnalysisContext context, IOperation operation, IMethodSymbol? method)
        {
            if (operation is IAssignmentOperation assignment)
            {
                CheckCopiedValue(context, assignment.Value);
            }
            else if (operation is IVariableDeclaratorOperation declarator)
            {
                CheckVariableDeclarator(context, declarator);
            }
            else if (operation is IArgumentOperation argument)
            {
                CheckArgument(context, argument);
            }
            else if (operation is ITupleOperation tuple)
            {
                CheckTuple(context, tuple);
            }
            else if (operation is IReturnOperation ret)
            {
                CheckReturn(context, ret, method);
            }
            else if (operation is IWithOperation withOperation)
            {
                CheckCopiedValue(context, withOperation.Operand);
            }

            foreach (IOperation child in operation.ChildOperations)
            {
                CheckOperation(context, child, method);
            }
        }

        private static void CheckReturn(OperationBlockAnalysisContext context, IReturnOperation ret, IMethodSymbol? method)
        {
            if (method == null || ret.ReturnedValue is not ILocalReferenceOperation)
            {
                return;
            }

            if (HasReturnsOwnership(method))
            {
                return;
            }

            CheckCopiedValue(context, ret.ReturnedValue);
        }

        private static void CheckTuple(OperationBlockAnalysisContext context, ITupleOperation tuple)
        {
            foreach (IOperation element in tuple.Elements)
            {
                CheckCopiedValue(context, element);
            }
        }

        private static void CheckVariableDeclarator(OperationBlockAnalysisContext context, IVariableDeclaratorOperation declarator)
        {
            if (declarator.Initializer == null)
            {
                return;
            }

            CheckCopiedValue(context, declarator.Initializer.Value);
        }

        private static bool HasReturnsOwnership(IMethodSymbol method)
        {
            if (HasReturnsOwnershipAttribute(method.GetAttributes()))
            {
                return true;
            }

            return HasReturnsOwnershipAttribute(method.GetReturnTypeAttributes());
        }

        private static bool HasReturnsOwnershipAttribute(ImmutableArray<AttributeData> attributes)
        {
            for (int i = 0; i < attributes.Length; i++)
            {
                AttributeData attribute = attributes[i];
                INamedTypeSymbol? attributeClass = attribute.AttributeClass;
                if (attributeClass == null)
                {
                    continue;
                }

                if (string.Equals(attributeClass.MetadataName, "ReturnsOwnershipAttribute", StringComparison.Ordinal)
                    && IsOwnershipNamespace(attributeClass.ContainingNamespace))
                {
                    return true;
                }
            }

            return false;
        }

        private static bool IsLinearType(ITypeSymbol? type)
        {
            if (type is not INamedTypeSymbol named || named.TypeKind != TypeKind.Struct)
            {
                return false;
            }

            ImmutableArray<AttributeData> attributes = named.GetAttributes();
            for (int i = 0; i < attributes.Length; i++)
            {
                AttributeData attribute = attributes[i];
                INamedTypeSymbol? attributeClass = attribute.AttributeClass;
                if (attributeClass == null)
                {
                    continue;
                }

                if (string.Equals(attributeClass.MetadataName, "LinearAttribute", StringComparison.Ordinal)
                    && IsOwnershipNamespace(attributeClass.ContainingNamespace))
                {
                    return true;
                }
            }

            return false;
        }

        private static bool IsOwnershipNamespace(INamespaceSymbol? ns)
        {
            if (ns == null)
            {
                return false;
            }

            return string.Equals(ns.Name, "Ownership", StringComparison.Ordinal)
                && ns.ContainingNamespace != null
                && string.Equals(ns.ContainingNamespace.Name, "AnointedAutomation", StringComparison.Ordinal)
                && ns.ContainingNamespace.ContainingNamespace.IsGlobalNamespace;
        }
    }
}
