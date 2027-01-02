// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.Operations;
using Xunit;
using static AnointedAutomation.Ownership.Analyzers.Tests.OwnershipAnalyzerTest;

namespace AnointedAutomation.Ownership.Analyzers.Tests
{
    public class DebugUsingTests
    {
#pragma warning disable CA1506, CA1031, S6966, RS1035

        [Fact]
        public async Task DumpCfg()
        {
            string source = @"
using AnointedAutomation.Ownership;

class Test
{
    void M()
    {
        using var a = Owner<object>.Create(() => new object(), _ => { });
        _ = a.Value;
    }

    void N()
    {
        using (var a = Owner<object>.Create(() => new object(), _ => { }))
        {
            _ = a.Value;
        }
    }
}
";
            await VerifyAnalyzerAsync<DumpCfgAnalyzer>(source);
        }

        [Fact]
        public async Task DumpFailingDiagnostics()
        {
            string source = @"
using AnointedAutomation.Ownership;

class Test
{
    void M()
    {
        using var a = Owner<object>.Create(() => new object(), _ => { });
        a.Dispose();
        _ = a.Value;
    }
}
";
            try
            {
                await VerifyAnalyzerAsync<OwnershipAnalyzer>(source);
                File.WriteAllText("/tmp/diag.txt", "NO DIAGNOSTICS");
            }
            catch (Exception ex)
            {
                File.WriteAllText("/tmp/diag.txt", ex.ToString());
            }
        }

        [Fact]
        public void DumpUsingOperations()
        {
            string source = @"
using AnointedAutomation.Ownership;

class Test
{
    void M()
    {
        using var a = Owner<object>.Create(() => new object(), _ => { });
        _ = a.Value;
    }

    void N()
    {
        using (var a = Owner<object>.Create(() => new object(), _ => { }))
        {
            _ = a.Value;
        }
    }
}
";
            var syntax = CSharpSyntaxTree.ParseText(source);
            var references = new[] { MetadataReference.CreateFromFile(typeof(object).Assembly.Location), MetadataReference.CreateFromFile(typeof(AnointedAutomation.Ownership.Owner<>).Assembly.Location) };
            var compilation = CSharpCompilation.Create("t", new[] { syntax }, references, new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary));
            var model = compilation.GetSemanticModel(syntax);
            var root = syntax.GetRoot();
            var builder = new StringBuilder();
            foreach (var method in root.DescendantNodes().OfType<Microsoft.CodeAnalysis.CSharp.Syntax.MethodDeclarationSyntax>())
            {
                builder.Append("METHOD ").AppendLine(method.Identifier.ToString());
                var operation = model.GetOperation(method);
                DumpOperation(operation, 0, builder);
            }
            File.WriteAllText("/tmp/dump.txt", builder.ToString());
            Assert.True(builder.Length > 0);
        }

        private static void DumpOperation(IOperation? operation, int depth, StringBuilder builder)
        {
            if (operation is null)
            {
                return;
            }

            builder.Append(new string(' ', depth * 2)).AppendLine(operation.Kind + " : " + operation.GetType().Name + " => " + operation);
            foreach (var child in operation.ChildOperations)
            {
                DumpOperation(child, depth + 1, builder);
            }
        }
    }
}