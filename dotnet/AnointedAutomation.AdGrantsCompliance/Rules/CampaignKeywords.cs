// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System.Collections.Generic;

namespace AnointedAutomation.AdGrantsCompliance.Rules
{
    internal static class CampaignKeywords
    {
        internal static IEnumerable<(CampaignData Campaign, AdGroupData Group, KeywordData Keyword)> Enumerate(AccountSnapshot snapshot)
        {
            for (int i = 0; i < snapshot.Campaigns.Count; i++)
            {
                CampaignData campaign = snapshot.Campaigns[i];
                for (int j = 0; j < campaign.AdGroups.Count; j++)
                {
                    AdGroupData adGroup = campaign.AdGroups[j];
                    for (int k = 0; k < adGroup.Keywords.Count; k++)
                    {
                        yield return (campaign, adGroup, adGroup.Keywords[k]);
                    }
                }
            }
        }
    }
}
