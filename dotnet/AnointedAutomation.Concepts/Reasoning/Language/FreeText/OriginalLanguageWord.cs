// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

// Edited by Takeria Thompson
// Stewarded by Alexander Fields

namespace AnointedAutomation.Concepts.Reasoning.Language.FreeText
{
    /// <summary>
    /// One Hebrew, Aramaic or Greek word the answer reasons from.
    /// </summary>
    public sealed record OriginalLanguageWord
    {
        /// <summary>
        /// Creates a word.
        /// </summary>
        /// <param name="language">The language.</param>
        /// <param name="lemma">The word in its own script (dictionary form).</param>
        /// <param name="transliteration">The word in Latin letters.</param>
        /// <param name="gloss">Its meaning in plain English.</param>
        /// <param name="reference">A verse where it appears.</param>
        public OriginalLanguageWord(OriginalLanguage language, string lemma, string transliteration, string gloss, ScriptureReference reference)
        {
            Language = ReasoningGuard.DefinedAndSet(language, nameof(language));
            Lemma = ReasoningGuard.NotBlank(lemma, nameof(lemma));
            Transliteration = ReasoningGuard.NotBlank(transliteration, nameof(transliteration));
            Gloss = ReasoningGuard.NotBlank(gloss, nameof(gloss));
            Reference = reference;
        }

        /// <summary>
        /// Gets the meaning in plain English.
        /// </summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(3)]
        public string Gloss { get; }

        /// <summary>
        /// Gets the language.
        /// </summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(0)]
        public OriginalLanguage Language { get; }

        /// <summary>
        /// Gets the word in its own script.
        /// </summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(1)]
        public string Lemma { get; }

        /// <summary>
        /// Gets a verse where the word appears.
        /// </summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(4)]
        public ScriptureReference Reference { get; }

        /// <summary>
        /// Gets the word in Latin letters.
        /// </summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(2)]
        public string Transliteration { get; }

        /// <inheritdoc/>
        public override string ToString()
        {
            System.Text.StringBuilder builder = new System.Text.StringBuilder(nameof(OriginalLanguageWord));
            builder.Append(" { ");
            builder.Append("Language = ").Append(Language);
            builder.Append(", Lemma = ").Append(Lemma);
            builder.Append(", Transliteration = ").Append(Transliteration);
            builder.Append(", Gloss = ").Append(Gloss);
            builder.Append(", Reference = ").Append(Reference);
            return builder.Append(" }").ToString();
        }
    }
}
