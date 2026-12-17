// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Immutable;
using System.Composition;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CodeActions;
using Microsoft.CodeAnalysis.CodeFixes;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace AnointedAutomation.Analyzers.CodeFixes
{
    /// <summary>Organizes one declaration at a time, carrying comments and attributes with each member.</summary>
    [ExportCodeFixProvider(LanguageNames.CSharp, Name = nameof(MemberOrderCodeFixProvider)), Shared]
    public sealed class MemberOrderCodeFixProvider : CodeFixProvider
    {
        /// <inheritdoc/>
        public override ImmutableArray<string> FixableDiagnosticIds { get; } = ImmutableArray.Create(
            DiagnosticIds.Rule11, DiagnosticIds.Rule12, DiagnosticIds.Rule13, DiagnosticIds.Rule14,
            DiagnosticIds.Rule15, DiagnosticIds.Rule16, DiagnosticIds.Rule17, DiagnosticIds.Rule18);

        /// <inheritdoc/>
        public override FixAllProvider GetFixAllProvider() => WellKnownFixAllProviders.BatchFixer;

        /// <inheritdoc/>
        public override async Task RegisterCodeFixesAsync(CodeFixContext context)
        {
            Document document = context.Document;
            SyntaxNode? root = await document.GetSyntaxRootAsync(context.CancellationToken).ConfigureAwait(false);
            SemanticModel? model = await document.GetSemanticModelAsync(context.CancellationToken).ConfigureAwait(false);
            if (root == null || model == null) return;

            TypeDeclarationSyntax? type = root.FindNode(context.Span).FirstAncestorOrSelf<TypeDeclarationSyntax>();
            if (type == null || type.ContainsDiagnostics || type.ContainsDirectives) return;
            MemberOrder[] items = MemberOrder.Read(type, model, context.CancellationToken).ToArray();
            if (items.Length != type.Members.Count || items.Select(x => x.Node).Distinct().Count() != items.Length) return;

            MemberDeclarationSyntax[] sorted = MemberOrder.Sort(items).Select(x => x.Node).ToArray();
            if (!SafeToMove(type, sorted)) return;

            const string title = "Organize members of this type";
            context.RegisterCodeFix(CodeAction.Create(title, token =>
            {
                token.ThrowIfCancellationRequested();
                TypeDeclarationSyntax updated = type.WithMembers(SyntaxFactory.List(sorted));
                return Task.FromResult(document.WithSyntaxRoot(root.ReplaceNode(type, updated)));
            }, title), context.Diagnostics);
        }

        private static bool SafeToMove(TypeDeclarationSyntax type, MemberDeclarationSyntax[] sorted)
        {
            if (!type.Members.Where(HasInitializer).SequenceEqual(sorted.Where(HasInitializer))) return false;
            // Storage order matters for records, sequential layout and interop contracts.
            if (type.Kind() == SyntaxKind.ClassDeclaration && type.AttributeLists.Count == 0 &&
                !type.Modifiers.Any(SyntaxKind.PartialKeyword)) return true;
            return type.Members.Where(LayoutSensitive).SequenceEqual(sorted.Where(LayoutSensitive));
        }

        private static bool LayoutSensitive(MemberDeclarationSyntax member) =>
            member.Kind() != SyntaxKind.MethodDeclaration && member.Kind() != SyntaxKind.ConstructorDeclaration;

        private static bool HasInitializer(MemberDeclarationSyntax member)
        {
            switch (member)
            {
                case BaseFieldDeclarationSyntax field:
                    return field.Declaration.Variables.Any(v => v.Initializer != null) &&
                        !field.Modifiers.Any(SyntaxKind.ConstKeyword);
                case PropertyDeclarationSyntax property:
                    return property.Initializer != null;
                default:
                    return false;
            }
        }
    }
}
