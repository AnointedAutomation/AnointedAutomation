// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

// Derived from NUnit.Analyzers 4.16.0, src/nunit.analyzers/DisposeFieldsAndPropertiesInTearDown/DisposeFieldsAndPropertiesInTearDownAnalyzer.cs, Copyright (c) NUnit project, licensed under MIT. Modified by Anointed Automation: renamed to AA ids, adapted to repository style.
using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Diagnostics;
using AnointedAutomation.Analyzers.NUnit.Constants;

namespace AnointedAutomation.Analyzers.NUnit.DisposeFieldsInTearDown
{
    internal static class DisposalFixtureAnalyzer
    {
        private static readonly char[] AdditionalDisposalMethodsSeparators = AttributeDataExtensions.AdditionalMethodsSeparators;

        // Methods that are considered to be Disposing an instance.
        private static readonly ImmutableHashSet<string> StandardDisposeMethods = ImmutableHashSet.Create(
            "Dispose",
            "DisposeAsync",
            "Close",
            "CloseAsync");

        internal static void Analyze(SyntaxNodeAnalysisContext context, DiagnosticDescriptor descriptor)
        {
            ClassDeclarationSyntax classDeclaration = (ClassDeclarationSyntax)context.Node;
            SemanticModel model = context.SemanticModel;

            INamedTypeSymbol? typeSymbol = model.GetDeclaredSymbol(classDeclaration, context.CancellationToken);
            if (typeSymbol == null || ShouldSkipType(typeSymbol, context.Compilation))
            {
                return;
            }

            Dictionary<string, SyntaxNode> symbols = new();
            HashSet<string> symbolsWithDisposableInitializers = new();
            CollectMembers(classDeclaration, model, symbols, symbolsWithDisposableInitializers);

            if (symbols.Count == 0)
            {
                // No fields or properties to consider.
                DisposeFieldsAndPropertiesInTearDownAnalyzer.EarlyOutCount++;
                return;
            }

            // Are there any additional methods configured that are considered Dispose Methods
            // e.g. DisposeIfDisposeable or Release
            AnalyzerConfigOptions options = context.Options.AnalyzerConfigOptionsProvider.GetOptions(classDeclaration.SyntaxTree);
            ImmutableHashSet<string> disposeMethods = GetDisposeMethods(options);

            options.GetAdditionalSetUpTearDownMethods(
                out ImmutableHashSet<string> additionalOneTimeSetUpMethods,
                out ImmutableHashSet<string> additionalOneTimeTearDownMethods,
                out ImmutableHashSet<string> additionalSetUpMethods,
                out ImmutableHashSet<string> additionalTearDownMethods);

            HashSet<string> symbolNames = new(symbols.Keys);
            DisposalParameters parameters = new(model, typeSymbol, disposeMethods, symbolNames);

            ImmutableArray<IMethodSymbol> methods = typeSymbol.GetMembers().OfType<IMethodSymbol>().ToImmutableArray();
            CollectFixtureMethods(
                methods,
                additionalOneTimeSetUpMethods,
                additionalOneTimeTearDownMethods,
                additionalSetUpMethods,
                additionalTearDownMethods,
                out ImmutableHashSet<IMethodSymbol> oneTimeSetUpMethods,
                out ImmutableHashSet<IMethodSymbol> oneTimeTearDownMethods,
                out ImmutableHashSet<IMethodSymbol> setUpMethods,
                out ImmutableHashSet<IMethodSymbol> tearDownMethods);

            ImmutableHashSet<IMethodSymbol> setUpAndTearDownMethods = oneTimeSetUpMethods
                .Union(oneTimeTearDownMethods)
                .Union(setUpMethods)
                .Union(tearDownMethods);
            IEnumerable<IMethodSymbol> otherMethods = methods.Where(m =>
                m.DeclaredAccessibility != Accessibility.Private && !setUpAndTearDownMethods.Contains(m));

            // Fields assigned in a OneTimeSetUp method must be disposed in a OneTimeTearDown method
            AnalyzeAssignedButNotDisposed(
                context,
                descriptor,
                symbols,
                parameters,
                NUnitFrameworkConstants.NameOfOneTimeTearDownAttribute,
                oneTimeSetUpMethods,
                oneTimeTearDownMethods,
                symbolsWithDisposableInitializers);

            // Fields assigned in a SetUp method must be disposed in a TearDown method
            AnalyzeAssignedButNotDisposed(
                context,
                descriptor,
                symbols,
                parameters,
                NUnitFrameworkConstants.NameOfTearDownAttribute,
                setUpMethods,
                tearDownMethods);

            // Fields assigned in any method must be (conditionally) disposed in TearDown method.
            // If the field is disposed in the method itself, why is it a field?
            AnalyzeAssignedButNotDisposed(
                context,
                descriptor,
                symbols,
                parameters,
                NUnitFrameworkConstants.NameOfTearDownAttribute,
                otherMethods,
                tearDownMethods);
        }

