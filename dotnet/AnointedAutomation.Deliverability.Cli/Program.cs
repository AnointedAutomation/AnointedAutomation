// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.IO;

namespace AnointedAutomation.Deliverability.Cli
{
    /// <summary>
    /// The <c>anointed-deliverability</c> entry point. This release carries the command shape only; the checks, the
    /// JSON report and <c>--fail-under</c> land with #844.
    /// </summary>
    internal static class Program
    {
        /// <summary>Runs the tool.</summary>
        /// <param name="args">The command line arguments.</param>
        /// <returns>0 for help or version, 2 for anything else in this release.</returns>
        private static int Main(string[] args)
        {
            if (args.Length == 1 && (string.Equals(args[0], "--help", StringComparison.Ordinal) || string.Equals(args[0], "-h", StringComparison.Ordinal)))
            {
                WriteUsage(Console.Out);
                return 0;
            }
            if (args.Length == 1 && string.Equals(args[0], "--version", StringComparison.Ordinal))
            {
                Console.Out.WriteLine("1.0.0");
                return 0;
            }

            Console.Error.WriteLine("The deliverability checks are not in this release; the package ships the finding model and the DNS resolver interface only.");
            WriteUsage(Console.Error);
            return 2;
        }

        /// <summary>Writes the usage text.</summary>
        /// <param name="writer">Where to write, standard output for help and standard error for an argument error.</param>
        private static void WriteUsage(TextWriter writer)
        {
            writer.WriteLine("Usage: anointed-deliverability <domain> [--options]");
            writer.WriteLine();
            writer.WriteLine("Checks SPF, DKIM, DMARC, List-Unsubscribe and RFC 8058 one-click headers,");
            writer.WriteLine("Gmail and Yahoo bulk-sender readiness, and a 10DLC campaign registration.");
            writer.WriteLine();
            writer.WriteLine("Options:");
            writer.WriteLine("  --help, -h   Show this help.");
            writer.WriteLine("  --version    Show the tool version.");
            writer.WriteLine();
            writer.WriteLine("The checks are tracked by epic #835 in the AnointedAutomation repository.");
        }
    }
}
