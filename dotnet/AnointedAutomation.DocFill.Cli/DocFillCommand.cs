// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using AnointedAutomation.Concepts.Anthropic;
using AnointedAutomation.Concepts.Reasoning.Language;
using AnointedAutomation.Logging;
using static AnointedAutomation.Utility.CommandLine.ExitCodes;

namespace AnointedAutomation.DocFill.Cli
{
    /// <summary>
    /// One run of <c>anointed-docfill fill</c>.
    /// </summary>
    internal sealed class DocFillCommand
    {
        /// <summary>The variable that holds the API key.</summary>
        private const string ApiKeyVariable = "ANTHROPIC_API_KEY";
        /// <summary>The mode that writes everything.</summary>
        public const string ApplyMode = "--apply";
        /// <summary>The exit code when more calls are planned than allowed.</summary>
        private const int CostGuard = 3;
        /// <summary>The mode that only writes a preview.</summary>
        public const string DryRunMode = "--dry-run";
        /// <summary>The mode that asks about each member.</summary>
        public const string InteractiveMode = "--interactive";
        /// <summary>The exit code when some files failed.</summary>
        private const int SomeFilesFailed = 4;

        /// <summary>How long an interactive question waits before the run quits.</summary>
        private static readonly TimeSpan AnswerTimeout = TimeSpan.FromMinutes(30);

        /// <summary>Where answers to questions come from.</summary>
        private readonly TextReader input;

        /// <summary>Where the run writes.</summary>
        private readonly TextWriter output;

        /// <summary>
        /// Initializes a new instance of the <see cref="DocFillCommand"/> class.
        /// </summary>
        /// <param name="output">Where the run writes.</param>
        /// <param name="input">Where answers to questions come from.</param>
        public DocFillCommand(TextWriter output, TextReader input)
        {
            this.output = output;
            this.input = input;
        }

        /// <summary>
        /// Runs <c>fill path --config file mode</c>.
        /// </summary>
        /// <param name="args">The command-line arguments, already checked.</param>
        /// <param name="readEnvironment">Reads an environment variable.</param>
        /// <param name="createModel">Creates the model.</param>
        /// <param name="ct">The token that stops the run.</param>
        /// <returns>The exit code.</returns>
        public async Task<int> Run(
            string[] args,
            Func<string, string?> readEnvironment,
            Func<AnthropicLanguageModelOptions, IStructuredLanguageModel> createModel,
            CancellationToken ct)
        {
            string? apiKey = readEnvironment(ApiKeyVariable);
            if (string.IsNullOrWhiteSpace(apiKey))
            {
                LogMessage.Error("anointed-docfill: " + ApiKeyVariable + " is not set.");
                await output.WriteLineAsync(ApiKeyVariable + " is not set.").ConfigureAwait(false);
                return UsageError;
            }

            try
            {
                DocFillConfig config = DocFillConfig.Load(args[3]);
                DocCache cache = DocCache.Load(config.CachePath);
                IStructuredLanguageModel model = createModel(Options(config, apiKey));
                DocScanResult scan = await new DocScanner().ScanAll(args[1], ct).ConfigureAwait(false);
                DocFiller filler = new DocFiller(model, cache, config);
                DocFillPlan plan = await filler.Plan(scan.Files).ConfigureAwait(false);
                if (plan.ExceedsCallLimit)
                {
                    await output.WriteLineAsync(plan.CallCount + " calls are planned, more than maxCallsPerRun ("
                        + config.MaxCallsPerRun + "). Nothing was called.").ConfigureAwait(false);
                    return CostGuard;
                }

                DocFillResult result = await filler.Generate(plan, ct).ConfigureAwait(false);
                return await Finish(args, config, scan, result, ct).ConfigureAwait(false);
            }
            catch (Exception ex) when (!ct.IsCancellationRequested)
            {
                LogMessage.Error("anointed-docfill: fill of '" + args[1] + "' failed.", ex);
                await output.WriteLineAsync("Fill of '" + args[1] + "' failed: " + ex.Message).ConfigureAwait(false);
                return UsageError;
            }
        }

        /// <summary>Writes every proposal, rescans and counts the files that still have findings.</summary>
        /// <param name="path">The solution or project.</param>
        /// <param name="scan">The scan before writing.</param>
        /// <param name="result">The proposals.</param>
        /// <param name="failed">The failed files, added to.</param>
        /// <param name="ct">The token that stops the run.</param>
        /// <returns>True when findings remain.</returns>
        private async Task<bool> Apply(
            string path,
            DocScanResult scan,
            DocFillResult result,
            List<string> failed,
            CancellationToken ct)
        {
            foreach (KeyValuePair<string, IReadOnlyList<DocProposal>> file in result.Proposals)
            {
                await Write(file.Key, file.Value, failed, ct).ConfigureAwait(false);
            }

            DocScanResult after = await new DocScanner().ScanAll(path, ct).ConfigureAwait(false);
            HashSet<string> remaining = after.Files.Select(file => file.FilePath)
                .Concat(after.FindingFiles)
                .ToHashSet(StringComparer.Ordinal);
            remaining.IntersectWith(scan.Files.Select(file => file.FilePath));
            foreach (string file in remaining)
            {
                await output.WriteLineAsync("Findings remain in " + file).ConfigureAwait(false);
            }

            return remaining.Count > 0;
        }

