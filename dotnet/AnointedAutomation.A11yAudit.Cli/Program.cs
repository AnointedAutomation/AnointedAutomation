// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.IO;
using System.Reflection;

namespace AnointedAutomation.A11yAudit.Cli
{
    /// <summary>
    /// The entry point of the <c>anointed-a11y-audit</c> dotnet tool. This issue (#849) creates the project and the
    /// command so the solution and the publish lists carry it; #856 owns the argument parsing, the crawl and the report.
    /// Until then <c>--help</c> and <c>--version</c> answer, and every other call says the audit is not implemented on
    /// stderr and exits with the invalid-arguments code, so CI never reads a stub as a passing audit.
    /// </summary>
    internal static class Program
    {
        /// <summary>The exit code for bad arguments, which any call without a working option uses.</summary>
        internal const int ExitInvalidArguments = 2;

        /// <summary>The message a call that would audit prints.</summary>
        internal const string NotImplementedMessage = "anointed-a11y-audit: not implemented yet (see #856)";

        /// <summary>Runs the tool.</summary>
        /// <param name="args">The command-line arguments.</param>
        /// <returns>0 for help or version, 2 for any other call.</returns>
        internal static int Main(string[] args)
        {
            return Run(args, Console.Out, Console.Error);
        }

        /// <summary>Runs the tool with the writers the tests supply, so the console is never redirected.</summary>
        /// <param name="args">The command-line arguments.</param>
        /// <param name="output">Where help and the version go.</param>
        /// <param name="error">Where the not-implemented message goes.</param>
        /// <returns>0 for help or version, 2 for any other call.</returns>
        /// <exception cref="ArgumentNullException">An argument is null.</exception>
        internal static int Run(string[] args, TextWriter output, TextWriter error)
        {
            if (args == null)
            {
                throw new ArgumentNullException(nameof(args));
            }
            if (output == null)
            {
                throw new ArgumentNullException(nameof(output));
            }
            if (error == null)
            {
                throw new ArgumentNullException(nameof(error));
            }

            if (args.Length == 1 && IsOneOf(args[0], "--help", "-h"))
            {
                WriteUsage(output);
                return 0;
            }
            if (args.Length == 1 && string.Equals(args[0], "--version", StringComparison.Ordinal))
            {
                output.WriteLine(Version());
                return 0;
            }

            error.WriteLine(NotImplementedMessage);
            return ExitInvalidArguments;
        }

        private static bool IsOneOf(string value, string first, string second)
        {
            return string.Equals(value, first, StringComparison.Ordinal) || string.Equals(value, second, StringComparison.Ordinal);
        }

        private static string Version()
        {
            System.Version? version = Assembly.GetExecutingAssembly().GetName().Version;
            if (version == null)
            {
                throw new InvalidOperationException("The tool assembly carries no version, so --version cannot answer.");
            }
            return version.Major + "." + version.Minor + "." + version.Build;
        }

        private static void WriteUsage(TextWriter writer)
        {
            writer.WriteLine("Usage: anointed-a11y-audit <url> [--options]");
            writer.WriteLine();
            writer.WriteLine("Audits a site against WCAG 2.2 AA and fails the build on the result.");
            writer.WriteLine();
            writer.WriteLine("Options:");
            writer.WriteLine("  --help, -h   Show this help.");
            writer.WriteLine("  --version    Show the version.");
            writer.WriteLine();
            writer.WriteLine("Exit codes:");
            writer.WriteLine("  0  help or version");
            writer.WriteLine("  1  at least one serious or critical finding");
            writer.WriteLine("  2  the arguments were invalid, or the audit is not implemented yet");
            writer.WriteLine();
            writer.WriteLine("The accessibility audit is tracked by epic #848 in the AnointedAutomation repository.");
        }
    }
}
