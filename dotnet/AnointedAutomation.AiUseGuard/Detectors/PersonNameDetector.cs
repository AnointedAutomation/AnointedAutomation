// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;

namespace AnointedAutomation.AiUseGuard.Detectors
{
    /// <summary>
    /// Finds person names. A name after a title (<c>Mr</c>, <c>Mrs</c>, <c>Ms</c>, <c>Dr</c>, <c>Pastor</c>,
    /// <c>Rev</c>) is always a name; a bare name needs the optional gazetteer, because two capitalized words are also a
    /// street, a book or a church, and masking those would make the guard useless. Give it the staff and member names
    /// that matter to your organization.
    /// </summary>
    public sealed class PersonNameDetector : IPiiDetector
    {
        /// <summary>The pattern of a title and the name that follows it.</summary>
        private static readonly Regex TitledNamePattern = new Regex(
            @"\b(?:Mr|Mrs|Ms|Miss|Dr|Pastor|Rev)\.?\s+[A-Z][a-z]+(?:\s+[A-Z][a-z]+)?",
            RegexOptions.CultureInvariant);

        /// <summary>The pattern of a name, on word boundaries, built once per gazetteer entry.</summary>
        private readonly List<Regex> _gazetteer;

        /// <summary>Creates a detector that finds a name only after a title.</summary>
        public PersonNameDetector()
            : this(Array.Empty<string>())
        {
        }

        /// <summary>
        /// Creates a detector that finds a name after a title and every name in the gazetteer, whole words only and
        /// without a difference in case.
        /// </summary>
        /// <param name="gazetteer">The full names to find, for example <c>Mary Johnson</c>. Not null; may be empty; no entry may be blank.</param>
        /// <exception cref="ArgumentNullException"><paramref name="gazetteer"/> is null.</exception>
        /// <exception cref="ArgumentException">An entry is blank.</exception>
        public PersonNameDetector(IReadOnlyList<string> gazetteer)
        {
            if (gazetteer == null)
            {
                throw new ArgumentNullException(nameof(gazetteer));
            }

            List<Regex> patterns = new List<Regex>(gazetteer.Count);
            for (int i = 0; i < gazetteer.Count; i++)
            {
                string name = gazetteer[i];
                if (string.IsNullOrWhiteSpace(name))
                {
                    throw new ArgumentException("A name gazetteer entry is blank.", nameof(gazetteer));
                }

                patterns.Add(new Regex(
                    @"\b" + Regex.Escape(name.Trim()) + @"\b",
                    RegexOptions.CultureInvariant | RegexOptions.IgnoreCase));
            }

            _gazetteer = patterns;
        }

        /// <summary>The stable detector id.</summary>
        public string Id { get { return "name"; } }

        /// <summary>The category of every match.</summary>
        public RedactionCategory category { get { return RedactionCategory.PersonName; } }

        /// <summary>Masks what it finds; it never blocks the prompt.</summary>
        public SensitiveContentAction action { get { return SensitiveContentAction.Mask; } }

        /// <summary>Finds every titled name and every gazetteer name in the prompt.</summary>
        /// <param name="text">The prompt. Not null.</param>
        /// <returns>One match per name, in document order.</returns>
        /// <exception cref="ArgumentNullException"><paramref name="text"/> is null.</exception>
        public IReadOnlyList<RedactionMatch> Detect(string text)
        {
            if (text == null)
            {
                throw new ArgumentNullException(nameof(text));
            }

            List<RedactionMatch> matches = new List<RedactionMatch>();
            foreach (Match match in TitledNamePattern.Matches(text))
            {
                matches.Add(new RedactionMatch(Id, category, match.Index, match.Length, match.Value));
            }

            for (int i = 0; i < _gazetteer.Count; i++)
            {
                foreach (Match match in _gazetteer[i].Matches(text))
                {
                    matches.Add(new RedactionMatch(Id, category, match.Index, match.Length, match.Value));
                }
            }

            return matches.AsReadOnly();
        }
    }
}
