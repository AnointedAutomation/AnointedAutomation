// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AnointedAutomation.Analyzers
{
    /// <summary>
    /// Finds what is wrong with the XML doc comment of one declaration, for AA0008, AA0009 and AA0010.
    /// </summary>
    public static class DocCommentInspector
    {
        private const string InheritDocTag = "inheritdoc";
        private const string ParamTag = "param";
        private const string ReturnsTag = "returns";
        private const string SummaryTag = "summary";
        private const string TaskNamespace = "System.Threading.Tasks";
        private const string TypeParamTag = "typeparam";

        /// <summary>
        /// Inspects the doc comment in front of a declaration.
        /// </summary>
        /// <param name="declaration">The declaration, a node for which <see cref="IsDocumentable"/> is true.</param>
        /// <param name="symbol">The symbol the declaration declares.</param>
        /// <returns>The findings, empty when the doc comment is complete.</returns>
        /// <exception cref="ArgumentNullException">An argument is null.</exception>
        public static ImmutableArray<DocCommentFinding> Inspect(SyntaxNode declaration, ISymbol symbol)
        {
            if (declaration == null)
            {
                throw new ArgumentNullException(nameof(declaration));
            }

            if (symbol == null)
            {
                throw new ArgumentNullException(nameof(symbol));
            }

            Location name = NameLocation(declaration, symbol);
            IReadOnlyList<DocCommentElement>? elements = DocComment.Read(declaration);
            if (elements == null)
            {
                return ImmutableArray.Create(new DocCommentFinding(DiagnosticIds.Rule8, DocCommentFindingKind.Missing, null, name));
            }

            List<DocCommentFinding> findings = new List<DocCommentFinding>();
            AddBlank(elements, findings);

            List<string> parameters = ParameterNames(declaration, symbol);
            List<string> typeParameters = TypeParameterNames(symbol);
            AddStale(elements, ParamTag, parameters, DocCommentFindingKind.StaleParam, findings);
            AddStale(elements, TypeParamTag, typeParameters, DocCommentFindingKind.StaleTypeParam, findings);

            DocCommentElement? inheritDoc = elements.FirstOrDefault(element => Is(element, InheritDocTag));
            if (inheritDoc != null)
            {
                if (inheritDoc.hasCref || InheritedDocSource.Exists(symbol))
                {
                    return findings.ToImmutableArray();
                }

                findings.Add(Incomplete(DocCommentFindingKind.OrphanInheritDoc, null, inheritDoc.Location));
            }

            AddMissing(elements, ParamTag, parameters, DocCommentFindingKind.MissingParam, name, findings);
            AddMissing(elements, TypeParamTag, typeParameters, DocCommentFindingKind.MissingTypeParam, name, findings);
            AddReturns(elements, symbol, name, findings);
            return findings.ToImmutableArray();
        }

        /// <summary>
        /// Decides whether a node is a declaration that needs a doc comment: a type, a delegate, a method, a
        /// constructor, a property, an indexer, an event, an operator or a conversion.
        /// </summary>
        /// <param name="node">The node to check.</param>
        /// <returns>True when the node needs a doc comment.</returns>
        public static bool IsDocumentable(SyntaxNode node)
        {
            switch (node)
            {
                case BaseTypeDeclarationSyntax _:
                case DelegateDeclarationSyntax _:
                case MethodDeclarationSyntax _:
                case ConstructorDeclarationSyntax _:
                case BasePropertyDeclarationSyntax _:
                case EventFieldDeclarationSyntax _:
                case OperatorDeclarationSyntax _:
                case ConversionOperatorDeclarationSyntax _:
                    return true;
                default:
                    return false;
            }
        }

        /// <summary>
        /// Lists the tags the doc comment of a declaration must carry, in writing order: <c>summary</c>,
        /// <c>typeparam:name</c>, <c>param:name</c> and <c>returns</c>.
        /// </summary>
        /// <param name="declaration">The declaration, a node for which <see cref="IsDocumentable"/> is true.</param>
        /// <param name="symbol">The symbol the declaration declares.</param>
        /// <returns>The tag keys.</returns>
        /// <exception cref="ArgumentNullException">An argument is null.</exception>
        public static ImmutableArray<string> RequiredTags(SyntaxNode declaration, ISymbol symbol)
        {
            if (declaration == null)
            {
                throw new ArgumentNullException(nameof(declaration));
            }

            if (symbol == null)
            {
                throw new ArgumentNullException(nameof(symbol));
            }

            ImmutableArray<string>.Builder tags = ImmutableArray.CreateBuilder<string>();
            tags.Add(SummaryTag);
            tags.AddRange(TypeParameterNames(symbol).Select(name => TypeParamTag + ":" + name));
            tags.AddRange(ParameterNames(declaration, symbol).Select(name => ParamTag + ":" + name));
            bool? returns = ReturnsRequired(symbol);
            if (returns.HasValue && returns.Value)
            {
                tags.Add(ReturnsTag);
            }

            return tags.ToImmutable();
        }

        /// <summary>Adds a finding for each blank element (AA0009).</summary>
        /// <param name="elements">The top-level elements of the doc comment.</param>
        /// <param name="findings">The list the findings are added to.</param>
        private static void AddBlank(IReadOnlyList<DocCommentElement> elements, List<DocCommentFinding> findings)
        {
            foreach (DocCommentElement element in elements.Where(element => !element.hasContent))
            {
                DocCommentFindingKind kind = BlankKind(element.Tag);
                if (kind == DocCommentFindingKind.None)
                {
                    continue;
                }

                string? tagName = element.Name.Length == 0 ? null : element.Name;
                findings.Add(new DocCommentFinding(DiagnosticIds.Rule9, kind, tagName, element.Location));
            }
        }

        /// <summary>Adds a finding for each declared name without an element.</summary>
        /// <param name="elements">The top-level elements of the doc comment.</param>
        /// <param name="tag">The element name.</param>
        /// <param name="declared">The declared names.</param>
        /// <param name="kind">The kind of finding to add.</param>
        /// <param name="location">Where to report.</param>
        /// <param name="findings">The list the findings are added to.</param>
        private static void AddMissing(
            IReadOnlyList<DocCommentElement> elements,
            string tag,
            List<string> declared,
            DocCommentFindingKind kind,
            Location location,
            List<DocCommentFinding> findings)
        {
            foreach (string name in declared.Where(name => !elements.Any(element => Is(element, tag) && string.Equals(element.Name, name, StringComparison.Ordinal))))
            {
                findings.Add(Incomplete(kind, name, location));
            }
        }

        /// <summary>Adds a finding when the returns element is missing or must not be there.</summary>
        /// <param name="elements">The top-level elements of the doc comment.</param>
        /// <param name="symbol">The symbol the declaration declares.</param>
        /// <param name="name">Where to report a missing element.</param>
        /// <param name="findings">The list the findings are added to.</param>
        private static void AddReturns(
            IReadOnlyList<DocCommentElement> elements,
            ISymbol symbol,
            Location name,
            List<DocCommentFinding> findings)
        {
            bool? required = ReturnsRequired(symbol);
            if (required == null)
            {
                return;
            }

            DocCommentElement? returns = elements.FirstOrDefault(element => Is(element, ReturnsTag));
            if (required.Value && returns == null)
            {
                findings.Add(Incomplete(DocCommentFindingKind.MissingReturns, null, name));
            }
            else if (!required.Value && returns != null)
            {
                findings.Add(Incomplete(DocCommentFindingKind.UnexpectedReturns, null, returns.Location));
            }
        }

        /// <summary>Adds a finding for each element that names nothing declared.</summary>
        /// <param name="elements">The top-level elements of the doc comment.</param>
        /// <param name="tag">The element name.</param>
        /// <param name="declared">The declared names.</param>
        /// <param name="kind">The kind of finding to add.</param>
        /// <param name="findings">The list the findings are added to.</param>
        private static void AddStale(
            IReadOnlyList<DocCommentElement> elements,
            string tag,
            List<string> declared,
            DocCommentFindingKind kind,
            List<DocCommentFinding> findings)
        {
            foreach (DocCommentElement element in elements.Where(element => Is(element, tag) && !declared.Contains(element.Name, StringComparer.Ordinal)))
            {
                findings.Add(Incomplete(kind, element.Name, element.Location));
            }
        }

        /// <summary>Gets the finding kind of a blank element.</summary>
        /// <param name="tag">The element name.</param>
        /// <returns>The kind, or None when a blank element of this name is allowed.</returns>
        private static DocCommentFindingKind BlankKind(string tag)
        {
            switch (tag)
            {
                case SummaryTag:
                    return DocCommentFindingKind.BlankSummary;
                case ParamTag:
                    return DocCommentFindingKind.BlankParam;
                case TypeParamTag:
                    return DocCommentFindingKind.BlankTypeParam;
                case ReturnsTag:
                    return DocCommentFindingKind.BlankReturns;
                default:
                    return DocCommentFindingKind.None;
            }
        }

        /// <summary>Creates an AA0010 finding.</summary>
        /// <param name="kind">The kind of finding to add.</param>
        /// <param name="tagName">The parameter or type parameter name, or null.</param>
        /// <param name="location">Where to report.</param>
        /// <returns>The finding.</returns>
        private static DocCommentFinding Incomplete(DocCommentFindingKind kind, string? tagName, Location location)
        {
            return new DocCommentFinding(DiagnosticIds.Rule10, kind, tagName, location);
        }

        /// <summary>Decides whether an element has a name.</summary>
        /// <param name="element">The element.</param>
        /// <param name="tag">The element name.</param>
        /// <returns>True when it has.</returns>
        private static bool Is(DocCommentElement element, string tag)
        {
            return string.Equals(element.Tag, tag, StringComparison.Ordinal);
        }

        /// <summary>Decides whether a type is Task or ValueTask without a result.</summary>
        /// <param name="type">The type.</param>
        /// <returns>True when it is.</returns>
        private static bool IsBareTask(ITypeSymbol type)
        {
            INamedTypeSymbol? named = type as INamedTypeSymbol;
            return named != null
                && named.Arity == 0
                && (string.Equals(named.Name, "Task", StringComparison.Ordinal)
                    || string.Equals(named.Name, "ValueTask", StringComparison.Ordinal))
                && string.Equals(named.ContainingNamespace.ToDisplayString(), TaskNamespace, StringComparison.Ordinal);
        }

        /// <summary>Gets the name token of this declaration; a partial symbol has one location per part.</summary>
        /// <param name="declaration">The declaration.</param>
        /// <param name="symbol">The symbol the declaration declares.</param>
        /// <returns>The location.</returns>
        private static Location NameLocation(SyntaxNode declaration, ISymbol symbol)
        {
            return PartialSymbols.WithImplementation(symbol)
                .SelectMany(part => part.Locations)
                .First(location => location.SourceTree == declaration.SyntaxTree && declaration.Span.Contains(location.SourceSpan));
        }

        /// <summary>Gets the names of the parameters to document.</summary>
        /// <param name="declaration">The declaration.</param>
        /// <param name="symbol">The symbol the declaration declares.</param>
        /// <returns>The names.</returns>
        private static List<string> ParameterNames(SyntaxNode declaration, ISymbol symbol)
        {
            switch (symbol)
            {
                case IMethodSymbol method:
                    return method.Parameters.Select(parameter => parameter.Name).ToList();
                case IPropertySymbol property:
                    return property.Parameters.Select(parameter => parameter.Name).ToList();
                case INamedTypeSymbol type when type.DelegateInvokeMethod != null:
                    return type.DelegateInvokeMethod.Parameters.Select(parameter => parameter.Name).ToList();
                default:
                    return PrimaryConstructorParameterNames(declaration);
            }
        }

        /// <summary>Gets the parameter names of a primary constructor.</summary>
        /// <param name="declaration">The declaration.</param>
        /// <returns>The names, empty without one.</returns>
        private static List<string> PrimaryConstructorParameterNames(SyntaxNode declaration)
        {
            TypeDeclarationSyntax? type = declaration as TypeDeclarationSyntax;
            if (type == null || type.ParameterList == null)
            {
                return new List<string>();
            }

            return type.ParameterList.Parameters.Select(parameter => parameter.Identifier.ValueText).ToList();
        }

        /// <summary>Decides whether a method gives its caller a value.</summary>
        /// <param name="method">The method or delegate invoke method.</param>
        /// <returns>True when it does.</returns>
        private static bool ReturnsAValue(IMethodSymbol method)
        {
            return method.MethodKind != MethodKind.Constructor
                && method.MethodKind != MethodKind.StaticConstructor
                && !method.ReturnsVoid
                && !IsBareTask(method.ReturnType);
        }

        /// <summary>Decides whether a declaration needs a returns element.</summary>
        /// <param name="symbol">The symbol the declaration declares.</param>
        /// <returns>True or false, or null when the rule says nothing about it.</returns>
        private static bool? ReturnsRequired(ISymbol symbol)
        {
            switch (symbol)
            {
                case IMethodSymbol method:
                    return ReturnsAValue(method);
                case IPropertySymbol property when property.IsIndexer && property.GetMethod != null:
                    return true;
                case INamedTypeSymbol type when type.DelegateInvokeMethod != null:
                    return ReturnsAValue(type.DelegateInvokeMethod);
                default:
                    return null;
            }
        }

        /// <summary>Gets the names of the type parameters to document.</summary>
        /// <param name="symbol">The symbol the declaration declares.</param>
        /// <returns>The names.</returns>
        private static List<string> TypeParameterNames(ISymbol symbol)
        {
            switch (symbol)
            {
                case IMethodSymbol method:
                    return method.TypeParameters.Select(parameter => parameter.Name).ToList();
                case INamedTypeSymbol type:
                    return type.TypeParameters.Select(parameter => parameter.Name).ToList();
                default:
                    return new List<string>();
            }
        }
    }
}
