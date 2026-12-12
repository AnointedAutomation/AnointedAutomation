// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;

namespace AnointedAutomation.AiUseGuard.Detectors
{
    /// <summary>
    /// The words that mark a sentence as a sensitive category, such as a pastoral visit or a counseling session. A pack
    /// carries the category it stands for, the phrases that mark it, how many of them a sentence must hold before it is
    /// masked and whether a match masks the sentence or refuses the prompt, so a team supplies its own policy without a
    /// new detector class.
    /// </summary>
    public sealed class SensitiveCategoryPack
    {
        private readonly List<string> _keywords;

        /// <summary>Creates a pack that masks a sentence on its first keyword.</summary>
        /// <param name="id">The stable pack id, for example <c>pastoral-notes</c>. Not null or blank.</param>
        /// <param name="category">The category the words mark. <see cref="RedactionCategory.None"/> is rejected.</param>
        /// <param name="keywords">The phrases that mark the category. Not null or empty; no entry may be blank.</param>
        /// <exception cref="ArgumentException">A field is blank or empty, or the category is not set.</exception>
        public SensitiveCategoryPack(string id, RedactionCategory category, IReadOnlyList<string> keywords)
            : this(id, category, keywords, 1, SensitiveContentAction.Mask)
        {
        }

        /// <summary>Creates a pack with its own threshold and action.</summary>
        /// <param name="id">The stable pack id, for example <c>confession-notes</c>. Not null or blank.</param>
        /// <param name="category">The category the words mark. <see cref="RedactionCategory.None"/> is rejected.</param>
        /// <param name="keywords">The phrases that mark the category. Not null or empty; no entry may be blank.</param>
        /// <param name="minHits">
        /// How many keyword occurrences one sentence must hold before it is a match. At least 1; a sentence below the
        /// threshold is left alone.
        /// </param>
        /// <param name="action">
        /// <see cref="SensitiveContentAction.Mask"/> to mask the sentence or <see cref="SensitiveContentAction.Block"/> to
        /// refuse the prompt. <see cref="SensitiveContentAction.None"/> is rejected.
        /// </param>
        /// <exception cref="ArgumentException">
        /// A field is blank or empty, the category is <see cref="RedactionCategory.None"/>, the action is
        /// <see cref="SensitiveContentAction.None"/>, or the threshold is below 1. The message names the pack and the
        /// field.
        /// </exception>
        public SensitiveCategoryPack(
            string id,
            RedactionCategory category,
            IReadOnlyList<string> keywords,
            int minHits,
            SensitiveContentAction action)
        {
            string pack = string.IsNullOrWhiteSpace(id) ? "(no id)" : id;
            if (string.IsNullOrWhiteSpace(id))
            {
                throw new ArgumentException("Sensitive category pack '" + pack + "' field 'id' must not be blank.", nameof(id));
            }
            if (category == RedactionCategory.None)
            {
                throw new ArgumentException("Sensitive category pack '" + pack + "' field 'category' must be set.", nameof(category));
            }
            if (keywords == null || keywords.Count == 0)
            {
                throw new ArgumentException("Sensitive category pack '" + pack + "' field 'keywords' needs at least one phrase.", nameof(keywords));
            }
            if (minHits < 1)
            {
                throw new ArgumentException("Sensitive category pack '" + pack + "' field 'minHits' must be at least 1.", nameof(minHits));
            }
            if (action == SensitiveContentAction.None)
            {
                throw new ArgumentException("Sensitive category pack '" + pack + "' field 'action' must be Mask or Block.", nameof(action));
            }

            List<string> copy = new List<string>(keywords.Count);
            for (int i = 0; i < keywords.Count; i++)
            {
                if (string.IsNullOrWhiteSpace(keywords[i]))
                {
                    throw new ArgumentException("Sensitive category pack '" + pack + "' field 'keywords' holds a blank phrase.", nameof(keywords));
                }

                copy.Add(keywords[i].Trim());
            }

            Id = id;
            this.category = category;
            this.minHits = minHits;
            this.action = action;
            _keywords = copy;
        }

        /// <summary>The stable pack id.</summary>
        public string Id { get; }

        /// <summary>The category the words mark.</summary>
        public RedactionCategory category { get; }

        /// <summary>How many keyword occurrences one sentence must hold before it is a match.</summary>
        public int minHits { get; }

        /// <summary>Whether a match masks the sentence or refuses the prompt.</summary>
        public SensitiveContentAction action { get; }

        /// <summary>The phrases that mark the category.</summary>
        public IReadOnlyList<string> Keywords { get { return _keywords.AsReadOnly(); } }

        /// <summary>Words that mark pastoral notes, such as a visit, a prayer request or home communion.</summary>
        public static SensitiveCategoryPack PastoralNotes
        {
            get
            {
                return new SensitiveCategoryPack(
                    "pastoral-notes",
                    RedactionCategory.PastoralNote,
                    new string[]
                    {
                        "pastoral visit",
                        "hospital visit",
                        "home communion",
                        "prayer request",
                        "pastoral care"
                    });
            }
        }

        /// <summary>Words that mark counseling notes, such as a session or a confession.</summary>
        public static SensitiveCategoryPack CounselingNotes
        {
            get
            {
                return new SensitiveCategoryPack(
                    "counseling-notes",
                    RedactionCategory.CounselingNote,
                    new string[]
                    {
                        "counseling session",
                        "counselling session",
                        "therapy session",
                        "confession",
                        "counselor's note",
                        "counsellor's note"
                    });
            }
        }
    }
}
