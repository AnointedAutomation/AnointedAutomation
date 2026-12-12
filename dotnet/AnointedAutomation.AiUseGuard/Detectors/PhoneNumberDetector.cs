// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;

namespace AnointedAutomation.AiUseGuard.Detectors
{
    /// <summary>
    /// Finds North American phone numbers in the common written forms: <c>(555) 123-4567</c>, <c>555-123-4567</c>,
    /// <c>555.123.4567</c> and <c>+1 555 123 4567</c>. A ten-digit number with separators is a phone number to this
    /// detector, so an order number can be masked too; that is the safe direction and the README says so.
    /// </summary>
    public sealed class PhoneNumberDetector : IPiiDetector
    {
        /// <summary>The pattern of a number, with no digit directly before or after it.</summary>
        private static readonly Regex NumberPattern = new Regex(
            @"(?<!\d)(?:\+?1[\s.\-]?)?(?:\(\d{3}\)|\d{3})[\s.\-]?\d{3}[\s.\-]?\d{4}(?!\d)",
            RegexOptions.CultureInvariant);

        /// <summary>Creates the detector.</summary>
        public PhoneNumberDetector()
        {
        }

        /// <summary>The stable detector id.</summary>
        public string Id { get { return "phone"; } }

        /// <summary>The category of every match.</summary>
        public RedactionCategory category { get { return RedactionCategory.Phone; } }

        /// <summary>Masks what it finds; it never blocks the prompt.</summary>
        public SensitiveContentAction action { get { return SensitiveContentAction.Mask; } }

        /// <summary>Finds every phone number in the prompt.</summary>
        /// <param name="text">The prompt. Not null.</param>
        /// <returns>One match per number, in document order.</returns>
        /// <exception cref="ArgumentNullException"><paramref name="text"/> is null.</exception>
        public IReadOnlyList<RedactionMatch> Detect(string text)
        {
            if (text == null)
            {
                throw new ArgumentNullException(nameof(text));
            }

            List<RedactionMatch> matches = new List<RedactionMatch>();
            foreach (Match match in NumberPattern.Matches(text))
            {
                matches.Add(new RedactionMatch(Id, category, match.Index, match.Length, match.Value));
            }

            return matches.AsReadOnly();
        }
    }
}
