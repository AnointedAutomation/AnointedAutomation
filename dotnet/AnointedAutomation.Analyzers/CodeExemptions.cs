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
            if (root is CompilationUnitSyntax compilationUnit &&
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
        /// Decides whether a type declaration is data: a record, or a class or struct whose members are all data
        /// members, with data-only nested types.
        /// </summary>
        /// <param name="type">The type declaration.</param>
        /// <returns>True when the type is data.</returns>
        private static bool IsDataType(TypeDeclarationSyntax type)
        {
            if (IsRecord(type))
            {
                return true;
            }

            if (type is ClassDeclarationSyntax || type is StructDeclarationSyntax)
            {
                return type.Members.All(IsDataMember);
            }

            return type is InterfaceDeclarationSyntax && type.Members.All(static member => !HasBody(member));
        }

        /// <summary>
        /// Decides whether a member declaration is data: a field, an auto-property or an event without logic,
        /// or a nested type that is data.
        /// </summary>
        /// <param name="member">The member declaration.</param>
        /// <returns>True when the member is data.</returns>
        private static bool IsDataMember(MemberDeclarationSyntax member)
        {
            if (member is FieldDeclarationSyntax)
            {
                return true;
            }

            if (member is EventDeclarationSyntax)
            {
                return !HasLogicAccessors(member);
            }

            if (member is PropertyDeclarationSyntax property)
            {
                return property.ExpressionBody == null && !HasLogicAccessors(property);
            }

            if (member is TypeDeclarationSyntax nested)
            {
                return IsDataType(nested);
            }

            return false;
        }

        /// <summary>
        /// Decides whether a type declaration is a record.
        /// </summary>
        /// <param name="type">The type declaration.</param>
        /// <returns>True when the type is a record.</returns>
        private static bool IsRecord(TypeDeclarationSyntax type)
        {
            return type is RecordDeclarationSyntax;
        }

        /// <summary>
        /// Decides whether a member declaration holds a body or logic, so an interface with such a member is not data.
        /// </summary>
        /// <param name="member">The member declaration.</param>
        /// <returns>True when the member has a body.</returns>
        private static bool HasBody(MemberDeclarationSyntax member)
        {
            return member switch
            {
                MethodDeclarationSyntax method => method.Body != null || method.ExpressionBody != null,
                PropertyDeclarationSyntax property => property.ExpressionBody != null || HasLogicAccessors(property),
                EventDeclarationSyntax eventDeclaration => HasLogicAccessors(eventDeclaration),
                _ => false
            };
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
    }
}
