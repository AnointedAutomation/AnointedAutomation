// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;

namespace AnointedAutomation.AdGrantsCompliance.Rules
{
    /// <summary>
    /// Single-word keywords are not permitted, except the words the policy lists, the organization's own brand terms
    /// and approved medical conditions. A keyword is single-word when it holds no whitespace after trimming.
    /// </summary>
    public sealed class SingleWordKeywordRule : AdGrantsRule
    {
        /// <summary>The words the single keyword policy allows on their own.</summary>
        private static readonly string[] DocumentedWords =
        {
            "charity",
            "charities",
            "donate",
            "donation",
            "ngo",
            "ngos",
            "nonprofit",
            "nonprofits",
            "volunteer",
            "volunteering",
        };

        private readonly HashSet<string> _allowed;

        /// <summary>Creates the rule.</summary>
        /// <param name="brandTerms">The organization's own brand terms, allowed as single-word keywords. Not null.</param>
        /// <param name="approvedMedicalTerms">Approved medical condition terms, allowed as single-word keywords. Not null.</param>
        /// <exception cref="ArgumentNullException">A list is null.</exception>
        /// <exception cref="ArgumentException">A term is blank.</exception>
        public SingleWordKeywordRule(IReadOnlyList<string> brandTerms, IReadOnlyList<string> approvedMedicalTerms)
            : base(
                "single-word-keyword",
                "Single-word keywords are not permitted except the documented exceptions",
                AdGrantSeverity.Error,
                PolicySources.SingleWordKeywords,
                FindingConfidence.Confirmed,
                "Keywords need more than one word, except the words the single keyword policy names.",
                "A one-word keyword is too broad to show the right message, so the grant pays for searches the organization cannot serve.")
        {
            if (brandTerms == null)
            {
                throw new ArgumentNullException(nameof(brandTerms));
            }
            if (approvedMedicalTerms == null)
            {
                throw new ArgumentNullException(nameof(approvedMedicalTerms));
            }

            _allowed = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            for (int i = 0; i < DocumentedWords.Length; i++)
            {
                _allowed.Add(DocumentedWords[i]);
            }
            AddTerms(brandTerms, "a brand term");
            AddTerms(approvedMedicalTerms, "an approved medical term");
        }

        /// <summary>The documented single-word exceptions, in the order the policy lists them.</summary>
        public static IReadOnlyList<string> DocumentedExceptions
        {
            get { return Array.AsReadOnly(DocumentedWords); }
        }

        /// <summary>Reports every single-word keyword that is not an allowed exception.</summary>
        /// <param name="snapshot">The exported account. Not null.</param>
        /// <returns>One finding per keyword, in export order.</returns>
        /// <exception cref="ArgumentNullException">The snapshot is null.</exception>
        public override IReadOnlyList<AdGrantsFinding> Evaluate(AccountSnapshot snapshot)
        {
            RequireSnapshot(snapshot);
            List<AdGrantsFinding> findings = new List<AdGrantsFinding>();
            for (int i = 0; i < snapshot.Campaigns.Count; i++)
            {
                CampaignData campaign = snapshot.Campaigns[i];
                for (int j = 0; j < campaign.AdGroups.Count; j++)
                {
                    AdGroupData adGroup = campaign.AdGroups[j];
                    for (int k = 0; k < adGroup.Keywords.Count; k++)
                    {
                        KeywordData keyword = adGroup.Keywords[k];
                        string text = keyword.Text.Trim();
                        if (!IsSingleWord(text) || _allowed.Contains(text))
                        {
                            continue;
                        }

                        string message = "The single-word keyword '" + text + "' in campaign '" + campaign.Name
                            + "' is not one of the documented exceptions. Make it a phrase of two or more words, or"
                            + " pause it.";
                        findings.Add(Finding(AdGrantSeverity.Error, message, text));
                    }
                }
            }

            return findings.AsReadOnly();
        }

        /// <summary>True when the text has no whitespace inside it.</summary>
        /// <param name="text">The keyword text, trimmed. Not null.</param>
        /// <returns>True when the text is one word.</returns>
        private static bool IsSingleWord(string text)
        {
            for (int i = 0; i < text.Length; i++)
            {
                if (char.IsWhiteSpace(text[i]))
                {
                    return false;
                }
            }

            return true;
        }

        private void AddTerms(IReadOnlyList<string> terms, string what)
        {
            for (int i = 0; i < terms.Count; i++)
            {
                string term = terms[i];
                if (string.IsNullOrWhiteSpace(term))
                {
                    throw new ArgumentException("A term list holds " + what + " that is blank.");
                }
                _allowed.Add(term.Trim());
            }
        }
    }
}
