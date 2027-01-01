// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using AnointedAutomation.Concepts.Anthropic;
using AnointedAutomation.Concepts.Reasoning.Language;
using AnointedAutomation.Logging;

namespace AnointedAutomation.DocFill.Cli
{
    /// <summary>
    /// Gets the text for the needed tags, from the cache first and otherwise from the model.
    /// </summary>
    /// <param name="model">The model.</param>
    /// <param name="cache">The answers already paid for.</param>
    /// <param name="config">The limits.</param>
    public sealed class DocFiller(IStructuredLanguageModel model, DocCache cache, DocFillConfig config)
    {
        /// <summary>Builds the prompts.</summary>
        private readonly DocPromptBuilder builder = new DocPromptBuilder();

        /// <summary>Checks the answers.</summary>
        private readonly DocReplyParser parser = new DocReplyParser();

        /// <summary>
        /// Makes the planned calls, one file after another. The answers of a file are cached and saved only when all
        /// of its calls succeeded.
        /// </summary>
        /// <param name="plan">The plan.</param>
        /// <param name="ct">The token that stops the run.</param>
        /// <returns>The proposals and the failed files.</returns>
        /// <exception cref="AnthropicConfigurationException">The key, model or permissions are wrong.</exception>
        /// <exception cref="OperationCanceledException"><paramref name="ct"/> was cancelled.</exception>
        public async Task<DocFillResult> Generate(DocFillPlan plan, CancellationToken ct)
        {
            ArgumentNullException.ThrowIfNull(plan);
            Dictionary<string, IReadOnlyList<DocProposal>> proposals =
                new Dictionary<string, IReadOnlyList<DocProposal>>(StringComparer.Ordinal);
            List<string> failed = new List<string>();
            foreach (DocFilePlan file in plan.Files)
            {
                IReadOnlyList<DocProposal>? fresh = await Ask(file, ct).ConfigureAwait(false);
                if (fresh == null)
                {
                    failed.Add(file.FilePath);
                    continue;
                }

                Remember(fresh);
                List<DocProposal> all = file.Cached.Concat(fresh)
                    .OrderBy(proposal => proposal.Item.Declaration.Node.SpanStart)
                    .ToList();
                if (all.Count > 0)
                {
                    proposals.Add(file.FilePath, all);
                }
            }

            return new DocFillResult(proposals, failed);
        }

        /// <summary>
        /// Splits the work into cached answers and calls. A comment with tags only a removal would fix is left out.
        /// </summary>
        /// <param name="work">The scanned files.</param>
        /// <returns>The plan.</returns>
        public Task<DocFillPlan> Plan(IReadOnlyList<DocFileWork> work)
        {
            ArgumentNullException.ThrowIfNull(work);
            List<DocFilePlan> files = work.Select(PlanFile).ToList();
            return Task.FromResult(new DocFillPlan(files, config.MaxCallsPerRun));
        }

        /// <summary>Makes the calls of one file.</summary>
        /// <param name="file">The file.</param>
        /// <param name="ct">The token that stops the run.</param>
        /// <returns>The proposals, or null when a call or an answer failed.</returns>
        private async Task<IReadOnlyList<DocProposal>?> Ask(DocFilePlan file, CancellationToken ct)
        {
            List<DocProposal> proposals = new List<DocProposal>();
            foreach (DocPrompt prompt in file.Prompts)
            {
                DocReplyResult reply = await Call(prompt, ct).ConfigureAwait(false);
                if (reply.Error != null)
                {
                    LogMessage.Warning("anointed-docfill: '" + file.FilePath + "' failed for "
                        + string.Join(", ", prompt.Items.Select(item => item.DocId)) + ": " + reply.Error);
                    return null;
                }

                proposals.AddRange(reply.Proposals);
            }

            return proposals;
        }

        /// <summary>Makes one call, cut off when its attempts could all have timed out.</summary>
        /// <param name="prompt">The prompt.</param>
        /// <param name="ct">The token that stops the run.</param>
        /// <returns>The checked answer, or why there is none.</returns>
        private async Task<DocReplyResult> Call(DocPrompt prompt, CancellationToken ct)
        {
            using (CancellationTokenSource deadline = CancellationTokenSource.CreateLinkedTokenSource(ct))
            {
                deadline.CancelAfter(TimeSpan.FromSeconds((double)config.TimeoutSeconds * config.MaxAttempts));
                try
                {
                    // WaitAsync ends the wait even when the model ignores its token.
                    string json = await model.Complete(prompt.Text, DocPromptBuilder.ReplySchema, deadline.Token)
                        .WaitAsync(deadline.Token)
                        .ConfigureAwait(false);
                    return parser.Parse(json, prompt.Items);
                }
                catch (Exception ex) when (!ct.IsCancellationRequested && ex.GetType() != typeof(AnthropicConfigurationException))
                {
                    LogMessage.Warning("anointed-docfill: a model call failed for "
                        + string.Join(", ", prompt.Items.Select(item => item.DocId)) + ".", ex);
                    return DocReplyResult.Refused("the model call failed.");
                }
            }
        }

        /// <summary>Plans one file.</summary>
        /// <param name="file">The scanned file.</param>
        /// <returns>Its plan.</returns>
        private DocFilePlan PlanFile(DocFileWork file)
        {
            List<DocProposal> cached = new List<DocProposal>();
            List<DocWorkItem> open = new List<DocWorkItem>();
            foreach (DocWorkItem item in file.Items)
            {
                if (item.Declaration.HasRemovableTags())
                {
                    LogMessage.Warning("anointed-docfill: " + item.DocId + " in '" + file.FilePath
                        + "' has stale tags; apply the AA0010 code fix first. Skipped.");
                    continue;
                }

                IReadOnlyDictionary<string, string> tags;
                if (cache.TryGet(item.DocId, item.ContentHash, out tags) && item.NeededTags.All(tags.ContainsKey))
                {
                    cached.Add(new DocProposal(item, item.NeededTags.ToDictionary(key => key, key => tags[key], StringComparer.Ordinal)));
                    continue;
                }

                open.Add(item);
            }

            return new DocFilePlan(file.FilePath, cached, builder.Build(new DocFileWork(file.FilePath, open), config.MaxInputCharsPerCall));
        }

        /// <summary>Caches new answers and saves them at once.</summary>
        /// <param name="proposals">The answers.</param>
        private void Remember(IReadOnlyList<DocProposal> proposals)
        {
            if (proposals.Count == 0)
            {
                return;
            }

            foreach (DocProposal proposal in proposals)
            {
                cache.Put(proposal.Item.DocId, proposal.Item.ContentHash, proposal.Tags);
            }

            cache.Save();
        }
    }
}
