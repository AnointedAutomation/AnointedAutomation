// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.IO;
using System.Linq;
using System.Threading;
using AnointedAutomation.Ownership;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.Text;
using Xunit;

namespace AnointedAutomation.Ownership.Analyzers.Tests
{
    /// <summary>
    /// Tests for the required ownership validation API.
    /// </summary>
    public class OwnershipValidationTests
    {
        private const string MovedOwnerSource = @"
using AnointedAutomation.Ownership;

sealed class Foo { }

class Test
{
    void M()
    {
        Owner<Foo> a = Owner<Foo>.Create(() => new Foo(), _ => { });
        Owner<Foo> b = a.Move();
        Foo x = a.Value;
        System.Console.WriteLine(x);
    }
}
";

        /// <summary>
        /// Proves a clean source with no ownership violation returns no validation errors.
        /// </summary>
        [Fact]
        public void CleanSource_NoErrors()
        {
            CSharpCompilation compilation = CreateCompilation(@"
class Test
{
    void M()
    {
        int x = 1;
        System.Console.WriteLine(x);
    }
}
");

            ImmutableArray<OwnershipValidationError> errors = OwnershipValidation.Validate(compilation, CancellationToken.None);

            Assert.Empty(errors);
        }

        /// <summary>
        /// Proves an editorconfig severity of none still produces an error in required validation.
        /// </summary>
        [Fact]
        public void EditorConfigSeverityNone_StillError()
        {
            string editorConfig = "root = true\n\n[*.cs]\ndotnet_diagnostic.AA1001.severity = none\n";
            CSharpCompilation compilation = CreateCompilationWithEditorConfig(MovedOwnerSource, editorConfig);

            ImmutableArray<OwnershipValidationError> errors = OwnershipValidation.Validate(compilation, CancellationToken.None);

            Assert.Contains(errors, e => string.Equals(e.Id, "AA1001", StringComparison.Ordinal));
        }

        /// <summary>
        /// Proves a pragma-suppressed violation is still returned, marked as suppressed.
        /// </summary>
        [Fact]
        public void PragmaSuppressed_ReturnedWithWasSuppressed()
        {
            string source = @"
using AnointedAutomation.Ownership;

sealed class Foo { }

class Test
{
    void M()
    {
        Owner<Foo> a = Owner<Foo>.Create(() => new Foo(), _ => { });
        Owner<Foo> b = a.Move();
#pragma warning disable AA1001
        Foo x = a.Value;
#pragma warning restore AA1001
        System.Console.WriteLine(x);
    }
}
";

            CSharpCompilation compilation = CreateCompilation(source);

            ImmutableArray<OwnershipValidationError> errors = OwnershipValidation.Validate(compilation, CancellationToken.None);

            Assert.Contains(errors, e => string.Equals(e.Id, "AA1001", StringComparison.Ordinal) && e.WasSuppressed);
        }

        /// <summary>
        /// Proves required validation enables strict mode without a build property: an unannotated metadata call with
        /// an owner returns AA1007.
        /// </summary>
        [Fact]
        public void StrictRuleFiresWithoutBuildProperty()
        {
            string source = @"
using AnointedAutomation.Ownership;

sealed class Foo { }

class Test
{
    void M()
    {
        Owner<Foo> a = Owner<Foo>.Create(() => new Foo(), _ => { });
        System.GC.KeepAlive(a);
        a.Dispose();
    }
}
";

            CSharpCompilation compilation = CreateCompilation(source);

            ImmutableArray<OwnershipValidationError> errors = OwnershipValidation.Validate(compilation, CancellationToken.None);

            Assert.Contains(errors, e => string.Equals(e.Id, "AA1007", StringComparison.Ordinal));
        }

        /// <summary>
        /// Proves a SuppressMessage attribute does not hide a violation from required validation.
        /// </summary>
        [Fact]
        public void SuppressMessageAttribute_ReturnedWithWasSuppressed()
        {
            string source = @"
using AnointedAutomation.Ownership;

sealed class Foo { }

class Test
{
    [System.Diagnostics.CodeAnalysis.SuppressMessage(""AnointedAutomation.Ownership"", ""AA1001"", Justification = ""test"")]
    void M()
    {
        Owner<Foo> a = Owner<Foo>.Create(() => new Foo(), _ => { });
        Owner<Foo> b = a.Move();
        Foo x = a.Value;
        System.Console.WriteLine(x);
    }
}
";

            CSharpCompilation compilation = CreateCompilation(source);

            ImmutableArray<OwnershipValidationError> errors = OwnershipValidation.Validate(compilation, CancellationToken.None);

            Assert.Contains(errors, e => string.Equals(e.Id, "AA1001", StringComparison.Ordinal) && e.WasSuppressed);
        }

        /// <summary>
        /// Proves use after move returns AA1001 at the use expression.
        /// </summary>
        [Fact]
        public void UseAfterMove_ReturnsAA1001WithLocation()
        {
            CSharpCompilation compilation = CreateCompilation(MovedOwnerSource);

            ImmutableArray<OwnershipValidationError> errors = OwnershipValidation.Validate(compilation, CancellationToken.None);

            OwnershipValidationError? error = errors
                .Where(e => string.Equals(e.Id, "AA1001", StringComparison.Ordinal))
                .FirstOrDefault(e => e.Location.IsInSource);
            Assert.NotNull(error);
            Assert.True(error.Location.IsInSource);
            int expectedStart = MovedOwnerSource.IndexOf("a.Value", StringComparison.Ordinal);
            Assert.Equal(expectedStart, error.Location.SourceSpan.Start);
        }

        private static CSharpCompilation CreateCompilation(string source)
        {
            CSharpParseOptions parseOptions = new CSharpParseOptions(LanguageVersion.Latest);
            SyntaxTree tree = CSharpSyntaxTree.ParseText(source, parseOptions);
            return CSharpCompilation.Create(
                "ValidationTest",
                new[] { tree },
                CreateReferences(),
                new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary));
        }

        private static CSharpCompilation CreateCompilationWithEditorConfig(string source, string editorConfig)
        {
            using AdhocWorkspace workspace = new AdhocWorkspace();
            Project project = workspace
                .AddProject("ValidationTest", LanguageNames.CSharp)
                .WithParseOptions(new CSharpParseOptions(LanguageVersion.Latest))
                .WithCompilationOptions(new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary))
                .WithMetadataReferences(CreateReferences())
                .AddDocument("Test.cs", source)
                .Project;
            TextDocument config = project.AddAnalyzerConfigDocument(
                ".editorconfig", SourceText.From(editorConfig), folders: null, filePath: "/.editorconfig");
            project = config.Project;
            return (CSharpCompilation)project.GetCompilationAsync().GetAwaiter().GetResult()!;
        }

        private static List<MetadataReference> CreateReferences()
        {
            List<MetadataReference> references = new List<MetadataReference>();
            string trusted = (string)(AppContext.GetData("TRUSTED_PLATFORM_ASSEMBLIES")
                ?? throw new InvalidOperationException("No trusted platform assemblies are available."));
            foreach (string path in trusted.Split(Path.PathSeparator))
            {
                references.Add(MetadataReference.CreateFromFile(path));
            }

            references.Add(MetadataReference.CreateFromFile(typeof(Owner<>).Assembly.Location));
            return references;
        }
    }
}
