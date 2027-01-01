// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Immutable;
using System.Linq;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;

namespace AnointedAutomation.Freestanding
{
    public static class FreestandingValidator
    {
        public static FreestandingValidationResult Validate(CSharpCompilation compilation)
        {
            if (compilation == null)
            {
                throw new ArgumentNullException("compilation");
            }
            ImmutableArray<IMethodSymbol>.Builder methods = ImmutableArray.CreateBuilder<IMethodSymbol>();
            foreach (INamedTypeSymbol type in compilation.GlobalNamespace.GetTypeMembers())
            {
                Collect(type, methods, compilation.Assembly);
            }
            // also nested namespaces
            foreach (INamespaceSymbol ns in compilation.GlobalNamespace.GetNamespaceMembers())
            {
                CollectNamespace(ns, methods, compilation.Assembly);
            }
            return new FreestandingValidationResult(methods.ToImmutable(), ImmutableArray<Diagnostic>.Empty, true);
        }

        private static void CollectNamespace(INamespaceSymbol ns, ImmutableArray<IMethodSymbol>.Builder methods, IAssemblySymbol sourceAssembly)
        {
            foreach (INamedTypeSymbol type in ns.GetTypeMembers())
            {
                Collect(type, methods, sourceAssembly);
            }
            foreach (INamespaceSymbol child in ns.GetNamespaceMembers())
            {
                CollectNamespace(child, methods, sourceAssembly);
            }
        }

        private static void Collect(INamedTypeSymbol type, ImmutableArray<IMethodSymbol>.Builder methods, IAssemblySymbol sourceAssembly)
        {
            if (!SymbolEqualityComparer.Default.Equals(type.ContainingAssembly, sourceAssembly))
            {
                return;
            }
            foreach (IMethodSymbol method in type.GetMembers().OfType<IMethodSymbol>())
            {
                methods.Add(method);
            }
            foreach (INamedTypeSymbol nested in type.GetTypeMembers())
            {
                Collect(nested, methods, sourceAssembly);
            }
        }
    }
}
