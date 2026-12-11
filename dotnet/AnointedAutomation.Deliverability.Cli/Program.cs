// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.IO;

namespace AnointedAutomation.Deliverability.Cli
{
    /// <summary>
    /// The <c>anointed-deliverability</c> entry point. This release carries the command shape only: <c>--help</c>
    /// prints the usage and returns 0, and every other invocation prints the usage to standard error and returns 2.
    /// The checks, the JSON report and <c>--fail-under</c> land with #844.
    /// </summary>
    public static class Program
    {
        /// <summary>Runs the tool.</summary>
        /// <param name="args">The command line arguments.</param>
        /// <returns>0 for help, 2 for no arguments or any other argument in this release.</returns>
        /// <exception cref="ArgumentNullException"><paramref name="args"/> is null.</exception>
        public static int Main(string[] args)
        {
            if (args == null)
            {
                throw new ArgumentNullException(nameof(args));
            }

            if (args.Length == 1
                && (string.Equals(args[0], "--help", StringComparison.Ordinal)
                    || string.Equals(args[0], "-h", StringComparison.Ordinal)))
            {
                WriteUsage(Console.Out);
                return 0;
            }

            Console.Error.WriteLine("The deliverability checks are not in this release; it ships the finding and report model and the DNS resolver contract only.");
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
            writer.WriteLine();
            writer.WriteLine("Exit codes:");
            writer.WriteLine("  0  the audit passed (no error findings)");
            writer.WriteLine("  1  at least one error finding");
            writer.WriteLine("  2  the arguments were invalid");
            writer.WriteLine();
            writer.WriteLine("The checks are tracked by epic #835 in the AnointedAutomation repository.");
        }
    }
}