        private static bool ShouldSkipType(INamedTypeSymbol typeSymbol, Compilation compilation)
        {
            if (typeSymbol.IsDisposable())
            {
                // If the type is Disposable, the CA2000 Analyzer will conflict, so bail out.
                return true;
            }

            // CA1001 should pick this up. Assuming it is enabled.
            return typeSymbol.IsInstancePerTestCaseFixture(compilation) || !typeSymbol.IsTestFixture(compilation);
        }

        private static void CollectMembers(
            ClassDeclarationSyntax classDeclaration,
            SemanticModel model,
            Dictionary<string, SyntaxNode> symbols,
            HashSet<string> symbolsWithDisposableInitializers)
        {
            bool hasConstructors = classDeclaration.Members
                .OfType<ConstructorDeclarationSyntax>()
                .Any();

            foreach (FieldDeclarationSyntax fieldDeclaration in classDeclaration.Members.OfType<FieldDeclarationSyntax>())
            {
                foreach (VariableDeclaratorSyntax field in fieldDeclaration.Declaration.Variables)
                {
                    CollectVariable(model, symbols, symbolsWithDisposableInitializers, field.Identifier.Text, field.Initializer, field, CanBeAssignedTo(fieldDeclaration, hasConstructors));
                }
            }

            IEnumerable<PropertyDeclarationSyntax> propertyDeclarations = classDeclaration.Members
                .OfType<PropertyDeclarationSyntax>()
                .Where(x => x.AccessorList != null);

            foreach (PropertyDeclarationSyntax property in propertyDeclarations)
            {
                if (property.ExplicitInterfaceSpecifier != null)
                {
                    continue;
                }

                CollectVariable(model, symbols, symbolsWithDisposableInitializers, property.Identifier.Text, property.Initializer, property, CanBeAssignedTo(property, hasConstructors));
            }
        }

        private static void CollectVariable(
            SemanticModel model,
            Dictionary<string, SyntaxNode> symbols,
            HashSet<string> symbolsWithDisposableInitializers,
            string name,
            EqualsValueClauseSyntax? initializer,
            SyntaxNode syntax,
            bool canBeAssigned)
        {
            if (initializer != null && DisposalFlowWalker.NeedsDisposal(model, initializer.Value))
            {
                symbolsWithDisposableInitializers.Add(name);
                symbols.Add(name, syntax);
                return;
            }

            if (canBeAssigned)
            {
                symbols.Add(name, syntax);
            }
        }

        private static ImmutableHashSet<string> GetDisposeMethods(AnalyzerConfigOptions options)
        {
            ImmutableHashSet<string> disposeMethods = StandardDisposeMethods;
            if (options.TryGetValue("aa0132.additional_dispose_methods", out string? value))
            {
                disposeMethods = disposeMethods.Union(
                    value.Split(AdditionalDisposalMethodsSeparators, StringSplitOptions.RemoveEmptyEntries));
            }

            return disposeMethods;
        }

