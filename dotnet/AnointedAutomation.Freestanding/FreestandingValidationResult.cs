// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Immutable;
using Microsoft.CodeAnalysis;

namespace AnointedAutomation.Freestanding
{
    public sealed class FreestandingValidationResult
    {
        public FreestandingValidationResult(ImmutableArray<IMethodSymbol> methods)
            : this(methods, ImmutableArray<Diagnostic>.Empty, true)
        {
        }

        public FreestandingValidationResult(ImmutableArray<IMethodSymbol> methods, ImmutableArray<Diagnostic> diagnostics, bool isValid)
        {
            this.Methods = methods.IsDefault ? ImmutableArray<IMethodSymbol>.Empty : methods;
            this.Diagnostics = diagnostics.IsDefault ? ImmutableArray<Diagnostic>.Empty : diagnostics;
            this.IsValid = isValid;
        }

        public ImmutableArray<IMethodSymbol> Methods { get; }

        public ImmutableArray<Diagnostic> Diagnostics { get; }

        public bool IsValid { get; }
    }
}
