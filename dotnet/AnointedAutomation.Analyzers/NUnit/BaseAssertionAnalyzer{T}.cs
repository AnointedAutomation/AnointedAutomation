// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

// Derived from NUnit.Analyzers 4.16.0, src/nunit.analyzers/BaseAssertionAnalyzer{T}.cs, Copyright (c) NUnit, licensed under MIT. Modified by Anointed Automation: adapted to repository style.

using System;
using System.Linq;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Diagnostics;
using Microsoft.CodeAnalysis.Operations;
using AnointedAutomation.Analyzers.NUnit.Constants;
using AnointedAutomation.Analyzers.NUnit.Extensions;

namespace AnointedAutomation.Analyzers.NUnit
{
    /// <summary>
    /// Base class for NUnit assertion analyzers that detect the assert or assume invocation being analyzed.
    /// </summary>
    /// <typeparam name="T">The type of additional analyzer information gathered at compilation start.</typeparam>
    public abstract class BaseAssertionAnalyzer<T> : DiagnosticAnalyzer
        where T : notnull
    {
        /// <summary>
        /// Registers the compilation start action that locates the NUnit assembly and initializes analysis.
        /// </summary>
        /// <param name="context">The analysis context.</param>
        public override void Initialize(AnalysisContext context)
        {
            context.ConfigureGeneratedCodeAnalysis(GeneratedCodeAnalysisFlags.None);
            context.EnableConcurrentExecution();
            context.RegisterCompilationStartAction(this.AnalyzeCompilationStart);
        }

        /// <summary>
        /// Analyzes one assert invocation. Derived classes must override this or the version overload.
        /// </summary>
        /// <param name="context">The operation analysis context.</param>
        /// <param name="assertOperation">The assert invocation operation.</param>
        /// <exception cref="NotImplementedException">The derived analyzer does not override an overload.</exception>
        protected virtual void AnalyzeAssertInvocation(OperationAnalysisContext context, IInvocationOperation assertOperation)
        {
            throw new NotImplementedException($"You must override one of the {nameof(AnalyzeAssertInvocation)} overloads.");
        }

        /// <summary>
        /// Analyzes one assert invocation for the detected NUnit version.
        /// </summary>
        /// <param name="nunitVersion">The detected NUnit version.</param>
        /// <param name="context">The operation analysis context.</param>
        /// <param name="assertOperation">The assert invocation operation.</param>
        protected virtual void AnalyzeAssertInvocation(Version nunitVersion, OperationAnalysisContext context, IInvocationOperation assertOperation)
        {
            this.AnalyzeAssertInvocation(context, assertOperation);
        }

        /// <summary>
        /// Analyzes one assert invocation with additional analyzer information.
        /// </summary>
        /// <param name="nunitVersion">The detected NUnit version.</param>
        /// <param name="info">The additional analyzer information.</param>
        /// <param name="context">The operation analysis context.</param>
        /// <param name="assertOperation">The assert invocation operation.</param>
        protected virtual void AnalyzeAssertInvocation(Version nunitVersion, T? info, OperationAnalysisContext context, IInvocationOperation assertOperation)
        {
            this.AnalyzeAssertInvocation(nunitVersion, context, assertOperation);
        }

        /// <summary>
        /// Decides whether the invocation is an assert or, when requested, a classic assert.
        /// </summary>
        /// <param name="hasClassicAssert">Whether classic assert methods are part of the NUnit version.</param>
        /// <param name="invocationOperation">The invocation to inspect.</param>
        /// <returns>True when the invocation is an assert.</returns>
        protected virtual bool IsAssert(bool hasClassicAssert, IInvocationOperation invocationOperation)
        {
            INamedTypeSymbol containingType = invocationOperation.TargetMethod.ContainingType;
            return containingType.IsAssert() || (hasClassicAssert && containingType.IsClassicAssert());
        }

        /// <summary>
        /// Gets additional analyzer information for the compilation. The default implementation returns null.
        /// </summary>
        /// <param name="compilation">The compilation being analyzed.</param>
        /// <returns>The additional information, or null when the analyzer has none.</returns>
        protected virtual T? GetAdditionalInfoAtCompilationStart(Compilation compilation) => default;

        private void AnalyzeInvocation(Version nunitVersion, T? info, OperationAnalysisContext context)
        {
            if (context.Operation is not IInvocationOperation invocationOperation)
            {
                return;
            }

            if (!this.IsAssert(nunitVersion.Major >= 4, invocationOperation))
            {
                return;
            }

            context.CancellationToken.ThrowIfCancellationRequested();

            this.AnalyzeAssertInvocation(nunitVersion, info, context, invocationOperation);
        }

        private void AnalyzeCompilationStart(CompilationStartAnalysisContext context)
        {
            IAssemblySymbol? nunitAssembly = GetNUnitAssembly(context.Compilation);
            if (nunitAssembly == null)
            {
                return;
            }

            Version? fileVersion = GetAssemblyFileVersion(context.Compilation, nunitAssembly);
            Version nunitVersion;
            if (fileVersion != null)
            {
                nunitVersion = fileVersion;
            }
            else
            {
                nunitVersion = nunitAssembly.Identity.Version;
            }

            T? info = this.GetAdditionalInfoAtCompilationStart(context.Compilation);

            context.RegisterOperationAction(context => this.AnalyzeInvocation(nunitVersion, info, context), OperationKind.Invocation);
        }

        private static Version? GetAssemblyFileVersion(Compilation compilation, IAssemblySymbol assembly)
        {
            INamedTypeSymbol? fileVersionAttributeType = compilation.GetTypeByMetadataName(
                "System.Reflection.AssemblyFileVersionAttribute");

            if (fileVersionAttributeType == null)
            {
                return null;
            }

            AttributeData? fileVersionAttribute = assembly
                .GetAttributes()
                .FirstOrDefault(attribute =>
                    SymbolEqualityComparer.Default.Equals(attribute.AttributeClass, fileVersionAttributeType));

            if (fileVersionAttribute == null ||
                fileVersionAttribute.ConstructorArguments.Length != 1 ||
                fileVersionAttribute.ConstructorArguments[0].Value is not string versionText)
            {
                return null;
            }

            return Version.TryParse(versionText, out Version? version)
                ? version
                : null;
        }

        private static IAssemblySymbol? GetNUnitAssembly(Compilation compilation)
        {
            return compilation.References
                .Select(compilation.GetAssemblyOrModuleSymbol)
                .OfType<IAssemblySymbol>()
                .FirstOrDefault(assembly =>
                    assembly.Name.Equals(NUnitFrameworkConstants.NUnitFrameworkAssemblyName, StringComparison.OrdinalIgnoreCase));
        }
    }
}
