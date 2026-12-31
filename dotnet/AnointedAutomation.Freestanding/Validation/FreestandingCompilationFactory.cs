// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;

namespace AnointedAutomation.Freestanding.Validation
{
    /// <summary>
    /// Builds a <see cref="CSharpCompilation" /> for freestanding validation.
    /// </summary>
    public static class FreestandingCompilationFactory
    {
        /// <summary>
        /// Creates a compilation.
        /// </summary>
        /// <param name="sourcePaths">Source file paths.</param>
        /// <param name="referencePaths">Reference assembly paths.</param>
        /// <param name="parseOptions">Parse options.</param>
        /// <returns>The compilation.</returns>
        /// <exception cref="ArgumentNullException">Thrown when an argument is null.</exception>
        public static CSharpCompilation Create(IReadOnlyList<string> sourcePaths, IReadOnlyList<string> referencePaths, CSharpParseOptions parseOptions)
        {
            if (sourcePaths == null)
            {
                throw new ArgumentNullException(nameof(sourcePaths));
            }

            if (referencePaths == null)
            {
                throw new ArgumentNullException(nameof(referencePaths));
            }

            if (parseOptions == null)
            {
                throw new ArgumentNullException(nameof(parseOptions));
            }

            List<SyntaxTree> trees = new List<SyntaxTree>();
            AddSourcePaths(trees, sourcePaths, parseOptions);
            AddIntrinsicSources(trees, parseOptions);
            AddOwnershipFreestandingSources(trees, parseOptions);

            List<MetadataReference> refs = BuildReferences(referencePaths);
            AddTrustedPlatformAssemblies(refs);

            return CSharpCompilation.Create(
                "FreestandingCompilation",
                trees,
                refs,
                new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary)
                    .WithAllowUnsafe(true)
                    .WithOverflowChecks(false));
        }

        private static void AddEmbeddedSource(List<SyntaxTree> trees, System.Reflection.Assembly asm, string name, CSharpParseOptions parseOptions)
        {
            using (System.IO.Stream? stream = asm.GetManifestResourceStream(name))
            {
                if (stream == null)
                {
                    return;
                }

                using (System.IO.StreamReader reader = new System.IO.StreamReader(stream))
                {
                    string text = reader.ReadToEnd();
                    trees.Add(CSharpSyntaxTree.ParseText(text, parseOptions, name));
                }
            }
        }

        private static void AddIntrinsicSources(List<SyntaxTree> trees, CSharpParseOptions parseOptions)
        {
            System.Reflection.Assembly asm = typeof(FreestandingCompilationFactory).Assembly;
            foreach (string name in asm.GetManifestResourceNames())
            {
                if (!name.EndsWith(".cs", StringComparison.Ordinal))
                {
                    continue;
                }

                if (name.IndexOf("Intrinsics", StringComparison.Ordinal) < 0)
                {
                    continue;
                }

                AddEmbeddedSource(trees, asm, name, parseOptions);
            }
        }

        private static void AddOwnershipFreestandingSources(List<SyntaxTree> trees, CSharpParseOptions parseOptions)
        {
            string? ownershipDir = ResolveFreestandingDirectory("AnointedAutomation.Ownership", "freestanding");
            if (ownershipDir == null || !Directory.Exists(ownershipDir))
            {
                return;
            }

            foreach (string file in Directory.GetFiles(ownershipDir, "*.cs", SearchOption.AllDirectories))
            {
                AddSourceFile(trees, file, parseOptions);
            }
        }

        private static void AddSourceFile(List<SyntaxTree> trees, string path, CSharpParseOptions parseOptions)
        {
            string text = File.ReadAllText(path);
            trees.Add(CSharpSyntaxTree.ParseText(text, parseOptions, path));
        }

        private static void AddSourcePaths(List<SyntaxTree> trees, IReadOnlyList<string> sourcePaths, CSharpParseOptions parseOptions)
        {
            foreach (string path in sourcePaths)
            {
                if (path == null)
                {
                    throw new ArgumentNullException(nameof(sourcePaths));
                }

                AddSourceFile(trees, path, parseOptions);
            }
        }

        private static void AddTrustedPlatformAssemblies(List<MetadataReference> refs)
        {
            string? tpas = AppContext.GetData("TRUSTED_PLATFORM_ASSEMBLIES") as string;
            if (string.IsNullOrEmpty(tpas))
            {
                return;
            }

            foreach (string p in tpas.Split(Path.PathSeparator).Where(File.Exists))
            {
                refs.Add(MetadataReference.CreateFromFile(p));
            }
        }

        private static List<MetadataReference> BuildReferences(IReadOnlyList<string> referencePaths)
        {
            List<MetadataReference> refs = new List<MetadataReference>();
            foreach (string r in referencePaths)
            {
                if (r == null)
                {
                    throw new ArgumentNullException(nameof(referencePaths));
                }

                refs.Add(MetadataReference.CreateFromFile(r));
            }

            return refs;
        }

        private static string? ResolveFreestandingDirectory(string packageName, string folder)
        {
            string dir = AppContext.BaseDirectory;
            for (int i = 0; i < 10; i++)
            {
                string candidate = Path.Combine(dir, packageName, folder);
                if (Directory.Exists(candidate))
                {
                    return candidate;
                }

                candidate = Path.Combine(dir, "dotnet", packageName, folder);
                if (Directory.Exists(candidate))
                {
                    return candidate;
                }

                DirectoryInfo? parent = Directory.GetParent(dir);
                if (parent == null)
                {
                    break;
                }

                dir = parent.FullName;
            }

            return null;
        }
    }
}
