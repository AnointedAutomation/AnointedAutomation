// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Threading;
using System.Threading.Tasks;
using AnointedAutomation.Analyzers.Cli;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Diagnostics;
using Xunit;

namespace AnointedAutomation.Analyzers.Cli.Tests
{
    /// <summary>
    /// Covers cancellation and the per-project timeout: a cancelled run stops, and a project that times out is logged
    /// and skipped while the other projects still run.
    /// </summary>
    public class CancellationTests
    {
        /// <summary>
        /// Proves a cancelled token stops the run with an OperationCanceledException instead of reporting no findings.
        /// </summary>
        [Fact]
        public async Task CancelledToken_StopsTheRun()
        {
            using (TestProject project = new TestProject())
            using (CancellationTokenSource source = new CancellationTokenSource())
            {
                project.AddFile("Sample.cs", SampleSources.TwoBreaks);
                FakeProjectLoader loader = new FakeProjectLoader().Add(project.Load("Fixture"));
                await source.CancelAsync();

                await Assert.ThrowsAnyAsync<OperationCanceledException>(
                    () => Runner.RunAsync(loader, source.Token, project.Solution));
            }
        }

        /// <summary>
        /// Proves the MSBuild loader honors a cancelled token before it registers MSBuild or touches the path.
        /// </summary>
        [Fact]
        public async Task Loader_CancelledToken_StopsTheLoad()
        {
            MsBuildProjectLoader loader = new MsBuildProjectLoader();
            using (CancellationTokenSource source = new CancellationTokenSource())
            {
                await source.CancelAsync();

                await Assert.ThrowsAnyAsync<OperationCanceledException>(
                    () => loader.LoadAsync("missing.sln", source.Token));
            }
        }

        /// <summary>
        /// Proves a project that hangs until its timeout is logged and skipped, and the next project still reports its
        /// finding. The budget is generous so a loaded test host cannot also time out the fast project; the slow
        /// project blocks well beyond it.
        /// </summary>
        [Fact]
        public async Task SlowProject_TimesOutAndIsSkipped()
        {
            using (TestProject slowProject = new TestProject())
            using (TestProject fastProject = new TestProject())
            {
                slowProject.AddFile("Sample.cs", SampleSources.TwoBreaks);
                fastProject.AddFile("Sample.cs", SampleSources.TwoBreaks);
                List<LoadedProject> projects = new List<LoadedProject>
                {
                    slowProject.Load("Slow"),
                    fastProject.Load("Fixture")
                };
                List<string> failures = new List<string>();
                AnalysisOptions options = new AnalysisOptions(
                    Array.Empty<GlobPattern>(),
                    fastProject.Root,
                    DiagnosticSeverity.Warning,
                    TimeSpan.FromSeconds(5));

                List<Finding> findings = await AnalysisEngine.RunAsync(
                    projects,
                    ImmutableArray.Create<DiagnosticAnalyzer>(new SlowAnalyzer()),
                    options,
                    failures,
                    CancellationToken.None);

                Assert.Single(findings);
                Assert.Single(failures);
                Assert.Contains("Slow", failures[0]);
                Assert.Contains("timed out", failures[0]);
            }
        }

        /// <summary>
        /// A test analyzer that waits for its cancellation token on a project named Slow and reports one diagnostic
        /// for every other project.
        /// </summary>
#pragma warning disable RS1036, RS1038, RS1041, RS2008
        [DiagnosticAnalyzer(LanguageNames.CSharp)]
        private sealed class SlowAnalyzer : DiagnosticAnalyzer
        {
            private static readonly DiagnosticDescriptor Rule = new DiagnosticDescriptor(
                "AA9999",
                "Slow test rule",
                "Slow test rule",
                "Test",
                DiagnosticSeverity.Warning,
                isEnabledByDefault: true,
                customTags: WellKnownDiagnosticTags.CompilationEnd);

            /// <summary>
            /// Gets the diagnostic the analyzer reports.
            /// </summary>
            public override ImmutableArray<DiagnosticDescriptor> SupportedDiagnostics => ImmutableArray.Create(Rule);

            /// <summary>
            /// Registers the compilation action.
            /// </summary>
            /// <param name="context">The analysis context.</param>
            public override void Initialize(AnalysisContext context)
            {
                context.ConfigureGeneratedCodeAnalysis(GeneratedCodeAnalysisFlags.None);
                context.EnableConcurrentExecution();
                context.RegisterCompilationAction(compilationContext =>
                {
                    if (string.Equals(compilationContext.Compilation.AssemblyName, "Slow", StringComparison.Ordinal))
                    {
                        compilationContext.CancellationToken.WaitHandle.WaitOne();
                        compilationContext.CancellationToken.ThrowIfCancellationRequested();
                    }

                    compilationContext.ReportDiagnostic(Diagnostic.Create(Rule, Location.None));
                });
            }
        }
#pragma warning restore RS1036, RS1038, RS1041, RS2008
    }
}
