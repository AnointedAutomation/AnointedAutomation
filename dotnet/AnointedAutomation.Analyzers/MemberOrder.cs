// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AnointedAutomation.Analyzers
{
    // Linked into the fixer so the diagnostic and the edit use the same stable sort.
    internal sealed class MemberOrder
    {
        private readonly int group;
        private readonly Section section;
        private readonly string name;
        internal readonly MemberDeclarationSyntax Node;

        private MemberOrder(MemberDeclarationSyntax node, Section section, int group, string name)
        {
            Node = node;
            this.section = section;
            this.group = group;
            this.name = name;
        }

        internal static IEnumerable<MemberOrder> Read(TypeDeclarationSyntax type, SemanticModel model, CancellationToken token)
        {
            foreach (MemberDeclarationSyntax node in type.Members)
            {
                token.ThrowIfCancellationRequested();
                BaseFieldDeclarationSyntax? field = node as BaseFieldDeclarationSyntax;
                if (field != null)
                {
                    foreach (VariableDeclaratorSyntax variable in field.Declaration.Variables)
                    {
                        MemberOrder? item = Describe(node, model.GetDeclaredSymbol(variable, token));
                        if (item != null) yield return item;
                    }
                    continue;
                }

                MemberOrder? member = Describe(node, model.GetDeclaredSymbol(node, token));
                if (member != null) yield return member;
            }
        }

        internal static IEnumerable<MemberOrder> Sort(IEnumerable<MemberOrder> items)
        {
            return items.OrderBy(x => x.section).ThenBy(x => x.group)
                .ThenBy(x => x.name, StringComparer.OrdinalIgnoreCase)
                .ThenBy(x => x.name, StringComparer.Ordinal);
        }

        internal static IEnumerable<int> Violations(IEnumerable<MemberOrder> items)
        {
            HashSet<(int, string)> seen = new HashSet<(int, string)>();
            MemberOrder? previous = null;
            foreach (MemberOrder current in items)
            {
                if (previous != null)
                {
                    int rule = previous.Inversion(current);
                    if (rule >= 0) yield return rule;
                }

                if (current.section == Section.Method && !seen.Add((current.group, current.name)) &&
                    (previous == null || previous.section != Section.Method || previous.group != current.group ||
                     !string.Equals(previous.name, current.name, StringComparison.Ordinal)))
                {
                    yield return 6;
                }
                previous = current;
            }
        }

        private static int Access(Accessibility access) => access switch
        {
            Accessibility.Public => 0,
            Accessibility.ProtectedOrInternal => 1,
            Accessibility.Protected => 2,
            Accessibility.ProtectedAndInternal => 3,
            Accessibility.Internal => 4,
            _ => 5
        };

        private static MemberOrder? Describe(MemberDeclarationSyntax node, ISymbol? symbol)
        {
            if (symbol is IFieldSymbol field)
            {
                return DescribeField(node, field);
            }

            if (symbol is IMethodSymbol method)
            {
                return DescribeMethod(node, method);
            }

            if (symbol is IPropertySymbol property)
            {
                return new MemberOrder(node, Section.Property, Access(property.DeclaredAccessibility), property.Name);
            }

            if (symbol is IEventSymbol handler)
            {
                return new MemberOrder(node, Section.Event, 0, handler.Name);
            }

            if (symbol is INamedTypeSymbol nested)
            {
                return new MemberOrder(node, Section.Nested, 0, nested.Name);
            }

            return null;
        }

        private static MemberOrder DescribeField(MemberDeclarationSyntax node, IFieldSymbol field)
        {
            Section kind = FieldSection(field);
            int category = kind >= Section.Readonly && field.Type.IsReferenceType ? 1 : 0;
            return new MemberOrder(node, kind, category, field.Name);
        }

        private static MemberOrder? DescribeMethod(MemberDeclarationSyntax node, IMethodSymbol method)
        {
            if (method.MethodKind == MethodKind.Constructor || method.MethodKind == MethodKind.StaticConstructor)
            {
                return new MemberOrder(node, Section.Constructor, method.Parameters.Length, "");
            }

            if (node.Kind() == SyntaxKind.MethodDeclaration)
            {
                return new MemberOrder(node, Section.Method, Access(method.DeclaredAccessibility), method.Name);
            }

            return null;
        }

        private static Section FieldSection(IFieldSymbol field)
        {
            if (field.IsConst) return Section.Constant;
            if (field.IsStatic) return field.IsReadOnly ? Section.StaticReadonly : Section.Static;
            return field.IsReadOnly ? Section.Readonly : Section.Field;
        }

        private int Inversion(MemberOrder next)
        {
            if (section != next.section) return section > next.section ? 0 : -1;
            if (group < next.group) return -1;
            if (group > next.group)
            {
                if (section == Section.Constructor) return 5;
                return section == Section.Field || section == Section.Readonly ? 4 : 0;
            }

            int comparison = StringComparer.OrdinalIgnoreCase.Compare(name, next.name);
            if (comparison == 0) comparison = StringComparer.Ordinal.Compare(name, next.name);
            if (comparison <= 0) return -1;
            return section switch
            {
                Section.Property => 2,
                Section.Method => 3,
                Section.Event => 0,
                Section.Nested => 7,
                _ => 1
            };
        }

        private enum Section
        {
            Constant, StaticReadonly, Static, Readonly, Field, Constructor,
            Property, Event, Method, Nested
        }
    }
}
