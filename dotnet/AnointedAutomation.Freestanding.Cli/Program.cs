// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.IO;

namespace AnointedAutomation.Freestanding.Cli
{
    /// <summary>
    /// The entry point of the <c>anointed-freestanding</c> tool.
    /// </summary>
    public static class Program
    {
        /// <summary>
        /// Runs the tool and returns its exit code.
        /// </summary>
        /// <param name="args">The command line arguments.</param>
        /// <returns>0 on success, 1 on audit failure, 2 on usage error.</returns>
        public static int Main(string[] args)
        {
            return CliApp.Run(args, Console.Out, Console.Error);
        }
    }
}
