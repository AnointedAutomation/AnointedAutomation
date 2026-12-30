// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

#pragma warning disable AA0011, AA0012, AA0014

using System;

namespace AnointedAutomation.Grounding.Cli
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
            return GroundingCli.Run(args, Console.In, Console.Out, Console.Error);
        }
    }
#pragma warning restore AA0011, AA0012, AA0014
}
