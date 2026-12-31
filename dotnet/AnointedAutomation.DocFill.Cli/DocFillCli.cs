// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using AnointedAutomation.Logging;
using static AnointedAutomation.Utility.CommandLine.ExitCodes;

namespace AnointedAutomation.DocFill.Cli
{
    /// <summary>
    /// The commands of <c>anointed-docfill</c>.
    /// </summary>
    public static class DocFillCli
    {
        /// <summary>The one command there is.</summary>
        private const string ScanCommand = "scan";
        /// <summary>What a wrong command line prints.</summary>
        private const string Usage = "Usage: anointed-docfill scan <path to .sln or .csproj>";

        /// <summary>
        /// Runs one command.
        /// </summary>
        /// <param name="args">The command-line arguments.</param>
        /// <param name="output">Where the command writes.</param>
        /// <param name="ct">The token that stops the run.</param>
        /// <returns>0 when nothing is missing, 1 when items exist, 2 on bad input or a failed load.</returns>
        /// <exception cref="ArgumentNullException"><paramref name="args"/> or <paramref name="output"/> is null.</exception>
        /// <exception cref="OperationCanceledException"><paramref name="ct"/> was cancelled.</exception>
        public static async Task<int> Run(string[] args, TextWriter output, CancellationToken ct)
        {
            ArgumentNullException.ThrowIfNull(args);
            ArgumentNullException.ThrowIfNull(output);

            if (args.Length != 2 || !string.Equals(args[0], ScanCommand, StringComparison.Ordinal))
            {
                LogMessage.Warning("anointed-docfill: the arguments are not a known command.");
                await output.WriteLineAsync(Usage).ConfigureAwait(false);
                return UsageError;
            }

            string path = args[1];
            IReadOnlyList<DocFileWork> files;
            try
            {
                files = await new DocScanner().Scan(path, ct).ConfigureAwait(false);
            }
            catch (Exception ex) when (!ct.IsCancellationRequested)
            {
                LogMessage.Error("anointed-docfill: the scan of '" + path + "' failed.", ex);
                await output.WriteLineAsync("Scan of '" + path + "' failed: " + ex.Message).ConfigureAwait(false);
                return UsageError;
            }

            foreach (DocWorkItem item in files.SelectMany(file => file.Items))
            {
                await output.WriteLineAsync(
                    item.FilePath + ":" + item.Line + "  " + item.DocId + "  needs: " + string.Join(",", item.NeededTags))
                    .ConfigureAwait(false);
            }

            int total = files.Sum(file => file.Items.Count);
            await output.WriteLineAsync("Total: " + total).ConfigureAwait(false);
            return total == 0 ? Passed : Failed;
        }
    }
}
