// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

#pragma warning disable RS1035, RS1036, RS1038, RS1041

using System.Collections.Immutable;
using System.IO;
using System.Text;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Diagnostics;
using Microsoft.CodeAnalysis.FlowAnalysis;
using Microsoft.CodeAnalysis.Operations;

namespace AnointedAutomation.Ownership.Analyzers.Tests
{
    [DiagnosticAnalyzer(LanguageNames.CSharp)]
    public sealed class DumpCfgAnalyzer : DiagnosticAnalyzer
    {
        public override ImmutableArray<DiagnosticDescriptor> SupportedDiagnostics => ImmutableArray<DiagnosticDescriptor>.Empty;

        public override void Initialize(AnalysisContext context)
        {
            context.ConfigureGeneratedCodeAnalysis(GeneratedCodeAnalysisFlags.None);
            context.EnableConcurrentExecution();
            context.RegisterOperationBlockAction(blockContext =>
            {
                ControlFlowGraph cfg = blockContext.GetControlFlowGraph(blockContext.OperationBlocks[0]);
                var builder = new StringBuilder();
                foreach (BasicBlock block in cfg.Blocks)
                {
                    builder.Append("BLOCK ").Append(block.Ordinal).Append(" fall=").Append(block.FallThroughSuccessor?.Destination?.Ordinal.ToString() ?? "-")
                        .Append(" cond=").Append(block.ConditionalSuccessor?.Destination?.Ordinal.ToString() ?? "-").AppendLine();
                    foreach (IOperation operation in block.Operations)
                    {
                        builder.Append("  ").AppendLine(operation.Kind + " : " + operation.GetType().Name + " => " + operation);
                    }
                }
                File.WriteAllText("/tmp/cfg.txt", builder.ToString());
            });
        }
    }
}
