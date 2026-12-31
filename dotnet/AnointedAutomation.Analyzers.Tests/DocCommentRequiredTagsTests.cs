// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System.Linq;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Xunit;

namespace AnointedAutomation.Analyzers.Tests
{
    /// <summary>
    /// Covers <see cref="DocCommentInspector.RequiredTags"/>.
    /// </summary>
    public class DocCommentRequiredTagsTests
    {
        /// <summary>
        /// Proves a generic method with a result needs every tag, in writing order.
        /// </summary>
        [Fact]
        public void RequiredTags_GenericMethod_ListsEveryTag()
        {
            Assert.Equal(
                new[] { "summary", "typeparam:T", "param:value", "returns" },
                Tags("class C { T Echo<T>(T value) => value; }"));
        }

        /// <summary>
        /// Proves a void method without parameters needs only a summary.
        /// </summary>
        [Fact]
        public void RequiredTags_VoidMethod_ListsSummaryOnly()
        {
            Assert.Equal(new[] { "summary" }, Tags("class C { void Run() { } }"));
        }

        /// <summary>
        /// Gets the required tags of the one method of a source.
        /// </summary>
        /// <param name="source">The source.</param>
        /// <returns>The tags.</returns>
        private static string[] Tags(string source)
        {
            SyntaxTree tree = CSharpSyntaxTree.ParseText(source);
            CSharpCompilation compilation = CSharpCompilation.Create("Tags", new[] { tree });
            MethodDeclarationSyntax method = tree.GetRoot().DescendantNodes().OfType<MethodDeclarationSyntax>().Single();
            IMethodSymbol? symbol = compilation.GetSemanticModel(tree).GetDeclaredSymbol(method);
            Assert.NotNull(symbol);
            return DocCommentInspector.RequiredTags(method, symbol).ToArray();
        }
    }
}
