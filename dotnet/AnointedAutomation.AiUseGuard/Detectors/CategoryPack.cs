// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text.RegularExpressions;

namespace AnointedAutomation.AiUseGuard.Detectors
{
    /// <summary>
    /// One sensitive category as data: the category name, the phrases and patterns that mark it, how many hits one
    /// sentence or paragraph needs before it is a match, and what a match does. A pack is loaded from JSON by
    /// <see cref="CategoryPackLoader"/> and run by <see cref="CategoryDetector"/>, so an organization defines a
    /// sensitive category without a new detector class.
    /// </summary>
    public sealed class CategoryPack
    {
        private readonly List<Regex> _patterns;
        private readonly List<string> _phrases;

        /// <summary>Creates a pack from values that the loader has already read and checked.</summary>
        /// <param name="category">
        /// The category name, which becomes the detector id <c>category.&lt;category&gt;</c>. Not null or blank, and it
        /// matches <c>^[a-z][a-z0-9-]{0,47}$</c>.
        /// </param>
        /// <param name="action">What a match does. <see cref="CategoryAction.Unknown"/> is rejected.</param>
        /// <param name="phrases">The phrases that mark the category. Not null or empty; no entry may be blank.</param>
        /// <param name="patterns">
        /// The regular expressions that mark the category. Not null; may be empty, and no entry may be null.
        /// </param>
        /// <param name="minHits">
        /// How many hits one sentence or paragraph needs before it is a match. At least 1; a unit below the threshold is
        /// left alone.
        /// </param>
        /// <exception cref="ArgumentException">
        /// A field is blank or empty, the action is <see cref="CategoryAction.Unknown"/>, or the threshold is below 1.
        /// The message names the pack and the field.
        /// </exception>
        internal CategoryPack(
            string category,
            CategoryAction action,
            IReadOnlyList<string> phrases,
            IReadOnlyList<Regex> patterns,
            int minHits)
        {
            string pack = "Category pack '(unnamed)'";
            if (string.IsNullOrWhiteSpace(category))
            {
                throw new ArgumentException(pack + ": field 'category' must not be blank.", nameof(category));
            }

            pack = "Category pack '" + category + "'";
            if (action == CategoryAction.Unknown)
            {
                throw new ArgumentException(
                    pack + ": field 'action' must be MaskSentence, MaskParagraph or Block.",
                    nameof(action));
            }
            if (phrases == null || phrases.Count == 0)
            {
                throw new ArgumentException(pack + ": field 'phrases' needs at least one phrase.", nameof(phrases));
            }
            if (patterns == null)
            {
                throw new ArgumentException(
                    pack + ": field 'patterns' needs a list, empty for none.",
                    nameof(patterns));
            }
            if (minHits < 1)
            {
                throw new ArgumentException(pack + ": field 'minHits' must be at least 1.", nameof(minHits));
            }

            List<string> phraseCopy = CopyPhrases(pack, phrases);
            List<Regex> patternCopy = CopyPatterns(pack, patterns);

            Category = category;
            this.action = action;
            this.minHits = minHits;
            mappedCategory = MapCategory(category);
            _phrases = phraseCopy;
            _patterns = patternCopy;
        }

        /// <summary>What a match does: mask the sentence, mask the paragraph or refuse the prompt.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(1)]
        public CategoryAction action { get; }

        /// <summary>The category name, which becomes the detector id <c>category.&lt;category&gt;</c>.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(0)]
        public string Category { get; }

        /// <summary>How many hits one sentence or paragraph needs before it is a match.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(4)]
        public int minHits { get; }

        /// <summary>The regular expressions that mark the category.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(3)]
        public IReadOnlyList<Regex> Patterns { get { return _patterns.AsReadOnly(); } }

        /// <summary>The phrases that mark the category, trimmed.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(2)]
        public IReadOnlyList<string> Phrases { get { return _phrases.AsReadOnly(); } }

        /// <summary>
        /// The category a detection reports: <see cref="RedactionCategory.PastoralNote"/> for <c>pastoral-care</c>,
        /// <see cref="RedactionCategory.CounselingNote"/> for <c>counseling</c> and
        /// <see cref="RedactionCategory.Custom"/> for every other pack category.
        /// </summary>
        internal RedactionCategory mappedCategory { get; }

        /// <summary>Copies the phrases, trimming each and rejecting a blank entry.</summary>
        /// <param name="pack">The message prefix.</param>
        /// <param name="phrases">The source phrases.</param>
        /// <returns>The trimmed copy.</returns>
        private static List<string> CopyPhrases(string pack, IReadOnlyList<string> phrases)
        {
            List<string> copy = new List<string>(phrases.Count);
            for (int i = 0; i < phrases.Count; i++)
            {
                string phrase = phrases[i];
                if (string.IsNullOrWhiteSpace(phrase))
                {
                    throw new ArgumentException(
                        pack + ": field 'phrases[" + i.ToString(CultureInfo.InvariantCulture) + "]' must not be blank.",
                        nameof(phrases));
                }

                copy.Add(phrase.Trim());
            }

            return copy;
        }

        /// <summary>Copies the patterns, rejecting a null entry.</summary>
        /// <param name="pack">The message prefix.</param>
        /// <param name="patterns">The source patterns.</param>
        /// <returns>The copy.</returns>
        private static List<Regex> CopyPatterns(string pack, IReadOnlyList<Regex> patterns)
        {
            List<Regex> copy = new List<Regex>(patterns.Count);
            for (int i = 0; i < patterns.Count; i++)
            {
                Regex pattern = patterns[i];
                if (pattern == null)
                {
                    throw new ArgumentException(
                        pack + ": field 'patterns[" + i.ToString(CultureInfo.InvariantCulture) + "]' must be a regular expression.",
                        nameof(patterns));
                }

                copy.Add(pattern);
            }

            return copy;
        }

        /// <summary>Maps a pack category name to the category a detection reports.</summary>
        /// <param name="category">The pack category name.</param>
        /// <returns>The category the detector reports for this pack.</returns>
        internal static RedactionCategory MapCategory(string category)
        {
            if (string.Equals(category, "pastoral-care", StringComparison.Ordinal))
            {
                return RedactionCategory.PastoralNote;
            }
            if (string.Equals(category, "counseling", StringComparison.Ordinal))
            {
                return RedactionCategory.CounselingNote;
            }

            return RedactionCategory.Custom;
        }
    }
}
