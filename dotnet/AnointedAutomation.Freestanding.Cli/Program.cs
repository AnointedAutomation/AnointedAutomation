// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.IO;
using AnointedAutomation.Freestanding;
using AnointedAutomation.Freestanding.Linking;
using AnointedAutomation.Logging;

namespace AnointedAutomation.Freestanding.Cli
{
    /// <summary>
    /// The entry point of the anointed-freestanding tool.
    /// </summary>
    public static class Program
    {
        /// <summary>
        /// Runs the tool and returns its exit code.
        /// </summary>
        /// <param name="args">The command line arguments.</param>
        /// <returns>0 on success, 1 on validation or link error, 2 on internal error.</returns>
        public static int Main(string[] args)
        {
            try
            {
                return Run(args, Console.Out, Console.Error);
            }
            catch (Exception ex)
            {
                LogMessage.Error("anointed-freestanding failed", ex);
                Console.Error.WriteLine("error " + LinkDiagnosticIds.InternalError + ": internal error: " + ex.GetType().Name + ": " + ex.Message);
                return 2;
            }
        }

        internal static int Run(string[] args, TextWriter output, TextWriter error)
        {
            if (args == null)
            {
                throw new ArgumentNullException("args");
            }

            if (args.Length < 2)
            {
                error.WriteLine("error " + LinkDiagnosticIds.InternalError + ": usage: anointed-freestanding build @response.rsp");
                return 2;
            }

            if (!string.Equals(args[0], "build", StringComparison.Ordinal))
            {
                error.WriteLine("error " + LinkDiagnosticIds.InternalError + ": unknown command: " + args[0]);
                return 2;
            }

            string rsp = args[1];
            if (rsp.StartsWith("@", StringComparison.Ordinal))
            {
                rsp = rsp.Substring(1);
            }

            FreestandingBuildRequest request = ResponseFileParser.Parse(rsp);
            LinkResult result = FreestandingPipeline.Build(request);
            for (int i = 0; i < result.Diagnostics.Length; i++)
            {
                error.WriteLine(result.Diagnostics[i].ToCanonical());
            }

            if (!result.Succeeded)
            {
                return 1;
            }

            output.WriteLine(result.ElfPath);
            output.WriteLine(result.BinPath);
            output.WriteLine(result.MapPath);
            output.WriteLine(result.SymbolsJsonPath);
            return 0;
        }
    }
}
