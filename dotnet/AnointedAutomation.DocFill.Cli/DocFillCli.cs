// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net.Http;
using System.Threading;
using System.Threading.Tasks;
using AnointedAutomation.Concepts.Anthropic;
using AnointedAutomation.Concepts.Reasoning.Language;
using AnointedAutomation.Logging;
using static AnointedAutomation.Utility.CommandLine.ExitCodes;

namespace AnointedAutomation.DocFill.Cli
{
    /// <summary>
    /// The commands of <c>anointed-docfill</c>.
    /// </summary>
    public static class DocFillCli
    {
        /// <summary>The command that writes the missing tags.</summary>
        private const string FillCommand = "fill";
        /// <summary>The command that lists what is missing.</summary>
        private const string ScanCommand = "scan";
        /// <summary>What a wrong command line prints.</summary>
        private const string Usage = "Usage: anointed-docfill scan <path to .sln or .csproj>\n"
            + "       anointed-docfill fill <path> --config <file> (--dry-run|--interactive|--apply)";

        /// <summary>
        /// Runs one command.
        /// </summary>
        /// <param name="args">The command-line arguments.</param>
        /// <param name="output">Where the command writes.</param>
        /// <param name="input">Where <c>fill --interactive</c> reads its answers.</param>
        /// <param name="ct">The token that stops the run.</param>
        /// <returns>0 done, 1 findings remain, 2 bad input or a failed load, 3 cost guard, 4 some files failed.</returns>
        /// <exception cref="ArgumentNullException">An argument is null.</exception>
        /// <exception cref="OperationCanceledException"><paramref name="ct"/> was cancelled.</exception>
        public static async Task<int> Run(string[] args, TextWriter output, TextReader input, CancellationToken ct)
        {
            using (SocketsHttpHandler handler = new SocketsHttpHandler())
            {
                return await Run(
                    args,
                    output,
                    input,
                    Environment.GetEnvironmentVariable,
                    options => new AnthropicLanguageModel(handler, options),
                    ct).ConfigureAwait(false);
            }
        }

        /// <summary>
        /// Runs one command with a chosen environment and model.
        /// </summary>
        /// <param name="args">The command-line arguments.</param>
        /// <param name="output">Where the command writes.</param>
        /// <param name="input">Where answers are read from.</param>
        /// <param name="readEnvironment">Reads an environment variable.</param>
        /// <param name="createModel">Creates the model of <c>fill</c>.</param>
        /// <param name="ct">The token that stops the run.</param>
        /// <returns>The exit code.</returns>
        internal static async Task<int> Run(
            string[] args,
            TextWriter output,
            TextReader input,
            Func<string, string?> readEnvironment,
            Func<AnthropicLanguageModelOptions, IStructuredLanguageModel> createModel,
            CancellationToken ct)
        {
            ArgumentNullException.ThrowIfNull(args);
            ArgumentNullException.ThrowIfNull(output);
            ArgumentNullException.ThrowIfNull(input);

            if (IsFill(args))
            {
                return await new DocFillCommand(output, input)
                    .Run(args, readEnvironment, createModel, ct)
                    .ConfigureAwait(false);
            }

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

        /// <summary>Decides whether the arguments are a complete fill command.</summary>
        /// <param name="args">The command-line arguments.</param>
        /// <returns>True for <c>fill path --config file mode</c>.</returns>
        private static bool IsFill(string[] args)
        {
            return args.Length == 5
                && string.Equals(args[0], FillCommand, StringComparison.Ordinal)
                && string.Equals(args[2], "--config", StringComparison.Ordinal)
                && (string.Equals(args[4], DocFillCommand.ApplyMode, StringComparison.Ordinal)
                    || string.Equals(args[4], DocFillCommand.DryRunMode, StringComparison.Ordinal)
                    || string.Equals(args[4], DocFillCommand.InteractiveMode, StringComparison.Ordinal));
        }
    }
}
