// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Linq;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AnointedAutomation.Analyzers
{
    /// <summary>
    /// The one exemption predicate for the checklist and the coverage gate: generated code and data-only types
    /// (records, and types whose members are only fields, auto-properties and empty event accessors) are exempt.
    /// </summary>
    public static class CodeExemptions
    {
        /// <summary>
        /// Decides whether a tree is exempt: generated code, or a file whose every type is a record or data-only.
        /// </summary>
        /// <param name="tree">The tree to check.</param>
        /// <returns>True when the tree is exempt.</returns>
        /// <exception cref="ArgumentNullException"><paramref name="tree"/> is null.</exception>
        public static bool IsExempt(SyntaxTree tree)
        {
            if (tree == null)
            {
                throw new ArgumentNullException(nameof(tree));
            }

            if (GeneratedCode.IsGenerated(tree))
            {
                return true;
            }

            SyntaxNode root = tree.GetRoot();
            CompilationUnitSyntax? compilationUnit = root switch
            {
                CompilationUnitSyntax c => c,
                _ => null
            };
            if (compilationUnit != null &&
                compilationUnit.Members.OfType<GlobalStatementSyntax>().Any())
            {
                return false;
            }

            if (!root.DescendantNodes().OfType<TypeDeclarationSyntax>().All(IsDataType))
            {
                return false;
            }

            return true;
        }

        /// <summary>
        /// Decides whether a member declaration holds a body or logic, so an interface with such a member is not data.
        /// </summary>
        /// <param name="member">The member declaration.</param>
        /// <returns>True when the member has a body.</returns>
        private static bool HasBody(MemberDeclarationSyntax member)
        {
            switch (member)
            {
                case BaseMethodDeclarationSyntax method:
                    return method.Body != null || method.ExpressionBody != null;
                case IndexerDeclarationSyntax indexer:
                    return indexer.ExpressionBody != null || HasLogicAccessors(indexer);
                case PropertyDeclarationSyntax property:
                    return HasPropertyBody(property);
                case EventDeclarationSyntax eventDeclaration:
                    return HasLogicAccessors(eventDeclaration);
                case FieldDeclarationSyntax field:
                    return HasLogic(field);
                default:
                    return false;
            }
        }

        /// <summary>
        /// Decides whether an initializer holds logic, such as a lambda, a conditional or a call.
        /// </summary>
        /// <param name="initializer">The initializer to check.</param>
        /// <returns>True when the initializer holds logic.</returns>
        private static bool HasLogic(EqualsValueClauseSyntax initializer)
        {
            if (initializer == null || initializer.Value == null)
            {
                return false;
            }

            if (initializer.Value.DescendantNodesAndSelf().OfType<LambdaExpressionSyntax>().Any())
            {
                return true;
            }

            switch (initializer.Value)
            {
                case ConditionalExpressionSyntax _:
                case InvocationExpressionSyntax _:
                    return true;
                default:
                    break;
            }

            return false;
        }

        /// <summary>
        /// Decides whether a field declaration's initializers hold logic.
        /// </summary>
        /// <param name="field">The field declaration.</param>
        /// <returns>True when an initializer holds logic.</returns>
        private static bool HasLogic(FieldDeclarationSyntax field)
        {
            return field.Declaration.Variables.Any(declarator => declarator.Initializer != null && HasLogic(declarator.Initializer));
        }

        /// <summary>
        /// Decides whether an event or property accessor list holds logic, such as a block body or an
        /// expression-bodied accessor.
        /// </summary>
        /// <param name="declaration">The event or property declaration.</param>
        /// <returns>True when an accessor has a body.</returns>
        private static bool HasLogicAccessors(MemberDeclarationSyntax declaration)
        {
            AccessorListSyntax? accessorList = declaration switch
            {
                PropertyDeclarationSyntax property => property.AccessorList,
                EventDeclarationSyntax eventDeclaration => eventDeclaration.AccessorList,
                IndexerDeclarationSyntax indexer => indexer.AccessorList,
                _ => null
            };

            if (accessorList == null)
            {
                return false;
            }

            foreach (AccessorDeclarationSyntax accessor in accessorList.Accessors)
            {
                if (accessor.Body != null || accessor.ExpressionBody != null)
                {
                    return true;
                }
            }

            return false;
        }

        /// <summary>
        /// Decides whether a property declaration holds a body or logic.
        /// </summary>
        /// <param name="property">The property declaration.</param>
        /// <returns>True when the property holds logic.</returns>
        private static bool HasPropertyBody(PropertyDeclarationSyntax property)
        {
            if (property.ExpressionBody != null)
            {
                return true;
            }

            if (HasLogicAccessors(property))
            {
                return true;
            }

            return property.Initializer != null && HasLogic(property.Initializer);
        }

        /// <summary>
        /// Decides whether a member declaration is data: a field, an auto-property or an event without logic,
        /// or a nested type that is data.
        /// </summary>
        /// <param name="member">The member declaration.</param>
        /// <returns>True when the member is data.</returns>
        private static bool IsDataMember(MemberDeclarationSyntax member)
        {
            switch (member)
            {
                case FieldDeclarationSyntax field:
                    return !HasLogic(field);
                case EventDeclarationSyntax eventDeclaration:
                    return !HasLogicAccessors(eventDeclaration);
                case PropertyDeclarationSyntax property:
                    return IsDataProperty(property);
                case IndexerDeclarationSyntax indexer:
                    if (indexer.ExpressionBody != null)
                    {
                        return false;
                    }

                    return !HasLogicAccessors(indexer);
                case TypeDeclarationSyntax nested:
                    return IsDataType(nested);
                case BaseMethodDeclarationSyntax _:
                case DelegateDeclarationSyntax _:
                    return false;
                default:
                    return false;
            }
        }

        /// <summary>
        /// Decides whether a property declaration is data.
        /// </summary>
        /// <param name="property">The property declaration.</param>
        /// <returns>True when the property is data.</returns>
        private static bool IsDataProperty(PropertyDeclarationSyntax property)
        {
            if (property.ExpressionBody != null)
            {
                return false;
            }

            if (HasLogicAccessors(property))
            {
                return false;
            }

            if (property.Initializer != null && HasLogic(property.Initializer))
            {
                return false;
            }

            return true;
        }

        /// <summary>
        /// Decides whether a type declaration is data: a record, or a class or struct whose members are all data
        /// members, with data-only nested types.
        /// </summary>
        /// <param name="type">The type declaration.</param>
        /// <returns>True when the type is data.</returns>
        private static bool IsDataType(TypeDeclarationSyntax type)
        {
            switch (type)
            {
                case RecordDeclarationSyntax _:
                case ClassDeclarationSyntax _:
                case StructDeclarationSyntax _:
                    return type.Members.All(IsDataMember);
                case InterfaceDeclarationSyntax _:
                    return type.Members.All(static member => !HasBody(member));
                default:
                    return false;
            }
        }
    }
}
