// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using Microsoft.CodeAnalysis;

namespace AnointedAutomation.Analyzers.Cli
{
    /// <summary>
    /// The settings one analysis run uses: what to exclude, where the relative paths start, the lowest severity to keep
    /// and how long one project may take before it is logged and skipped.
    /// </summary>
    internal sealed class AnalysisOptions
    {
        /// <summary>
        /// Initializes a new instance of the <see cref="AnalysisOptions"/> class.
        /// </summary>
        /// <param name="excludes">The exclude globs.</param>
        /// <param name="root">The repository root the relative paths are counted from.</param>
        /// <param name="minimumSeverity">The lowest severity to keep.</param>
        /// <param name="projectTimeout">How long one project may take to analyze.</param>
        public AnalysisOptions(
            IReadOnlyList<GlobPattern> excludes,
            string root,
            DiagnosticSeverity minimumSeverity,
            TimeSpan projectTimeout)
        {
            Excludes = excludes;
            Root = root;
            this.minimumSeverity = minimumSeverity;
            this.projectTimeout = projectTimeout;
        }

        /// <summary>
        /// Gets the exclude globs.
        /// </summary>
        public IReadOnlyList<GlobPattern> Excludes { get; }

        /// <summary>
        /// Gets the lowest severity to keep.
        /// </summary>
        public DiagnosticSeverity minimumSeverity { get; }

        /// <summary>
        /// Gets how long one project may take to analyze.
        /// </summary>
        public TimeSpan projectTimeout { get; }

        /// <summary>
        /// Gets the repository root the relative paths are counted from.
        /// </summary>
        public string Root { get; }
    }
}
