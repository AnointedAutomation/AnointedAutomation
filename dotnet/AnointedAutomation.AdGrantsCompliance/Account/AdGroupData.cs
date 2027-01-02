// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;

namespace AnointedAutomation.AdGrantsCompliance
{

    /// <summary>One ad group with its ads and keywords.</summary>
    public sealed class AdGroupData
    {
        /// <summary>Creates an ad group.</summary>
        /// <param name="Id">The ad group id from the export. Not null or blank.</param>
        /// <param name="Name">The ad group name. Not null or blank.</param>
        /// <param name="Ads">The ads of the ad group. Not null.</param>
        /// <param name="Keywords">The keywords of the ad group. Not null.</param>
        /// <param name="status">The served state, or <see cref="EntityStatus.Unknown"/> when the export does not say.</param>
        /// <exception cref="ArgumentException">A string is null or blank.</exception>
        /// <exception cref="ArgumentNullException">A list is null.</exception>
        public AdGroupData(
            string Id,
            string Name,
            IReadOnlyList<AdData> Ads,
            IReadOnlyList<KeywordData> Keywords,
            EntityStatus status = EntityStatus.Unknown)
        {
            if (string.IsNullOrWhiteSpace(Id))
            {
                throw new ArgumentException("An ad group needs an id.", nameof(Id));
            }
            if (string.IsNullOrWhiteSpace(Name))
            {
                throw new ArgumentException("An ad group needs a name.", nameof(Name));
            }
            if (Ads == null)
            {
                throw new ArgumentNullException(nameof(Ads));
            }
            if (Keywords == null)
            {
                throw new ArgumentNullException(nameof(Keywords));
            }

            this.Id = Id;
            this.Name = Name;
            this.Ads = Ads;
            this.Keywords = Keywords;
            this.status = status;
        }

        /// <summary>The ads of the ad group.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(4)]
        public IReadOnlyList<AdData> Ads { get; }

        /// <summary>True when the ad group holds an enabled responsive search ad.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(6)]
        public bool HasEnabledResponsiveSearchAd
        {
            get
            {
                for (int i = 0; i < this.Ads.Count; i++)
                {
                    if (this.Ads[i].type == AdType.ResponsiveSearch && this.Ads[i].status == AdStatus.Enabled)
                    {
                        return true;
                    }
                }
                return false;
            }
        }

        /// <summary>The ad group id from the export.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(2)]
        public string Id { get; }

        /// <summary>True when the export reports the ad group as enabled.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(1)]
        public bool isEnabled { get { return this.status == EntityStatus.Enabled; } }

        /// <summary>The keywords of the ad group.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(5)]
        public IReadOnlyList<KeywordData> Keywords { get; }

        /// <summary>The ad group name.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(3)]
        public string Name { get; }

        /// <summary>The served state, or <see cref="EntityStatus.Unknown"/> when the export does not say.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(0)]
        public EntityStatus status { get; }

        /// <summary>Counts the ads that can serve.</summary>
        /// <returns>The number of enabled ads.</returns>
        public int EnabledAdCount()
        {
            int count = 0;
            for (int i = 0; i < this.Ads.Count; i++)
            {
                if (this.Ads[i].status == AdStatus.Enabled)
                {
                    count++;
                }
            }
            return count;
        }
    }
}
