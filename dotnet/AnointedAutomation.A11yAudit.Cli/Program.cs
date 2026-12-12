// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;

namespace AnointedAutomation.A11yAudit.Cli
{
    /// <summary>
    /// The entry point of the <c>anointed-a11y-audit</c> dotnet tool. This issue (#849) creates the project and the
    /// command so the solution and the publish lists carry it; #856 owns the argument parsing, the crawl and the report.
    /// Until then every call says so on stderr and exits with the invalid-arguments code, so CI never reads a stub as a
    /// passing audit.
    /// </summary>
    internal static class Program
    {
        /// <summary>The exit code for bad arguments, which the stub always uses.</summary>
        internal const int ExitInvalidArguments = 2;

        /// <summary>The message the stub prints.</summary>
        internal const string NotImplementedMessage = "anointed-a11y-audit: not implemented yet (see #856)";

        /// <summary>Runs the tool.</summary>
        /// <param name="args">The command-line arguments; the stub does not read them.</param>
        /// <returns>The process exit code, always 2.</returns>
        internal static int Main(string[] args)
        {
            Console.Error.WriteLine(NotImplementedMessage);
            return ExitInvalidArguments;
        }
    }
}
