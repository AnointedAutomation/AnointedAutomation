// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;

namespace AnointedAutomation.AiUseGuard.Detectors
{
    /// <summary>
    /// Finds email addresses: a name part, an <c>@</c>, and a dotted domain with a two-letter or longer ending. The
    /// check is a pattern, so a deliberately broken address can pass it and an unusual but real address can fail it.
    /// </summary>
    public sealed class EmailDetector : IPiiDetector
    {
        /// <summary>The pattern of an address, anchored on word boundaries so a fragment is not matched.</summary>
        private static readonly Regex AddressPattern = new Regex(
            @"\b[A-Za-z0-9._%+\-]+@[A-Za-z0-9.\-]+\.[A-Za-z]{2,}\b",
            RegexOptions.CultureInvariant);

        /// <summary>Creates the detector.</summary>
        public EmailDetector()
        {
        }

        /// <summary>The stable detector id.</summary>
        public string Id { get { return "email"; } }

        /// <summary>The category of every match.</summary>
        public RedactionCategory category { get { return RedactionCategory.Email; } }

        /// <summary>Masks what it finds; it never blocks the prompt.</summary>
        public SensitiveContentAction action { get { return SensitiveContentAction.Mask; } }

        /// <summary>Finds every email address in the prompt.</summary>
        /// <param name="text">The prompt. Not null.</param>
        /// <returns>One match per address, in document order.</returns>
        /// <exception cref="ArgumentNullException"><paramref name="text"/> is null.</exception>
        public IReadOnlyList<RedactionMatch> Detect(string text)
        {
            if (text == null)
            {
                throw new ArgumentNullException(nameof(text));
            }

            List<RedactionMatch> matches = new List<RedactionMatch>();
            foreach (Match match in AddressPattern.Matches(text))
            {
                matches.Add(new RedactionMatch(Id, category, match.Index, match.Length, match.Value));
            }

            return matches.AsReadOnly();
        }
    }
}
