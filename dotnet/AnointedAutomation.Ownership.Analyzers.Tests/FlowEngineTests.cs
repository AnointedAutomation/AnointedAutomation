// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System.Collections.Immutable;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Xunit;

namespace AnointedAutomation.Ownership.Analyzers.Tests
{
    /// <summary>
    /// Tests for the ownership flow engine and symbol resolution.
    /// </summary>
    public class FlowEngineTests
    {
        /// <summary>
        /// Proves OwnershipSymbols recognizes Owner`1 by metadata name when the Ownership assembly is referenced.
        /// </summary>
        [Fact]
        public void Resolve_KnowsOwnerType_WhenReferenced()
        {
            CSharpCompilation compilation = CSharpCompilation.Create(
                "SymbolsTest",
                new[] { CSharpSyntaxTree.ParseText("class C { }") },
                new[]
                {
                    MetadataReference.CreateFromFile(typeof(object).Assembly.Location),
                    MetadataReference.CreateFromFile(typeof(Owner<>).Assembly.Location)
                });
            OwnershipSymbols symbols = new OwnershipSymbols();

            symbols.Resolve(compilation);

            Assert.True(symbols.HasOwnerType);
            Assert.False(symbols.HasReadLeaseType);
            Assert.False(symbols.HasWriteLeaseType);
        }

        /// <summary>
        /// Proves OwnershipSymbols reports no ownership types for a compilation without the Ownership assembly.
        /// </summary>
        [Fact]
        public void Resolve_NoOwnerType_WhenNotReferenced()
        {
            CSharpCompilation compilation = CSharpCompilation.Create(
                "SymbolsTest",
                new[] { CSharpSyntaxTree.ParseText("class C { }") },
                new[] { MetadataReference.CreateFromFile(typeof(object).Assembly.Location) });
            OwnershipSymbols symbols = new OwnershipSymbols();

            symbols.Resolve(compilation);

            Assert.False(symbols.HasOwnerType);
            Assert.False(symbols.HasReadLeaseType);
            Assert.False(symbols.HasWriteLeaseType);
        }

        /// <summary>
        /// Proves StateBefore returns the facts of the resource bound to a symbol, including the Moved flag that
        /// UseAfterMoveRule reports on.
        /// </summary>
        [Fact]
        public void StateBefore_MovedBinding_ReturnsMovedFacts()
        {
            (IOperation operation, ILocalSymbol local) = ParseLocalDeclaration();
            ResourceFacts facts = new ResourceFacts { Flags = OwnerStates.Live | OwnerStates.Moved };
            OwnershipFlowResult result = new OwnershipFlowResult
            {
                Bindings = ImmutableDictionary<ISymbol, int>.Empty.Add(local, 1),
                Resources = ImmutableDictionary<int, ResourceFacts>.Empty.Add(1, facts)
            };

            ResourceFacts? state = result.StateBefore(operation);

            Assert.NotNull(state);
            Assert.True(state.Flags.HasFlag(OwnerStates.Moved));
            Assert.True(state.Owned);
        }

        /// <summary>
        /// Proves an empty flow result has no state for any operation.
        /// </summary>
        [Fact]
        public void StateBefore_NoBindings_ReturnsNull()
        {
            OwnershipFlowResult result = new OwnershipFlowResult();
            (IOperation operation, _) = ParseLocalDeclaration();

            Assert.Null(result.StateBefore(operation));
        }

        /// <summary>
        /// Proves a valid Owner pattern with a while-true/break loop compiles cleanly with no ownership diagnostic.
        /// </summary>
        [Fact]
        public async Task WhileTrueWithBreak_Terminates_NoDiagnostic()
        {
            string source = @"
using AnointedAutomation.Ownership;

sealed class Foo { }

class Test
{
    void M()
    {
        Owner<Foo> a = Owner<Foo>.Create(() => new Foo(), _ => { });
        while (true)
        {
            break;
        }
        Foo x = a.Value;
        System.Console.WriteLine(x);
    }
}
";

            await OwnershipAnalyzerTest.VerifyAnalyzerAsync(source);
        }

        private static (IOperation Operation, ILocalSymbol Local) ParseLocalDeclaration()
        {
            SyntaxTree tree = CSharpSyntaxTree.ParseText("class C { void M() { int x = 1; } }");
            CSharpCompilation compilation = CSharpCompilation.Create(
                "OperationTest",
                new[] { tree },
                new[] { MetadataReference.CreateFromFile(typeof(object).Assembly.Location) });
            SemanticModel model = compilation.GetSemanticModel(tree);
            MethodDeclarationSyntax method = tree.GetRoot().DescendantNodes().OfType<MethodDeclarationSyntax>().Single();
            BlockSyntax body = method.Body!;
            VariableDeclaratorSyntax variable = body.Statements[0].DescendantNodes().OfType<VariableDeclaratorSyntax>().Single();
            ILocalSymbol local = (ILocalSymbol)model.GetDeclaredSymbol(variable)!;

            return (model.GetOperation(body.Statements[0])!, local);
        }
    }
}
