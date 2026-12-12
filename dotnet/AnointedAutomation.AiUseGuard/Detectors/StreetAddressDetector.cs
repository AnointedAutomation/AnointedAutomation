// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;

namespace AnointedAutomation.AiUseGuard.Detectors
{
    /// <summary>
    /// Finds a US or UK style street address: a house number, one to four capitalized words and a street suffix, for
    /// example <c>12 Chapel Lane</c> or <c>221B Baker Street</c>. A unit number is part of the match when it sits before
    /// the street name. The check is a pattern, so it finds common written forms and not every address.
    /// </summary>
    public sealed class StreetAddressDetector : IPiiDetector
    {
        /// <summary>The pattern of a street address.</summary>
        private static readonly Regex AddressPattern = new Regex(
            @"\b\d{1,6}[A-Za-z]?\s+(?:[A-Z][A-Za-z'\-]+\s+){1,4}(?:Street|St|Road|Rd|Lane|Ln|Avenue|Ave|Drive|Dr|Boulevard|Blvd|Court|Ct|Way|Place|Pl|Terrace|Close|Crescent)\b\.?",
            RegexOptions.CultureInvariant);

        /// <summary>Creates the detector.</summary>
        public StreetAddressDetector()
        {
        }

        /// <summary>The stable detector id.</summary>
        public string Id { get { return "address"; } }

        /// <summary>The category of every match.</summary>
        public RedactionCategory category { get { return RedactionCategory.StreetAddress; } }

        /// <summary>Masks what it finds; it never blocks the prompt.</summary>
        public SensitiveContentAction action { get { return SensitiveContentAction.Mask; } }

        /// <summary>Finds every street address in the prompt.</summary>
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
