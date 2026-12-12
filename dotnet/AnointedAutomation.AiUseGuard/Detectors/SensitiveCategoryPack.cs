// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;

namespace AnointedAutomation.AiUseGuard.Detectors
{
    /// <summary>
    /// The words that mark a sentence as a sensitive category, such as a pastoral visit or a counseling session. A pack
    /// carries the category it stands for and the phrases that mark it, so a team supplies its own words without a new
    /// detector class.
    /// </summary>
    public sealed class SensitiveCategoryPack
    {
        private readonly List<string> _keywords;

        /// <summary>Creates a pack.</summary>
        /// <param name="id">The stable pack id, for example <c>pastoral-notes</c>. Not null or blank.</param>
        /// <param name="category">The category the words mark. <see cref="RedactionCategory.None"/> is rejected.</param>
        /// <param name="keywords">The phrases that mark the category. Not null or empty; no entry may be blank.</param>
        /// <exception cref="ArgumentException">
        /// The id or a keyword is blank, the category is <see cref="RedactionCategory.None"/>, or the keyword list is
        /// null or empty.
        /// </exception>
        public SensitiveCategoryPack(string id, RedactionCategory category, IReadOnlyList<string> keywords)
        {
            if (string.IsNullOrWhiteSpace(id))
            {
                throw new ArgumentException("A sensitive category pack needs an id.", nameof(id));
            }
            if (category == RedactionCategory.None)
            {
                throw new ArgumentException("A sensitive category pack needs a category.", nameof(category));
            }
            if (keywords == null || keywords.Count == 0)
            {
                throw new ArgumentException("A sensitive category pack needs at least one keyword.", nameof(keywords));
            }

            List<string> copy = new List<string>(keywords.Count);
            for (int i = 0; i < keywords.Count; i++)
            {
                if (string.IsNullOrWhiteSpace(keywords[i]))
                {
                    throw new ArgumentException("A sensitive category keyword is blank.", nameof(keywords));
                }

                copy.Add(keywords[i].Trim());
            }

            Id = id;
            this.category = category;
            _keywords = copy;
        }

        /// <summary>The stable pack id.</summary>
        public string Id { get; }

        /// <summary>The category the words mark.</summary>
        public RedactionCategory category { get; }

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
