// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;

namespace AnointedAutomation.AdGrantsCompliance
{

    /// <summary>One campaign with its location targeting and ad groups.</summary>
    public sealed class CampaignData
    {
        /// <summary>Creates a campaign.</summary>
        /// <param name="Id">The campaign id from the export. Not null or blank.</param>
        /// <param name="Name">The campaign name. Not null or blank.</param>
        /// <param name="geoSetting">How the campaign targets locations. <see cref="GeoSetting.Unknown"/> means the export does not say.</param>
        /// <param name="GeoTargets">The location targets. Not null.</param>
        /// <param name="AdGroups">The ad groups. Not null.</param>
        /// <param name="status">The served state, or <see cref="EntityStatus.Unknown"/> when the export does not say.</param>
        /// <param name="type">The campaign type, or <see cref="CampaignType.Unknown"/> when the export does not say.</param>
        /// <exception cref="ArgumentException">A string is null or blank.</exception>
        /// <exception cref="ArgumentNullException">A list is null.</exception>
        public CampaignData(
            string Id,
            string Name,
            GeoSetting geoSetting,
            IReadOnlyList<GeoTarget> GeoTargets,
            IReadOnlyList<AdGroupData> AdGroups,
            EntityStatus status,
            CampaignType type)
        {
            if (string.IsNullOrWhiteSpace(Id))
            {
                throw new ArgumentException("A campaign needs an id.", nameof(Id));
            }
            if (string.IsNullOrWhiteSpace(Name))
            {
                throw new ArgumentException("A campaign needs a name.", nameof(Name));
            }
            if (GeoTargets == null)
            {
                throw new ArgumentNullException(nameof(GeoTargets));
            }
            if (AdGroups == null)
            {
                throw new ArgumentNullException(nameof(AdGroups));
            }

            this.Id = Id;
            this.Name = Name;
            this.geoSetting = geoSetting;
            this.GeoTargets = GeoTargets;
            this.AdGroups = AdGroups;
            this.status = status;
            this.type = type;
        }

        /// <summary>The ad groups.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(7)]
        public IReadOnlyList<AdGroupData> AdGroups { get; }

        /// <summary>How the campaign targets locations.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(5)]
        public GeoSetting geoSetting { get; }

        /// <summary>The location targets.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(6)]
        public IReadOnlyList<GeoTarget> GeoTargets { get; }

        /// <summary>The campaign id from the export.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(3)]
        public string Id { get; }

        /// <summary>True when the export reports the campaign as enabled.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(1)]
        public bool isEnabled { get { return this.status == EntityStatus.Enabled; } }

        /// <summary>The campaign name.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(4)]
        public string Name { get; }

        /// <summary>The served state, or <see cref="EntityStatus.Unknown"/> when the export does not say.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(0)]
        public EntityStatus status { get; }

        /// <summary>The campaign type, or <see cref="CampaignType.Unknown"/> when the export does not say.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(2)]
        public CampaignType type { get; }
    }
}
