// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Globalization;
using System.Linq;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Diagnostics;

namespace AnointedAutomation.Analyzers
{
    /// <summary>
    /// AA0007: a property or field name follows the Anointed hybrid casing. A member whose type is a value type, and
    /// every member of a struct, is camelCase; a member whose type is a reference type is PascalCase.
    /// </summary>
    /// <remarks>
    /// This is the same rule as <c>Serialization.Naming.NamingRules.IsCamelMember</c>, reproduced with Roslyn symbols,
    /// because an .editorconfig rule cannot see the member's type. A member that mirrors a third-party name through an
    /// attribute keeps that name: those attributes are skipped, because the wire name is the attribute's job.
    /// </remarks>
    [DiagnosticAnalyzer(LanguageNames.CSharp)]
    public sealed class HybridMemberCasingAnalyzer : DiagnosticAnalyzer
    {
        private const string BsonElementAttribute = "MongoDB.Bson.Serialization.Attributes.BsonElementAttribute";
        private const string CamelText = "camelCase";
        private const string DataMemberAttribute = "System.Runtime.Serialization.DataMemberAttribute";
        private const string DataMemberNameArgument = "Name";

        /// <summary>
        /// The diagnostic property that carries the expected name, so the code fix renames without reading the message.
        /// </summary>
        internal const string ExpectedNameProperty = "expectedName";

        internal const string HelpLink = "https://github.com/AnointedAutomation/AnointedAutomation/blob/master/dotnet/AnointedAutomation.Analyzers/docs/AA0007.md";

        private const string JsonPropertyAttribute = "Newtonsoft.Json.JsonPropertyAttribute";
        private const string JsonPropertyNameAttribute = "System.Text.Json.Serialization.JsonPropertyNameAttribute";
        private const string PascalText = "PascalCase";
        private const string ReferenceTypeText = "reference-type";
        /// <summary>
        /// Attribute full names that mark a member as mirroring a third-party name, added to the defaults of
        /// <see cref="SkipAttributesKey"/>.
        /// </summary>
        public const string SkipAttributesKey = "aa0007.skip_attributes";
        private const string ValueTypeText = "value-type";

        private static readonly string[] DefaultSkipAttributes =
        {
            JsonPropertyAttribute,
            JsonPropertyNameAttribute,
            BsonElementAttribute,
            DataMemberAttribute
        };

        internal static readonly DiagnosticDescriptor Rule = new DiagnosticDescriptor(
            id: DiagnosticIds.Rule7,
            title: "Use the Anointed hybrid member casing",
            messageFormat: "'{0}' should be '{1}': {2} members are {3} in the Anointed casing",
            category: DiagnosticIds.Category,
            defaultSeverity: DiagnosticSeverity.Warning,
            isEnabledByDefault: true,
            description: "A property or field whose type is a value type, and every member of a struct, is camelCase; a member whose type is a reference type is PascalCase. A member that mirrors a third-party name through JsonProperty, JsonPropertyName, BsonElement or DataMember(Name) is skipped.",
            helpLinkUri: HelpLink);

        /// <summary>
        /// Gets the descriptors this analyzer reports: the rule and the shared AA9000 error for an option it cannot
        /// read.
        /// </summary>
        public override ImmutableArray<DiagnosticDescriptor> SupportedDiagnostics =>
            ImmutableArray.Create(Rule, AnalyzerDiagnostics.InvalidOption);

        /// <summary>
        /// Registers the property and field symbols, with one parsed option set per compilation.
        /// </summary>
        /// <param name="context">The analysis context.</param>
        public override void Initialize(AnalysisContext context)
        {
            context.ConfigureGeneratedCodeAnalysis(GeneratedCodeAnalysisFlags.None);
            context.EnableConcurrentExecution();
            context.RegisterCompilationStartAction(startContext =>
            {
                AnalyzerOptionsReader reader = new AnalyzerOptionsReader(startContext.Options);
                startContext.RegisterSymbolAction(
                    symbolContext => Analyze(symbolContext, reader),
                    SymbolKind.Property,
                    SymbolKind.Field);

                startContext.RegisterCompilationEndAction(endContext =>
                {
                    foreach (Diagnostic diagnostic in reader.Diagnostics)
                    {
                        endContext.ReportDiagnostic(diagnostic);
                    }
                });
            });
        }

