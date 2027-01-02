// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using AnointedAutomation.Analyzers.Cli;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.Diagnostics;

namespace AnointedAutomation.Analyzers.Cli.Tests
{

    /// <summary>
    /// Runs the tool with writers a test can read.
    /// </summary>
    internal static class Runner
    {
        /// <summary>
        /// Runs the tool and returns its exit code and its two streams.
        /// </summary>
        /// <param name="loader">The project loader.</param>
        /// <param name="args">The arguments.</param>
        /// <returns>The result.</returns>
        public static Task<RunResult> Run(IProjectLoader loader, params string[] args)
        {
            return RunAsync(loader, CancellationToken.None, args);
        }

        /// <summary>
        /// Runs the tool with a cancellation token and returns its exit code and its two streams.
        /// </summary>
        /// <param name="loader">The project loader.</param>
        /// <param name="cancellationToken">The token that stops the run.</param>
        /// <param name="args">The arguments.</param>
        /// <returns>The result.</returns>
        public static async Task<RunResult> RunAsync(IProjectLoader loader, CancellationToken cancellationToken, params string[] args)
        {
            StringWriter output = new StringWriter();
            StringWriter error = new StringWriter();
            int exitCode = await AnalyzerCli.RunAsync(args, output, error, loader, cancellationToken).ConfigureAwait(false);
            return new RunResult(exitCode, output.ToString(), error.ToString());
        }
    }
}
