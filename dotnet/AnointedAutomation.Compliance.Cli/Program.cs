// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;

namespace AnointedAutomation.Compliance.Cli
{
    /// <summary>
    /// The process entry point.
    /// </summary>
    public static class Program
    {
        /// <summary>
        /// Runs the command and returns its exit code.
        /// </summary>
        /// <param name="args">The command-line arguments.</param>
        /// <returns>The exit code.</returns>
        public static int Main(string[] args)
        {
            return ComplianceCli.Run(args, Console.Out, Console.Error);
        }
    }
}
