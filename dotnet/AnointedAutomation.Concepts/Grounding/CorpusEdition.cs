// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

// Edited by Takeria Thompson
// Stewarded by Alexander Fields
using AnointedAutomation.Concepts.Reasoning;

namespace AnointedAutomation.Concepts.ScriptureGrounding
{
    /// <summary>
    /// One Bible edition a caller loaded into an <see cref="IScriptureCorpus"/>, with its license and attribution.
    /// </summary>
    public sealed record CorpusEdition
    {
        /// <summary>
        /// Creates an edition.
        /// </summary>
        /// <param name="code">The edition code, for example "engwebp".</param>
        /// <param name="name">The display name.</param>
        /// <param name="language">The language, for example "en", "he" or "grc".</param>
        /// <param name="license">The license the text is held under.</param>
        /// <param name="attribution">The attribution to show with a quotation.</param>
        /// <param name="sourceUrl">Where the text came from.</param>
        /// <param name="revision">The revision or digest of the loaded text.</param>
        public CorpusEdition(string code, string name, string language, string license, string attribution, string sourceUrl, string revision)
        {
            Code = ReasoningGuard.NotBlank(code, nameof(code));
            Name = ReasoningGuard.NotBlank(name, nameof(name));
            Language = ReasoningGuard.NotBlank(language, nameof(language));
            License = ReasoningGuard.NotBlank(license, nameof(license));
            Attribution = ReasoningGuard.NotBlank(attribution, nameof(attribution));
            SourceUrl = ReasoningGuard.NotBlank(sourceUrl, nameof(sourceUrl));
            Revision = ReasoningGuard.NotBlank(revision, nameof(revision));
        }

        /// <summary>Gets the attribution to show with a quotation.</summary>
        public string Attribution { get; }

        /// <summary>Gets the edition code.</summary>
        public string Code { get; }

        /// <summary>Gets the language.</summary>
        public string Language { get; }

        /// <summary>Gets the license.</summary>
        public string License { get; }

        /// <summary>Gets the display name.</summary>
        public string Name { get; }

        /// <summary>Gets the revision or digest of the loaded text.</summary>
        public string Revision { get; }

        /// <summary>Gets the source URL.</summary>
        public string SourceUrl { get; }
    }
}
