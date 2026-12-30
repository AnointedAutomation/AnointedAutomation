// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Linq;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AnointedAutomation.Analyzers
{
    /// <summary>
    /// The single exemption predicate shared by the test-sufficiency analyzer and the coverage/mutation gate: a type is
    /// exempt when it is generated code, a record, or pure data with no logic-bearing members. Plain objects, DTOs,
    /// records and generated code are exempt from the whole checklist and both gates.
    /// </summary>
    public static class Exempt
    {
        /// <summary>
        /// Decides whether a syntax tree is exempt because it is generated code.
        /// </summary>
        /// <param name="tree">The tree to check.</param>
        /// <returns>True when the tree is generated code.</returns>
        public static bool IsExempt(SyntaxTree tree)
        {
            if (tree == null)
            {
                throw new ArgumentNullException(nameof(tree));
            }

            return GeneratedCode.IsGenerated(tree);
        }

        /// <summary>
        /// Decides whether a type declaration is exempt: generated code, a record, or pure data with no logic-bearing
        /// members.
        /// </summary>
        /// <param name="type">The type declaration to check.</param>
        /// <returns>True when the type is exempt.</returns>
        public static bool IsExempt(TypeDeclarationSyntax type)
        {
            if (type == null)
            {
                throw new ArgumentNullException(nameof(type));
            }

            if (type.IsKind(SyntaxKind.RecordDeclaration) || type.IsKind(SyntaxKind.RecordStructDeclaration))
            {
                return true;
            }

            if (type.SyntaxTree != null && GeneratedCode.IsGenerated(type.SyntaxTree))
            {
                return true;
            }

            return !HasLogicBearingMembers(type);
        }

        /// <summary>
        /// Decides whether a type symbol is exempt: a record, or pure data with no logic-bearing members.
        /// </summary>
        /// <param name="type">The type symbol to check.</param>
        /// <returns>True when the type is exempt.</returns>
        public static bool IsExempt(INamedTypeSymbol type)
        {
            if (type == null)
            {
                throw new ArgumentNullException(nameof(type));
            }

            if (type.IsRecord)
            {
                return true;
            }

            return !HasLogicBearingMembers(type);
        }

        /// <summary>
        /// Reports whether a type declaration carries logic-bearing members (methods, constructors, operators or
        /// accessors with bodies or expression bodies).
        /// </summary>
        /// <param name="type">The type declaration to check.</param>
        /// <returns>True when the type has at least one logic-bearing member.</returns>
        public static bool HasLogicBearingMembers(TypeDeclarationSyntax type)
        {
            if (type == null)
            {
                throw new ArgumentNullException(nameof(type));
            }

            return type.Members.Any(MemberIsLogicBearing);
        }

        /// <summary>
        /// Reports whether a type symbol carries logic-bearing members.
        /// </summary>
        /// <param name="type">The type symbol to check.</param>
        /// <returns>True when the type has at least one logic-bearing member.</returns>
        public static bool HasLogicBearingMembers(INamedTypeSymbol type)
        {
            if (type == null)
            {
                throw new ArgumentNullException(nameof(type));
            }

            if (type.GetMembers().Any(MethodIsLogicBearing))
            {
                return true;
            }

            if (type.TypeKind == TypeKind.Enum)
            {
                return false;
            }

            return type.MemberNames.Any(name =>
                type.GetMembers(name).OfType<IMethodSymbol>().Any(method =>
                    !method.IsImplicitlyDeclared && method.MethodKind == MethodKind.Ordinary));
        }

        private static bool MemberIsLogicBearing(MemberDeclarationSyntax member)
        {
            switch (member)
            {
                case MethodDeclarationSyntax method:
                    return HasBody(method.Body, method.ExpressionBody);
                case ConstructorDeclarationSyntax constructor:
                    return HasBody(constructor.Body, constructor.ExpressionBody);
                case OperatorDeclarationSyntax op:
                    return HasBody(op.Body, op.ExpressionBody);
                case ConversionOperatorDeclarationSyntax conversion:
                    return HasBody(conversion.Body, conversion.ExpressionBody);
                case PropertyDeclarationSyntax property:
                    return PropertyHasBody(property);
                case IndexerDeclarationSyntax indexer:
                    return IndexerHasBody(indexer);
                case EventDeclarationSyntax evt:
                    return EventHasBody(evt);
                default:
                    return false;
            }
        }

        private static bool HasBody(Microsoft.CodeAnalysis.CSharp.Syntax.BlockSyntax? body, Microsoft.CodeAnalysis.CSharp.Syntax.ArrowExpressionClauseSyntax? expressionBody)
        {
            return body != null || expressionBody != null;
        }

        private static bool PropertyHasBody(PropertyDeclarationSyntax property)
        {
            if (property.ExpressionBody != null)
            {
                return true;
            }

            if (property.AccessorList == null)
            {
                return false;
            }

            return property.AccessorList.Accessors.Any(accessor => accessor.Body != null || accessor.ExpressionBody != null);
        }

        private static bool IndexerHasBody(IndexerDeclarationSyntax indexer)
        {
            if (indexer.ExpressionBody != null)
            {
                return true;
            }

            if (indexer.AccessorList == null)
            {
                return false;
            }

            return indexer.AccessorList.Accessors.Any(accessor => accessor.Body != null || accessor.ExpressionBody != null);
        }

        private static bool EventHasBody(EventDeclarationSyntax evt)
        {
            if (evt.AccessorList == null)
            {
                return false;
            }

            return evt.AccessorList.Accessors.Any(accessor => accessor.Body != null || accessor.ExpressionBody != null);
        }

        private static bool MethodIsLogicBearing(ISymbol member)
        {
            IMethodSymbol? method = member as IMethodSymbol;
            if (method == null)
            {
                return false;
            }

            if (method.IsImplicitlyDeclared)
            {
                return false;
            }

            if (method.MethodKind == MethodKind.PropertyGet
                || method.MethodKind == MethodKind.PropertySet
                || method.MethodKind == MethodKind.EventAdd
                || method.MethodKind == MethodKind.EventRemove)
            {
                return false;
            }

            return true;
        }

        /// <summary>
        /// Reports whether a type is pure data (no logic-bearing members).
        /// </summary>
        public static bool IsPureData(TypeDeclarationSyntax type) => !HasLogicBearingMembers(type);

        /// <summary>
        /// Reports whether a type is pure data (no logic-bearing members).
        /// </summary>
        public static bool IsPureData(INamedTypeSymbol type) => !HasLogicBearingMembers(type);
    }

}
