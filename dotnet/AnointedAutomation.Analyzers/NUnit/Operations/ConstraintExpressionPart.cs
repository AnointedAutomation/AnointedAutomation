// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

// Derived from NUnit.Analyzers 4.16.0, src/nunit.analyzers/Operations/ConstraintExpressionPart.cs, Copyright (c) NUnit, licensed under MIT. Modified by Anointed Automation: adapted to repository style.

using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Operations;
using Microsoft.CodeAnalysis.Text;
using AnointedAutomation.Analyzers.NUnit.Constants;
using AnointedAutomation.Analyzers.NUnit.Extensions;

namespace AnointedAutomation.Analyzers.NUnit.Operations
{
    internal class ConstraintExpressionPart
    {
        private readonly IReadOnlyList<IOperation> callChainOperations;

        public ConstraintExpressionPart(IReadOnlyList<IOperation> callChainOperations)
        {
            this.callChainOperations = callChainOperations;
            (this.HelperClass, this.Prefixes, this.Root, this.Suffixes) = SplitExpressions(callChainOperations);
        }

        public ITypeSymbol? HelperClass { get; }

        public IReadOnlyCollection<IOperation> Prefixes { get; }

        public IOperation? Root { get; }

        public IReadOnlyCollection<IOperation> Suffixes { get; }

        public TextSpan Span
        {
            get
            {
                IOperation operation = this.callChainOperations[0];
                SyntaxNode syntax = operation.Syntax;

                int spanStart = syntax.SpanStart;

                if (operation.GetInstance() != null)
                {
                    if (syntax is MemberAccessExpressionSyntax memberAccess)
                    {
                        spanStart = memberAccess.Name.Span.Start;
                    }
                    else if (syntax is InvocationExpressionSyntax { Expression: MemberAccessExpressionSyntax invokedMemberAccess })
                    {
                        spanStart = invokedMemberAccess.Name.Span.Start;
                    }
                }

                IOperation lastOperation = this.callChainOperations[this.callChainOperations.Count - 1];
                return TextSpan.FromBounds(spanStart, lastOperation.Syntax.Span.End);
            }
        }

        public string[] GetPrefixesNames()
        {
            return this.Prefixes
                .Select(e => e.GetName())
                .Where(e => e != null)
                .ToArray()!;
        }

        public string[] GetSuffixesNames()
        {
            return this.Suffixes
                .Select(e => e.GetName())
                .Where(e => e != null)
                .ToArray()!;
        }

        public IOperation? GetPrefix(string name)
        {
            return this.Prefixes.FirstOrDefault(p => string.Equals(p.GetName(), name, StringComparison.Ordinal));
        }

        public IOperation? GetSuffix(string name)
        {
            return this.Suffixes.FirstOrDefault(s => string.Equals(s.GetName(), name, StringComparison.Ordinal));
        }

        public string? GetConstraintName()
        {
            return this.Root == null ? null : this.Root.GetName();
        }

        public IOperation? GetExpectedArgument()
        {
            IInvocationOperation? invocation = this.Root as IInvocationOperation;
            if (invocation == null)
            {
                return null;
            }

            IArgumentOperation? argumentOperation = invocation.Arguments.FirstOrDefault();
            if (argumentOperation == null)
            {
                return null;
            }

            IOperation? argument = argumentOperation.Value;
            if (argument is IConversionOperation conversion && conversion.IsImplicit)
            {
                argument = conversion.Operand;
            }

            return argument;
        }

        public IMethodSymbol? GetConstraintMethod()
        {
            IInvocationOperation? invocation = this.Root as IInvocationOperation;
            if (invocation == null)
            {
                return null;
            }

            return invocation.TargetMethod;
        }

        public bool HasUnknownExpressions()
        {
            foreach (IOperation part in this.callChainOperations)
            {
                switch (part)
                {
                    case IInvocationOperation _:
                    case IMemberReferenceOperation _:
                        break;
                    default:
                        return true;
                }
            }

            return false;
        }

        public bool HasIncompatiblePrefixes()
        {
            return this.GetPrefixesNames().Any(s => !string.Equals(s, NUnitFrameworkConstants.NameOfIsNot, StringComparison.Ordinal));
        }

        public Location GetLocation()
        {
            SyntaxTree syntaxTree = this.callChainOperations[0].Syntax.SyntaxTree;
            return Location.Create(syntaxTree, this.Span);
        }

        public override string ToString()
        {
            SyntaxNode operationSyntax = this.callChainOperations[this.callChainOperations.Count - 1].Syntax;
            int startDelta = this.Span.Start - operationSyntax.Span.Start;

            return operationSyntax.ToString().Substring(startDelta);
        }

        public bool HasAnySuffixWithUsingPropertiesComparerWithArgument()
        {
            static bool IsUsingPropertiesComparerWithArgument(IOperation operation)
            {
                return operation is IInvocationOperation invocation &&
                       string.Equals(invocation.TargetMethod.Name, NUnitV4FrameworkConstants.NameOfUsingPropertiesComparer, StringComparison.Ordinal) &&
                       !invocation.Arguments.IsEmpty;
            }

            return this.Suffixes.Any(IsUsingPropertiesComparerWithArgument);
        }

        private static (ITypeSymbol? helperClass, IReadOnlyCollection<IOperation> prefixes, IOperation? root, IReadOnlyCollection<IOperation> suffixes)
            SplitExpressions(IReadOnlyList<IOperation> callChainOperations)
        {
            ITypeSymbol? helperClass;
            List<IOperation> prefixes = new List<IOperation>();
            IOperation? root = null;
            List<IOperation> suffixes = new List<IOperation>();

            bool rootFound = false;

            helperClass = callChainOperations[0] switch
            {
                IMemberReferenceOperation memberReference when memberReference.Instance == null => memberReference.Member.ContainingType,
                IInvocationOperation invocation when invocation.Instance == null && invocation.TargetMethod is { } targetMethod => targetMethod.ContainingType,
                _ => null
            };

            foreach (IOperation operation in callChainOperations)
            {
                if (!rootFound)
                {
                    if (!ReturnsConstraint(operation))
                    {
                        prefixes.Add(operation);
                    }
                    else
                    {
                        root = operation;
                        rootFound = true;
                    }
                }
                else
                {
                    suffixes.Add(operation);
                }
            }

            return (helperClass, prefixes, root, suffixes);
        }

        private static bool ReturnsConstraint(IOperation operation)
        {
            ITypeSymbol? returnType = operation.Type;
            return returnType != null && returnType.IsConstraint();
        }
    }
}
