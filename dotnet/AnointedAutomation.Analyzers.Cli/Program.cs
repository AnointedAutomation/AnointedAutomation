// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Threading;
using System.Threading.Tasks;
using AnointedAutomation.Logging;
using static AnointedAutomation.Utility.CommandLine.ExitCodes;

namespace AnointedAutomation.Analyzers.Cli
{
    /// <summary>
    /// The process entry point of <c>anointed-analyze</c>.
    /// </summary>
    internal static class Program
    {
        /// <summary>
        /// Runs the command, linking Ctrl+C to the cancellation token, and returns its exit code.
        /// </summary>
        /// <param name="args">The command-line arguments.</param>
        /// <returns>The exit code: 0, 1, 2 or 3.</returns>
        private static async Task<int> Main(string[] args)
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
                    return await AnalyzerCli.RunAsync(args, Console.Out, Console.Error, cancellation.Token)
                        .ConfigureAwait(false);
                }
                catch (OperationCanceledException ex)
                {
                    LogMessage.Warning("anointed-analyze: the run was cancelled.", ex);
                    await Console.Error.WriteLineAsync("Cancelled.").ConfigureAwait(false);
                    return Failed;
                }
                finally
                {
                    Console.CancelKeyPress -= handler;
                }
            }
        }
    }
}
