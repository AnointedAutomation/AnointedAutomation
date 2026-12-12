// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.IO;

namespace AnointedAutomation.AdGrantsCompliance.Cli
{
    /// <summary>
    /// The entry point of the <c>anointed-adgrants</c> dotnet tool. It turns an export that cannot be read, or one that
    /// is malformed, into the documented exit code 2 and a log line on standard error, so the tool never ends in a stack
    /// trace.
    /// </summary>
    internal static class Program
    {
        private static int Main(string[] args)
        {
            return Run(args, Console.Out, Console.Error);
        }

        /// <summary>Runs the command and reports a failed read or a malformed export as exit code 2.</summary>
        /// <param name="args">The command line, without the program name. Not null.</param>
        /// <param name="output">Where the report goes. Not null.</param>
        /// <param name="error">Where an argument error goes. Not null.</param>
        /// <returns>0 on pass, 1 on gate failure, 2 on invalid arguments or an unreadable export.</returns>
        internal static int Run(string[] args, TextWriter output, TextWriter error)
        {
            try
            {
                return AdGrantsCli.Run(args, output, error);
            }
            catch (AdGrantsFormatException exception)
            {
                Console.Error.WriteLine(exception.ToString());
                return 2;
            }
            catch (InvalidOperationException exception)
            {
                Console.Error.WriteLine(exception.ToString());
                return 2;
            }
            catch (IOException exception)
            {
                Console.Error.WriteLine(exception.ToString());
                return 2;
            }
            catch (UnauthorizedAccessException exception)
            {
                Console.Error.WriteLine(exception.ToString());
                return 2;
            }
        }
    }
}