        private static void Analyze(SymbolAnalysisContext context, AnalyzerOptionsReader reader)
        {
            ISymbol member = context.Symbol;
            if (!IsCandidate(member))
            {
                return;
            }

            Location? location = DeclaringLocation(member);
            if (location == null || location.SourceTree == null || GeneratedCode.IsGenerated(location.SourceTree))
            {
                return;
            }

            INamedTypeSymbol? containing = member.ContainingType;
            if (containing == null || !IsClassOrStruct(containing.TypeKind))
            {
                return;
            }

            if (IsExcluded(member, containing) || HasSkipAttribute(member, reader, location.SourceTree))
            {
                return;
            }

            ReportIfNeeded(context, member, containing, location);
        }

        private static CasingKind CasingFor(ITypeSymbol memberType, INamedTypeSymbol containing)
        {
            if (containing.IsValueType)
            {
                return CasingKind.Camel;
            }

            ITypeSymbol unwrapped = UnwrapNullable(memberType);
            if (unwrapped is ITypeParameterSymbol parameter)
            {
                return CasingForTypeParameter(parameter);
            }

            return unwrapped.IsValueType ? CasingKind.Camel : CasingKind.Pascal;
        }

        private static CasingKind CasingForTypeParameter(ITypeParameterSymbol parameter)
        {
            if (parameter.HasValueTypeConstraint || parameter.HasUnmanagedTypeConstraint)
            {
                return CasingKind.Camel;
            }

            if (parameter.HasReferenceTypeConstraint)
            {
                return CasingKind.Pascal;
            }

            foreach (ITypeSymbol constraint in parameter.ConstraintTypes)
            {
                if (!constraint.IsValueType)
                {
                    return CasingKind.Pascal;
                }
            }

            return CasingKind.None;
        }

        private static Location? DeclaringLocation(ISymbol member)
        {
            foreach (Location location in member.Locations)
            {
                if (location.IsInSource)
                {
                    return location;
                }
            }

            return null;
        }

        private static bool HasNamedArgument(AttributeData attribute, string name)
        {
            foreach (KeyValuePair<string, TypedConstant> argument in attribute.NamedArguments)
            {
                if (!string.Equals(argument.Key, name, StringComparison.Ordinal))
                {
                    continue;
                }

                if (argument.Value.Value is string text && text.Length > 0)
                {
                    return true;
                }
            }

            return false;
        }

        private static bool HasSkipAttribute(ISymbol member, AnalyzerOptionsReader reader, SyntaxTree tree)
        {
            ImmutableArray<string> configured = reader.GetStringList(tree, SkipAttributesKey);
            foreach (AttributeData attribute in member.GetAttributes())
            {
                INamedTypeSymbol? attributeClass = attribute.AttributeClass;
                if (attributeClass == null)
                {
                    continue;
                }

                string name = attributeClass.ToDisplayString();
                if (!IsSkipped(name, attribute, configured))
                {
                    continue;
                }

                return true;
            }

            return false;
        }

        private static bool ImplementsInterface(ISymbol member)
        {
            // An explicit implementation (bool IFoo.IsDirty) carries the qualified name, so the lookup by name below
            // never finds it; its name is fixed by the interface and cannot be renamed.
            if (member is IPropertySymbol property && property.ExplicitInterfaceImplementations.Length > 0)
            {
                return true;
            }

            INamedTypeSymbol containing = member.ContainingType;
            foreach (INamedTypeSymbol iface in containing.AllInterfaces)
            {
                foreach (ISymbol candidate in iface.GetMembers(member.Name))
                {
                    ISymbol? implementation = containing.FindImplementationForInterfaceMember(candidate);
                    if (implementation != null && SymbolEqualityComparer.Default.Equals(implementation, member))
                    {
                        return true;
                    }
                }
            }

            return false;
        }

