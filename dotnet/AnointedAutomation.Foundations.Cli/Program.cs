// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;

namespace AnointedAutomation.Foundations.Cli
{
    /// <summary>
    /// The tool entry point.
    /// </summary>
    public static class Program
    {
        /// <summary>Runs the grounding CLI.</summary>
        public static int Main(string[] args)
        {
            return GroundingCli.Run(args, Console.Out, Console.Error);
        }
    }
}