        /// <summary>Asks about one member until the answer is y, n or q. No answer counts as q.</summary>
        /// <param name="proposal">The proposal.</param>
        /// <param name="ct">The token that stops the run.</param>
        /// <returns>The answer.</returns>
        private async Task<string> Decide(DocProposal proposal, CancellationToken ct)
        {
            await output.WriteLineAsync(DocPreviewWriter.Format(proposal)).ConfigureAwait(false);
            while (true)
            {
                await output.WriteLineAsync("Accept? y = yes, n = skip, q = stop").ConfigureAwait(false);
                string? line;
                try
                {
                    // The console reader blocks and ignores tokens, so it is read on another thread.
                    line = await Task.Run(input.ReadLine, ct).WaitAsync(AnswerTimeout, ct).ConfigureAwait(false);
                }
                catch (TimeoutException ex)
                {
                    LogMessage.Warning("anointed-docfill: no answer for " + proposal.Item.DocId + "; stopping.", ex);
                    return "q";
                }

                if (line == null)
                {
                    return "q";
                }

                string answer = line.Trim();
                if (string.Equals(answer, "y", StringComparison.Ordinal)
                    || string.Equals(answer, "n", StringComparison.Ordinal)
                    || string.Equals(answer, "q", StringComparison.Ordinal))
                {
                    return answer;
                }
            }
        }

        /// <summary>Does what the mode says with the proposals.</summary>
        /// <param name="args">The command-line arguments.</param>
        /// <param name="config">The settings.</param>
        /// <param name="scan">The scan.</param>
        /// <param name="result">The proposals.</param>
        /// <param name="ct">The token that stops the run.</param>
        /// <returns>The exit code.</returns>
        private async Task<int> Finish(
            string[] args,
            DocFillConfig config,
            DocScanResult scan,
            DocFillResult result,
            CancellationToken ct)
        {
            List<string> failed = result.FailedFiles.ToList();
            bool remaining = false;
            if (string.Equals(args[4], DryRunMode, StringComparison.Ordinal))
            {
                await new DocPreviewWriter().Write(config.PreviewPath, result.Proposals, ct).ConfigureAwait(false);
                await output.WriteLineAsync("Preview: " + Path.GetFullPath(config.PreviewPath)).ConfigureAwait(false);
            }
            else if (string.Equals(args[4], InteractiveMode, StringComparison.Ordinal))
            {
                await Interact(result, failed, ct).ConfigureAwait(false);
            }
            else
            {
                remaining = await Apply(args[1], scan, result, failed, ct).ConfigureAwait(false);
            }

            foreach (string file in failed)
            {
                await output.WriteLineAsync("Failed: " + file).ConfigureAwait(false);
            }

            if (failed.Count > 0)
            {
                return SomeFilesFailed;
            }

            return remaining ? Failed : Passed;
        }

        /// <summary>Writes the members the user accepts, file by file, until the user stops.</summary>
        /// <param name="result">The proposals.</param>
        /// <param name="failed">The failed files, added to.</param>
        /// <param name="ct">The token that stops the run.</param>
        private async Task Interact(DocFillResult result, List<string> failed, CancellationToken ct)
        {
            bool stopped = false;
            foreach (KeyValuePair<string, IReadOnlyList<DocProposal>> file in result.Proposals)
            {
                List<DocProposal> accepted = new List<DocProposal>();
                for (int index = 0; index < file.Value.Count && !stopped; index++)
                {
                    string answer = await Decide(file.Value[index], ct).ConfigureAwait(false);
                    stopped = string.Equals(answer, "q", StringComparison.Ordinal);
                    if (string.Equals(answer, "y", StringComparison.Ordinal))
                    {
                        accepted.Add(file.Value[index]);
                    }
                }

                await Write(file.Key, accepted, failed, ct).ConfigureAwait(false);
            }
        }

        /// <summary>Turns the settings into the adapter's options.</summary>
        /// <param name="config">The settings.</param>
        /// <param name="apiKey">The key.</param>
        /// <returns>The options.</returns>
        private static AnthropicLanguageModelOptions Options(DocFillConfig config, string apiKey)
        {
            return new AnthropicLanguageModelOptions
            {
                ApiKey = apiKey,
                Model = config.Model,
                MaxTokens = config.MaxTokens,
                TimeoutSeconds = config.TimeoutSeconds,
                MaxAttempts = config.MaxAttempts,
                RetryBaseDelayMilliseconds = config.RetryBaseDelayMilliseconds
            };
        }

        /// <summary>Writes one file, recording it as failed when it cannot be written.</summary>
        /// <param name="filePath">The file.</param>
        /// <param name="accepted">The proposals.</param>
        /// <param name="failed">The failed files, added to.</param>
        /// <param name="ct">The token that stops the run.</param>
        private async Task Write(
            string filePath,
            IReadOnlyList<DocProposal> accepted,
            List<string> failed,
            CancellationToken ct)
        {
            try
            {
                int written = await new DocWriter().Write(filePath, accepted, ct).ConfigureAwait(false);
                await output.WriteLineAsync(filePath + ": " + written + " written").ConfigureAwait(false);
            }
            catch (Exception ex) when (!ct.IsCancellationRequested)
            {
                LogMessage.Warning("anointed-docfill: '" + filePath + "' could not be written.", ex);
                failed.Add(filePath);
            }
        }
    }
}