        private static bool IsCandidate(ISymbol member)
        {
            if (member.IsImplicitlyDeclared || member.IsStatic)
            {
                return false;
            }

            if (member is IFieldSymbol field)
            {
                return !field.IsConst;
            }

            return member is IPropertySymbol;
        }

        private static bool IsClassOrStruct(TypeKind kind)
        {
            return kind == TypeKind.Class || kind == TypeKind.Struct;
        }

        private static bool IsExcluded(ISymbol member, INamedTypeSymbol containing)
        {
            if (member.IsOverride || ImplementsInterface(member))
            {
                return true;
            }

            // A private field whose name starts with '_' is the backing-field convention, not a member a caller sees.
            // A private field of a type that implements an interface is often the state behind that implementation,
            // so it keeps its own name as well.
            if (!(member is IFieldSymbol field) || field.DeclaredAccessibility != Accessibility.Private)
            {
                return false;
            }

            return member.Name.StartsWith("_", StringComparison.Ordinal) || containing.AllInterfaces.Length > 0;
        }

        private static bool IsSkipped(string attributeName, AttributeData attribute, ImmutableArray<string> configured)
        {
            if (string.Equals(attributeName, DataMemberAttribute, StringComparison.Ordinal))
            {
                // A DataMember without a Name does not rename anything, so the C# name is still the wire name.
                return HasNamedArgument(attribute, DataMemberNameArgument);
            }

            return DefaultSkipAttributes.Any(entry => string.Equals(attributeName, entry, StringComparison.Ordinal))
                || configured.Any(entry => string.Equals(attributeName, entry, StringComparison.Ordinal));
        }

        private static ITypeSymbol? MemberType(ISymbol member)
        {
            if (member is IPropertySymbol property)
            {
                return property.Type;
            }

            if (member is IFieldSymbol field)
            {
                return field.Type;
            }

            return null;
        }

        private static void ReportIfNeeded(SymbolAnalysisContext context, ISymbol member, INamedTypeSymbol containing, Location location)
        {
            string name = member.Name;
            if (name.Length == 0 || !char.IsLetter(name[0]))
            {
                return;
            }

            ITypeSymbol? memberType = MemberType(member);
            if (memberType == null)
            {
                return;
            }

            CasingKind kind = CasingFor(memberType, containing);
            if (kind == CasingKind.None)
            {
                return;
            }

            string expected = WithFirstCharacter(name, kind == CasingKind.Camel ? char.ToLowerInvariant(name[0]) : char.ToUpperInvariant(name[0]));
            if (string.Equals(expected, name, StringComparison.Ordinal))
            {
                return;
            }

            ImmutableDictionary<string, string?>.Builder properties = ImmutableDictionary.CreateBuilder<string, string?>();
            properties.Add(ExpectedNameProperty, expected);

            context.ReportDiagnostic(Diagnostic.Create(
                Rule,
                location,
                properties.ToImmutable(),
                name,
                expected,
                kind == CasingKind.Camel ? ValueTypeText : ReferenceTypeText,
                kind == CasingKind.Camel ? CamelText : PascalText));
        }

        private static ITypeSymbol UnwrapNullable(ITypeSymbol type)
        {
            if (type is INamedTypeSymbol named
                && named.OriginalDefinition.SpecialType == SpecialType.System_Nullable_T
                && named.TypeArguments.Length == 1)
            {
                return named.TypeArguments[0];
            }

            return type;
        }

        private static string WithFirstCharacter(string name, char first)
        {
            if (name[0] == first)
            {
                return name;
            }

            return first.ToString(CultureInfo.InvariantCulture) + name.Substring(1);
        }

        private enum CasingKind
        {
            None,
            Camel,
            Pascal
        }
    }
}
