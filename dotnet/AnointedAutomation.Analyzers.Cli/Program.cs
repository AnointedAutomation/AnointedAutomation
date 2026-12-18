// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;

namespace AnointedAutomation.Analyzers.Cli
{
    /// <summary>
    /// The process entry point of <c>anointed-analyze</c>.
    /// </summary>
    internal static class Program
    {
        /// <summary>
        /// Runs the command and returns its exit code.
        /// </summary>
        /// <param name="args">The command-line arguments.</param>
        /// <returns>The exit code: 0, 1, 2 or 3.</returns>
        private static int Main(string[] args)
        {
            return AnalyzerCli.Run(args, Console.Out, Console.Error);
        }
    }
}
