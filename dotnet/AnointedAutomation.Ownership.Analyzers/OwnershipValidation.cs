// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Globalization;
using System.Linq;
using System.Threading;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.Diagnostics;
using Microsoft.CodeAnalysis.Text;

namespace AnointedAutomation.Ownership.Analyzers
{
    /// <summary>
    /// Required ownership validation for build tools: runs every ownership rule over a compilation as errors,
    /// ignoring IDE settings, editorconfig severities and suppressions.
    /// </summary>
    public static class OwnershipValidation
    {
        /// <summary>
        /// Runs every ownership rule over the compilation as required errors. A suppressed diagnostic is returned
        /// with <see cref="OwnershipValidationError.WasSuppressed"/> true, and an analyzer exception becomes an
        /// AA1000 error at the start of the first syntax tree.
        /// </summary>
        /// <param name="compilation">The compilation to validate.</param>
        /// <param name="cancellationToken">A token that cancels the analysis.</param>
        /// <returns>Every error found, including suppressed diagnostics and analyzer failures.</returns>
        public static ImmutableArray<OwnershipValidationError> Validate(CSharpCompilation compilation, CancellationToken cancellationToken)
        {
            if (compilation == null)
            {
                throw new ArgumentNullException(nameof(compilation));
            }

            ImmutableDictionary<string, ReportDiagnostic>.Builder specificOptions =
                compilation.Options.SpecificDiagnosticOptions.ToBuilder();
            for (int number = 1000; number <= 1015; number++)
            {
                string id = "AA" + number.ToString("D4", CultureInfo.InvariantCulture);
                specificOptions[id] = ReportDiagnostic.Error;
            }

            CSharpCompilationOptions options =
                compilation.Options
                    .WithSpecificDiagnosticOptions(specificOptions.ToImmutable())
                    .WithWarningLevel(Math.Max(1, compilation.Options.WarningLevel));
            CSharpCompilation strictCompilation = compilation.WithOptions(options);
            List<Exception> exceptions = new List<Exception>();
            AnalyzerOptions analyzerOptions = new AnalyzerOptions(
                ImmutableArray<AdditionalText>.Empty,
                new StrictGlobalOptionsProvider());
            CompilationWithAnalyzersOptions withAnalyzersOptions = new CompilationWithAnalyzersOptions(
                analyzerOptions,
                (exception, analyzer, diagnostic) => exceptions.Add(exception),
                concurrentAnalysis: false,
                logAnalyzerExecutionTime: false,
                reportSuppressedDiagnostics: true);
            ImmutableArray<DiagnosticAnalyzer> analyzers = ImmutableArray.Create<DiagnosticAnalyzer>(new OwnershipAnalyzer(true));
            ImmutableArray<Diagnostic> diagnostics = strictCompilation
                .WithAnalyzers(analyzers, withAnalyzersOptions)
                .GetAnalyzerDiagnosticsAsync(cancellationToken)
                .GetAwaiter()
                .GetResult();

            ImmutableArray<OwnershipValidationError>.Builder errors =
                ImmutableArray.CreateBuilder<OwnershipValidationError>();
            foreach (Diagnostic diagnostic in diagnostics)
            {
                errors.Add(new OwnershipValidationError(
                    diagnostic.Id,
                    diagnostic.GetMessage(CultureInfo.InvariantCulture),
                    diagnostic.Location,
                    diagnostic.IsSuppressed));
            }

            SyntaxTree? firstTree = compilation.SyntaxTrees.FirstOrDefault();
            Location failureLocation = firstTree == null
                ? Location.None
                : Location.Create(firstTree, new TextSpan(0, 0));

            foreach (Exception exception in exceptions)
            {
                errors.Add(new OwnershipValidationError(
                    OwnershipDiagnosticIds.InvalidConfiguration,
                    "ownership analysis failed: " + exception.GetType().Name + ": " + exception.Message,
                    failureLocation,
                    false));
            }

            return errors.ToImmutable();
        }
    }
}
