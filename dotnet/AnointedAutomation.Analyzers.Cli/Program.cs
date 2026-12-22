// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Threading;
using System.Threading.Tasks;

namespace AnointedAutomation.Analyzers.Cli
{
    /// <summary>
    /// The entry point of the <c>anointed-analyze</c> dotnet tool.
    /// </summary>
    public static class Program
    {
        /// <summary>
        /// Runs the tool and returns its exit code.
        /// </summary>
        /// <param name="args">The command line: a solution or project path and its options.</param>
        /// <returns>0 on success (no findings), 1 on findings, 2 on a usage error, 3 on a loading failure.</returns>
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
                    return await AnalyzeCli.RunAsync(args, Console.Out, Console.Error, cancellation.Token);
                }
                finally
                {
                    Console.CancelKeyPress -= handler;
                }
            }
        }
    }
}