        private static void CollectFixtureMethods(
            ImmutableArray<IMethodSymbol> methods,
            ImmutableHashSet<string> additionalOneTimeSetUpMethods,
            ImmutableHashSet<string> additionalOneTimeTearDownMethods,
            ImmutableHashSet<string> additionalSetUpMethods,
            ImmutableHashSet<string> additionalTearDownMethods,
            out ImmutableHashSet<IMethodSymbol> oneTimeSetUpMethods,
            out ImmutableHashSet<IMethodSymbol> oneTimeTearDownMethods,
            out ImmutableHashSet<IMethodSymbol> setUpMethods,
            out ImmutableHashSet<IMethodSymbol> tearDownMethods)
        {
            oneTimeSetUpMethods = methods.Where(m =>
                    m.MethodKind == MethodKind.Constructor ||
                    m.HasAttribute(NUnitFrameworkConstants.NameOfOneTimeSetUpAttribute) ||
                    (m.IsOverride && additionalOneTimeSetUpMethods.Contains(m.Name)))
                .ToImmutableHashSet<IMethodSymbol>(SymbolEqualityComparer.Default);
            oneTimeTearDownMethods = methods.Where(m =>
                    m.HasAttribute(NUnitFrameworkConstants.NameOfOneTimeTearDownAttribute) ||
                    (m.IsOverride && additionalOneTimeTearDownMethods.Contains(m.Name)))
                .ToImmutableHashSet<IMethodSymbol>(SymbolEqualityComparer.Default);
            setUpMethods = methods.Where(m =>
                    m.HasAttribute(NUnitFrameworkConstants.NameOfSetUpAttribute) ||
                    (m.IsOverride && additionalSetUpMethods.Contains(m.Name)))
                .ToImmutableHashSet<IMethodSymbol>(SymbolEqualityComparer.Default);
            tearDownMethods = methods.Where(m =>
                    m.HasAttribute(NUnitFrameworkConstants.NameOfTearDownAttribute) ||
                    (m.IsOverride && additionalTearDownMethods.Contains(m.Name)))
                .ToImmutableHashSet<IMethodSymbol>(SymbolEqualityComparer.Default);
        }

        private static bool CanBeAssignedTo(FieldDeclarationSyntax declaration, bool hasConstructors)
        {
            return !declaration.Modifiers.Any(modifier => modifier.IsKind(SyntaxKind.ConstKeyword)) &&
                (!declaration.Modifiers.Any(modifier => modifier.IsKind(SyntaxKind.ReadOnlyKeyword)) || hasConstructors);
        }

        private static bool CanBeAssignedTo(PropertyDeclarationSyntax declaration, bool hasConstructors)
        {
            AccessorListSyntax? accessorList = declaration.AccessorList;
            if (accessorList == null)
            {
                return false;           // Expression body property
            }

            return hasConstructors || accessorList.Accessors.Any(accessor => accessor.IsKind(SyntaxKind.SetAccessorDeclaration));
        }

        private static void AnalyzeAssignedButNotDisposed(
            SyntaxNodeAnalysisContext context,
            DiagnosticDescriptor descriptor,
            Dictionary<string, SyntaxNode> symbols,
            DisposalParameters parameters,
            string where,
            IEnumerable<IMethodSymbol> setUpMethods,
            IEnumerable<IMethodSymbol> tearDownMethods,
            HashSet<string>? assignedWithInitializers = null)
        {
            HashSet<string> assignedInSetUpMethods = assignedWithInitializers == null
                ? new HashSet<string>()
                : assignedWithInitializers;
            HashSet<string> disposedInTearDownMethods = new();

            DisposalFlowWalker.AssignedIn(parameters, assignedInSetUpMethods, setUpMethods);
            DisposalFlowWalker.DisposedIn(parameters, disposedInTearDownMethods, tearDownMethods);

            assignedInSetUpMethods.ExceptWith(disposedInTearDownMethods);

            foreach (string assignedButNotDisposed in assignedInSetUpMethods)
            {
                SyntaxNode syntaxNode = symbols[assignedButNotDisposed];

                context.ReportDiagnostic(Diagnostic.Create(
                    descriptor,
                    syntaxNode.GetLocation(),
                    syntaxNode is PropertyDeclarationSyntax ? "property" : "field",
                    assignedButNotDisposed,
                    where));
            }
        }
    }
}
