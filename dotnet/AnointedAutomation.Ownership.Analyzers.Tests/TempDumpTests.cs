// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

#pragma warning disable CA1506, S104, S1481, S6966, S2699, CS8602
using System;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.FlowAnalysis;
using Xunit;

namespace AnointedAutomation.Ownership.Analyzers.Tests
{
    public class TempDumpTests
    {
        [Fact]
        public async Task Dump()
        {
            string source = @"
using AnointedAutomation.Ownership;
class Test
{
    void UsingDecl()
    {
        using var a = Owner<object>.Create(() => new object(), _ => { });
        _ = a.Value;
    }

    void UsingStmt()
    {
        using (Owner<object> a = Owner<object>.Create(() => new object(), _ => { }))
        {
            _ = a.Value;
        }
    }

    void UsingExisting()
    {
        Owner<object> a = Owner<object>.Create(() => new object(), _ => { });
        using (a) { }
        _ = a.Value;
    }

    void DisposeInUsing()
    {
        using Owner<object> a = Owner<object>.Create(() => new object(), _ => { });
        a.Dispose();
    }

    void TryFinally(bool c)
    {
        G();
        Owner<object> a = Owner<object>.Create(() => new object(), _ => { });
        try { if (c) { G(); } a.Dispose(); } finally { G(); }
    }

    void TryCatch()
    {
        G();
        Owner<object> a = Owner<object>.Create(() => new object(), _ => { });
        try { G(); a.Dispose(); } catch { }
    }

    void Conditional(bool c)
    {
        Owner<object> a = Owner<object>.Create(() => new object(), _ => { });
        a?.Dispose();
    }

    void TernaryLeak(bool c)
    {
        Owner<object> a = c ? Owner<object>.Create(() => new object(), _ => { }) : Owner<object>.Create(() => new object(), _ => { });
    }

    void G() { }
}
";
            var syntax = CSharpSyntaxTree.ParseText(source);
            var references = new[] { MetadataReference.CreateFromFile(typeof(object).Assembly.Location), MetadataReference.CreateFromFile(typeof(AnointedAutomation.Ownership.Owner<>).Assembly.Location) };
            var compilation = CSharpCompilation.Create("t", new[] { syntax }, references, new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary));
            var model = compilation.GetSemanticModel(syntax);
            var builder = new StringBuilder();
            foreach (var method in syntax.GetRoot().DescendantNodes().OfType<Microsoft.CodeAnalysis.CSharp.Syntax.MethodDeclarationSyntax>())
            {
                var cfg = ControlFlowGraph.Create(method, model);
                builder.AppendLine("=== " + method.Identifier);
                foreach (var block in cfg.Blocks)
                {
                    builder.AppendLine("BLOCK " + block.Ordinal + " region=" + block.EnclosingRegion.Kind + " fall=" + Fmt(block.FallThroughSuccessor) + " cond=" + Fmt(block.ConditionalSuccessor));
                    foreach (var op in block.Operations)
                    {
                        builder.AppendLine("  OP " + op.Kind + " TYPE=" + op.GetType().Name + " :: " + op.Syntax.ToString().Replace("\n", " ")); foreach (var ch in op.ChildOperations) builder.AppendLine("    CHILD " + ch.Kind + " TYPE=" + ch.GetType().Name + " :: " + ch.Syntax.ToString().Replace("\n", " "));
                    }
                    if (block.BranchValue != null) { builder.AppendLine("  BRANCHVAL " + block.BranchValue.Kind + " TYPE=" + block.BranchValue.GetType().Name + " :: " + block.BranchValue.Syntax.ToString()); if (block.BranchValue is Microsoft.CodeAnalysis.FlowAnalysis.IIsNullOperation n) builder.AppendLine("    NULL operand=" + n.Operand.Kind + " TYPE=" + n.Operand.GetType().Name + " :: " + n.Operand.Syntax.ToString()); }
                }
            }
            File.WriteAllText("/tmp/cfg.txt", builder.ToString());
            Assert.True(builder.Length > 0);
            await Task.CompletedTask;
        }

        private static string Fmt(ControlFlowBranch? b)
        {
            if (b == null) return "-";
            return "dest=" + (b.Destination?.Ordinal.ToString() ?? "-") + " sem=" + b.Semantics + " finally=[" + string.Join(",", b.FinallyRegions.Select(r => r.Kind + ":" + r.FirstBlockOrdinal + "-" + r.LastBlockOrdinal)) + "]";
        }
    }
}
