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
    /// The exit code and the two output streams of one run.
    /// </summary>
    internal sealed class RunResult
    {
        /// <summary>
        /// Initializes a new instance of the <see cref="RunResult"/> class.
        /// </summary>
        /// <param name="exitCode">The exit code.</param>
        /// <param name="output">The standard output.</param>
        /// <param name="error">The standard error.</param>
        public RunResult(int exitCode, string output, string error)
        {
            ExitCode = exitCode;
            Output = output;
            Error = error;
        }

        /// <summary>
        /// Gets the standard error.
        /// </summary>
        public string Error { get; }

        /// <summary>
        /// Gets the exit code.
        /// </summary>
        public int ExitCode { get; }

        /// <summary>
        /// Gets the standard output.
        /// </summary>
        public string Output { get; }
    }
}
