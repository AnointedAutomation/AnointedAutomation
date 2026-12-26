// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

// Edited by Takeria Thompson
// Stewarded by Alexander Fields
using System.Threading;
using System.Threading.Tasks;
using AnointedAutomation.Concepts.ScriptureGrounding;

namespace AnointedAutomation.Concepts.Reasoning.Language.FreeText
{
    /// <summary>
    /// Answers a free-text question with exactly one call to a structured language model, constrained to
    /// <see cref="FreeTextPromptComposer.ReplySchema"/>, and strictly parses the reply. It never caches: callers store the
    /// answer by <see cref="FreeTextAnswer.PromptId"/> and model, and reuse it instead of asking again.
    /// </summary>
    public sealed class FreeTextReasoner
    {
        private readonly IStructuredLanguageModel model;
        private readonly GroundingProfile? profile;

        /// <summary>
        /// Initializes a new instance of the <see cref="FreeTextReasoner"/> class.
        /// </summary>
        /// <param name="model">The language model.</param>
        public FreeTextReasoner(IStructuredLanguageModel model)
        {
            this.model = ReasoningGuard.NotNull(model, nameof(model));
        }

        /// <summary>
        /// Initializes a new instance of the <see cref="FreeTextReasoner"/> class that sends the profile's core prompt
        /// (rules and creed) ahead of every question.
        /// </summary>
        /// <param name="model">The language model.</param>
        /// <param name="profile">The grounding profile.</param>
        public FreeTextReasoner(IStructuredLanguageModel model, GroundingProfile profile)
            : this(model)
        {
            this.profile = ReasoningGuard.NotNull(profile, nameof(profile));
        }

        /// <summary>
        /// Gets the model name (part of the cache key).
        /// </summary>
        public string ModelName => model.Name;

        /// <summary>
        /// Asks the question: one paid call, one strictly parsed reply.
        /// </summary>
        /// <param name="question">The question.</param>
        /// <param name="cancellationToken">Cancellation.</param>
        /// <returns>The answer.</returns>
        /// <exception cref="InterpretationRejectedException">The reply failed validation.</exception>
        public async Task<FreeTextAnswer> Ask(FreeTextQuestion question, CancellationToken cancellationToken)
        {
            ReasoningGuard.NotNull(question, nameof(question));
            ComposedPrompt prompt = profile == null ? FreeTextPromptComposer.Compose(question) : FreeTextPromptComposer.Compose(question, profile);
            string reply = await model.Complete(prompt.Text, FreeTextPromptComposer.ReplySchema, cancellationToken).ConfigureAwait(false);
            return FreeTextAnswerParser.Parse(reply, prompt.Id, model.Name);
        }
    }
}
