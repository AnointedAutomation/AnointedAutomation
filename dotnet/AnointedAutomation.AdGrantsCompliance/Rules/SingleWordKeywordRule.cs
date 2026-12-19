// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;

namespace AnointedAutomation.AdGrantsCompliance.Rules
{
    /// <summary>
    /// Single-word keywords are not permitted, except the ten words the policy lists, the organization's own brand terms
    /// and approved medical conditions. Match-type punctuation, case and extra spaces do not change the verdict: the
    /// keyword and every allowed term are compared in their normalized form, so <c>[Volunteer]</c> is <c>volunteer</c>.
    /// A paused keyword or a negative keyword is not checked, because it cannot serve or spend.
    /// </summary>
    public sealed class SingleWordKeywordRule : AdGrantsRule
    {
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

            _allowed = new HashSet<string>(StringComparer.Ordinal);
            IReadOnlyList<string> exceptions = SingleKeywordExceptions.Words;
            for (int i = 0; i < exceptions.Count; i++)
            {
                _allowed.Add(exceptions[i]);
            }
            AddTerms(brandTerms, "a brand term");
            AddTerms(approvedMedicalTerms, "an approved medical term");
        }

        /// <summary>The documented single-word exceptions, in the order the policy lists them.</summary>
        public static IReadOnlyList<string> DocumentedExceptions
        {
            get { return SingleKeywordExceptions.Words; }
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
                    this.CollectFindings(campaign, adGroup, findings);
                }
            }

            return findings.AsReadOnly();
        }

        private void CollectFindings(CampaignData campaign, AdGroupData adGroup, List<AdGrantsFinding> findings)
        {
            for (int k = 0; k < adGroup.Keywords.Count; k++)
            {
                KeywordData keyword = adGroup.Keywords[k];
                this.AddFindingIfNotAllowed(keyword, campaign.Name, adGroup.Name, findings);
            }
        }

        private void AddFindingIfNotAllowed(KeywordData keyword, string campaignName, string adGroupName, List<AdGrantsFinding> findings)
        {
            if (!keyword.isEnabled || keyword.IsNegativeMatchType)
            {
                return;
            }

            string normalized = KeywordText.Normalize(keyword.Text);
            if (KeywordText.TokenCount(normalized) != 1 || _allowed.Contains(normalized))
            {
                return;
            }

            string message = "The single-word keyword '" + normalized + "' in campaign '" + campaignName
                + "', ad group '" + adGroupName + "' is not on the policy exception list or your configured"
                + " brand or medical terms. Replace it with a specific phrase of two or more words, or add it"
                + " to BrandTerms or ApprovedMedicalTerms if it is your organization's brand or an approved"
                + " medical condition.";
            findings.Add(Finding(AdGrantSeverity.Error, message, keyword.Text));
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
                _allowed.Add(KeywordText.Normalize(term));
            }
        }
    }
}
