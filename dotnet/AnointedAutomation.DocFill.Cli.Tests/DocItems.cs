// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Xunit;

namespace AnointedAutomation.DocFill.Cli.Tests
{
    /// <summary>
    /// Builds work items from source text, without loading a project.
    /// </summary>
    internal static class DocItems
    {
        /// <summary>
        /// Gets a configuration with every value set.
        /// </summary>
        /// <param name="cachePath">Where the answers are cached.</param>
        /// <returns>The configuration.</returns>
        public static DocFillConfig Config(string cachePath)
        {
            return new DocFillConfig
            {
                CachePath = cachePath,
                MaxAttempts = 1,
                MaxCallsPerRun = 100,
                MaxInputCharsPerCall = 60000,
                MaxTokens = 1000,
                Model = "fake",
                PreviewPath = cachePath + ".md",
                RetryBaseDelayMilliseconds = 1,
                TimeoutSeconds = 30
            };
        }

        /// <summary>
        /// Gets one item for every method of the source, each needing the same tags.
        /// </summary>
        /// <param name="source">The C# source.</param>
        /// <param name="filePath">The path the source is said to be in.</param>
        /// <param name="neededTags">The tags every item needs.</param>
        /// <returns>The items in source order.</returns>
        public static IReadOnlyList<DocWorkItem> Methods(string source, string filePath, IReadOnlyList<string> neededTags)
        {
            SyntaxTree tree = CSharpSyntaxTree.ParseText(source, path: filePath, encoding: System.Text.Encoding.UTF8);
            CSharpCompilation compilation = CSharpCompilation.Create(
                "Items",
                new[] { tree },
                new[] { MetadataReference.CreateFromFile(typeof(object).Assembly.Location) });
            SemanticModel model = compilation.GetSemanticModel(tree);
            List<DocWorkItem> items = new List<DocWorkItem>();
            foreach (MethodDeclarationSyntax method in tree.GetRoot().DescendantNodes().OfType<MethodDeclarationSyntax>())
            {
                IMethodSymbol? symbol = model.GetDeclaredSymbol(method);
                Assert.NotNull(symbol);
                string? docId = symbol.GetDocumentationCommentId();
                Assert.NotNull(docId);
                items.Add(new DocWorkItem(
                    filePath,
                    tree.GetLineSpan(method.Span).StartLinePosition.Line + 1,
                    docId,
                    symbol.Kind,
                    neededTags,
                    ContentHasher.Hash(method),
                    new DocDeclaration(method, symbol)));
            }

            return items;
        }

        /// <summary>
        /// Gets a new folder under the temporary folder.
        /// </summary>
        /// <returns>The folder path.</returns>
        public static string TemporaryFolder()
        {
            string folder = Path.Combine(Path.GetTempPath(), "docfill-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(folder);
            return folder;
        }
    }
}
