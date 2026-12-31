// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Globalization;
using System.IO;
using System.Linq;
using AnointedAutomation.Freestanding.CodeGen;
using AnointedAutomation.Freestanding.Linking;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;

namespace AnointedAutomation.Freestanding
{
    /// <summary>
    /// Builds a freestanding image from source.
    /// </summary>
    public static class FreestandingPipeline
    {
        /// <summary>
        /// Builds the image described by the request.
        /// </summary>
        /// <param name="request">The build request.</param>
        /// <returns>The link result.</returns>
        public static LinkResult Build(FreestandingBuildRequest request)
        {
            if (request == null)
            {
                throw new ArgumentNullException("request");
            }

            List<SyntaxTree> trees = new List<SyntaxTree>();
            for (int i = 0; i < request.SourceFiles.Length; i++)
            {
                string path = request.SourceFiles[i];
                string text = File.ReadAllText(path);
                CSharpParseOptions parseOptions = CSharpParseOptions.Default.WithLanguageVersion(LanguageVersion.Preview);
                SyntaxTree tree = CSharpSyntaxTree.ParseText(text, parseOptions, path);
                trees.Add(tree);
            }

            List<MetadataReference> refs = new List<MetadataReference>();
            for (int i = 0; i < request.References.Length; i++)
            {
                string referencePath = request.References[i];
                if (string.Equals(referencePath, string.Empty, StringComparison.Ordinal))
                {
                    continue;
                }

                refs.Add(MetadataReference.CreateFromFile(referencePath));
            }

            if (refs.Count == 0)
            {
                refs.Add(MetadataReference.CreateFromFile(typeof(object).Assembly.Location));
            }

            CSharpCompilationOptions options = new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary, allowUnsafe: true);
            CSharpCompilation compilation = CSharpCompilation.Create(request.OutputName, trees, refs, options);
            FreestandingValidationResult validation = FreestandingValidator.Validate(compilation);
            if (!validation.IsValid)
            {
                List<LinkDiagnostic> diagnostics = new List<LinkDiagnostic>();
                for (int i = 0; i < validation.Diagnostics.Length; i++)
                {
                    Diagnostic diag = validation.Diagnostics[i];
                    string file = string.Empty;
                    int line = 0;
                    int col = 0;
                    if (diag.Location != Location.None)
                    {
                        FileLinePositionSpan span = diag.Location.GetLineSpan();
                        if (span.Path == null)
                        {
                            file = string.Empty;
                        }
                        else
                        {
                            file = span.Path;
                        }
                        line = span.StartLinePosition.Line + 1;
                        col = span.StartLinePosition.Character + 1;
                    }

                    diagnostics.Add(new LinkDiagnostic(file, line, col, diag.Id, diag.GetMessage(CultureInfo.InvariantCulture)));
                }

                return new LinkResult(diagnostics.ToImmutableArray(), ImmutableArray<LinkSymbol>.Empty, string.Empty, string.Empty, string.Empty, string.Empty);
            }

            CodeGenResult generated = CodeGenerator.Generate(validation, compilation);
            LinkRequest linkRequest = new LinkRequest(generated, null, request.Objects, request.ImageBase, request.EntrySymbol, request.OutputDirectory, request.OutputName);
            return ImageLinker.Link(linkRequest);
        }
    }
}
