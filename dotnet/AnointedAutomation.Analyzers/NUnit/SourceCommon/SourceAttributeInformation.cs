// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

// Derived from NUnit.Analyzers 4.16.0, src/nunit.analyzers/SourceCommon/SourceAttributeInformation.cs, Copyright (c) NUnit, licensed under MIT. Modified by Anointed Automation: adapted to repository style.

using Microsoft.CodeAnalysis;

namespace AnointedAutomation.Analyzers.NUnit.SourceCommon
{
    internal sealed class SourceAttributeInformation
    {
        public SourceAttributeInformation(
            INamedTypeSymbol sourceType,
            string? sourceName,
            SyntaxNode? syntaxNode,
            bool isStringLiteral,
            int? numberOfMethodParameters)
        {
            this.SourceType = sourceType;
            this.SourceName = sourceName;
            this.SyntaxNode = syntaxNode;
            this.IsStringLiteral = isStringLiteral;
            this.NumberOfMethodParameters = numberOfMethodParameters;
        }

        public INamedTypeSymbol SourceType { get; }

        public string? SourceName { get; }

        public SyntaxNode? SyntaxNode { get; }

        public bool IsStringLiteral { get; }

        public int? NumberOfMethodParameters { get; }
    }
}
