// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;

namespace AnointedAutomation.AiUseGuard.Detectors
{
    /// <summary>
    /// Finds US Social Security numbers in the <c>123-45-6789</c> form and rejects the groups the Social Security
    /// Administration never issues, so a date or a part number is less likely to be masked by mistake.
    /// </summary>
    public sealed class SocialSecurityNumberDetector : IPiiDetector
    {
        /// <summary>The pattern of a number, split into its three groups.</summary>
        private static readonly Regex NumberPattern = new Regex(
            @"(?<!\d)(?<area>\d{3})-(?<group>\d{2})-(?<serial>\d{4})(?!\d)",
            RegexOptions.CultureInvariant);

        /// <summary>Creates the detector.</summary>
        public SocialSecurityNumberDetector()
        {
        }

        /// <summary>The stable detector id.</summary>
        public string Id { get { return "ssn"; } }

        /// <summary>The category of every match.</summary>
        public RedactionCategory category { get { return RedactionCategory.SocialSecurityNumber; } }

        /// <summary>Finds every valid Social Security number in the prompt.</summary>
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
                string area = match.Groups["area"].Value;
                string group = match.Groups["group"].Value;
                string serial = match.Groups["serial"].Value;
                if (!IsIssued(area, group, serial))
                {
                    continue;
                }

                matches.Add(new RedactionMatch(Id, category, match.Index, match.Length, match.Value));
            }

            return matches.AsReadOnly();
        }

        /// <summary>Tells whether the three groups can be an issued number.</summary>
        /// <param name="area">The first three digits.</param>
        /// <param name="group">The middle two digits.</param>
        /// <param name="serial">The last four digits.</param>
        /// <returns>False for 000, 666 or 9xx area numbers, a 00 group or a 0000 serial.</returns>
        private static bool IsIssued(string area, string group, string serial)
        {
            if (string.Equals(area, "000", StringComparison.Ordinal)
                || string.Equals(area, "666", StringComparison.Ordinal)
                || area[0] == '9')
            {
                return false;
            }

            if (string.Equals(group, "00", StringComparison.Ordinal))
            {
                return false;
            }

            return !string.Equals(serial, "0000", StringComparison.Ordinal);
        }
    }
}
