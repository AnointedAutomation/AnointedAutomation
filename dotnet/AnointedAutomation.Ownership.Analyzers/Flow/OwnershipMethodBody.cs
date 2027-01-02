// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System.Linq;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Diagnostics;
using Microsoft.CodeAnalysis.Operations;

namespace AnointedAutomation.Ownership.Analyzers
{
    /// <summary>
    /// Locates the operation block and syntax node of a method body.
    /// </summary>
    internal static class OwnershipMethodBody
    {
        /// <summary>
        /// Finds the operation block that contains the method body, skipping parameter initializers
        /// and other operation blocks that belong to the same symbol.
        /// </summary>
        /// <param name="context">The operation block analysis context.</param>
        /// <param name="method">The method whose body is searched for.</param>
        /// <returns>The body operation block, or null when the method has no body.</returns>
        internal static IOperation? FindBodyBlock(OperationBlockAnalysisContext context, IMethodSymbol method)
        {
            if (context.OperationBlocks.Length == 0)
            {
                return null;
            }

            SyntaxNode? body = GetBodySyntax(method);
            if (body == null)
            {
                foreach (IOperation block in context.OperationBlocks)
                {
                    if (block as IAttributeOperation == null)
                    {
                        return block;
                    }
                }
                return context.OperationBlocks[0];
            }

            IOperation? exact = context.OperationBlocks.FirstOrDefault(operation => operation.Syntax == body);
            if (exact != null)
            {
                return exact;
            }

            IOperation? overlapping = context.OperationBlocks.FirstOrDefault(
                operation => operation.Syntax.Span.Contains(body.Span) || body.Span.Contains(operation.Syntax.Span));
            if (overlapping != null)
            {
                return overlapping;
            }

            foreach (IOperation block in context.OperationBlocks)
            {
                if (block is not IAttributeOperation)
                {
                    return block;
                }
            }
            return context.OperationBlocks.Length == 0 ? null : context.OperationBlocks[0];
        }

        /// <summary>
        /// Gets the syntax node that defines a method or local function body.
        /// </summary>
        /// <param name="method">The method whose body syntax is returned.</param>
        /// <returns>The body syntax node, or null when the method has no syntax body.</returns>
        internal static SyntaxNode? GetBodySyntax(IMethodSymbol method)
        {
            foreach (SyntaxReference reference in method.DeclaringSyntaxReferences)
            {
                SyntaxNode? body = GetBody(reference.GetSyntax());
                if (body != null)
                {
                    return body;
                }
            }

            return null;
        }

        /// <summary>
        /// Gets the source position of a local function declaration.
        /// </summary>
        /// <param name="localFunction">The local function whose declaration is searched for.</param>
        /// <returns>The declaration position, or -1 when no declaration syntax is available.</returns>
        internal static int GetDeclarationPosition(IMethodSymbol localFunction)
        {
            SyntaxReference? reference = localFunction.DeclaringSyntaxReferences.FirstOrDefault();
            if (reference == null)
            {
                return -1;
            }
            return reference.GetSyntax().SpanStart;
        }

        private static SyntaxNode? GetBody(SyntaxNode node)
        {
            MethodDeclarationSyntax? methodDeclaration = node as MethodDeclarationSyntax;
            if (methodDeclaration != null)
            {
                if (methodDeclaration.Body != null)
                {
                    return methodDeclaration.Body;
                }
                return methodDeclaration.ExpressionBody;
            }

            LocalFunctionStatementSyntax? localFunction = node as LocalFunctionStatementSyntax;
            if (localFunction != null)
            {
                if (localFunction.Body != null)
                {
                    return localFunction.Body;
                }
                return localFunction.ExpressionBody;
            }

            ConstructorDeclarationSyntax? constructor = node as ConstructorDeclarationSyntax;
            if (constructor != null)
            {
                if (constructor.Body != null)
                {
                    return constructor.Body;
                }
                return constructor.ExpressionBody;
            }

            OperatorDeclarationSyntax? operatorDeclaration = node as OperatorDeclarationSyntax;
            if (operatorDeclaration != null)
            {
                if (operatorDeclaration.Body != null)
                {
                    return operatorDeclaration.Body;
                }
                return operatorDeclaration.ExpressionBody;
            }

            return null;
        }
    }
}
