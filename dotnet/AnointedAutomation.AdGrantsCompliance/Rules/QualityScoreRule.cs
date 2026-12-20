// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Globalization;

namespace AnointedAutomation.AdGrantsCompliance.Rules
{
    /// <summary>
    /// Keywords with a Quality Score at or below the threshold are not permitted. The compliance guide's prose names
    /// Quality Score 1 and 2, while its automated-rule text says above 3, so the threshold is an option and the rule is
    /// marked unconfirmed. A keyword whose export has no score is not reported, and a paused or negative keyword is not
    /// checked, because it cannot serve or spend.
    /// </summary>
    public sealed class QualityScoreRule : AdGrantsRule
    {
        private readonly int _threshold;

        /// <summary>Creates the rule.</summary>
        /// <param name="qualityScoreThreshold">The highest Quality Score the rule reports, from 1 to 10. The policy default is 2.</param>
        /// <exception cref="ArgumentException">The threshold is outside 1 to 10.</exception>
        public QualityScoreRule(int qualityScoreThreshold)
            : base(
                "quality-score",
                "Keywords with a Quality Score of 1 or 2 are not permitted",
                AdGrantSeverity.Error,
                PolicySources.ComplianceGuide,
                FindingConfidence.Unconfirmed,
                "The guide says a keyword with a Quality Score of 1 or 2 is not permitted.",
                "A low Quality Score means the ad and the landing page do not answer the search, and the grant buys fewer clicks.")
        {
            if (qualityScoreThreshold < 1 || qualityScoreThreshold > 10)
            {
                throw new ArgumentException("A Quality Score threshold is 1 to 10.", nameof(qualityScoreThreshold));
            }

            _threshold = qualityScoreThreshold;
        }

        /// <summary>The highest Quality Score the rule reports.</summary>
        public int qualityScoreThreshold { get { return _threshold; } }

        /// <summary>Reports every keyword at or below the threshold.</summary>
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
                        if (!IsReportable(keyword, _threshold))
                        {
                            continue;
                        }

                        string message = "The keyword '" + keyword.Text + "' in campaign '" + campaign.Name
                            + "', ad group '" + adGroup.Name + "' has Quality Score "
                            + keyword.qualityScore.ToString(CultureInfo.InvariantCulture)
                            + ", at or below the configured threshold of " + _threshold.ToString(CultureInfo.InvariantCulture)
                            + ". The compliance guide's prose disallows 1 and 2; its automated-rule text says above 3."
                            + " Pause or remove this keyword, or improve its ad and landing page relevance.";
                        findings.Add(Finding(AdGrantSeverity.Error, message, keyword.Text));
                    }
                }
            }

            return findings.AsReadOnly();
        }

        private static bool IsReportable(KeywordData keyword, int threshold)
        {
            if (!keyword.isEnabled || keyword.IsNegativeMatchType)
            {
                return false;
            }
            if (keyword.qualityScore < 1 || keyword.qualityScore > threshold)
            {
                return false;
            }

            return true;
        }
    }
}
