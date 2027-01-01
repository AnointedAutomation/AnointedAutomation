// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Threading;
using System.Threading.Tasks;
using AnointedAutomation.Logging;
using static AnointedAutomation.Utility.CommandLine.ExitCodes;

namespace AnointedAutomation.DocFill.Cli
{
    /// <summary>
    /// The process entry point of <c>anointed-docfill</c>.
    /// </summary>
    internal static class Program
    {
        /// <summary>
        /// Runs the command, linking Ctrl+C to the cancellation token, and returns its exit code.
        /// </summary>
        /// <param name="args">The command-line arguments.</param>
        /// <returns>The exit code: 0 to 4, see the README.</returns>
        public static async Task<int> Main(string[] args)
        {
            using (CancellationTokenSource cancellation = new CancellationTokenSource())
            {
                ConsoleCancelEventHandler handler = (sender, eventArgs) =>
                {
                    eventArgs.Cancel = true;
                    cancellation.Cancel();
                };
                Console.CancelKeyPress += handler;
                try
                {
                    return await DocFillCli.Run(args, Console.Out, Console.In, cancellation.Token).ConfigureAwait(false);
                }
                catch (OperationCanceledException ex)
                {
                    LogMessage.Warning("anointed-docfill: the run was cancelled.", ex);
                    await Console.Error.WriteLineAsync("Cancelled.").ConfigureAwait(false);
                    return UsageError;
                }
                finally
                {
                    Console.CancelKeyPress -= handler;
                }
            }
        }
    }
}
