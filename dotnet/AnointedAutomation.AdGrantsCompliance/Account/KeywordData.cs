// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;

namespace AnointedAutomation.AdGrantsCompliance
{

    /// <summary>One keyword of an ad group, with the Quality Score the export reports and how it matches.</summary>
    public sealed class KeywordData
    {
        /// <summary>Creates a keyword.</summary>
        /// <param name="Text">The keyword text. Not null or blank.</param>
        /// <param name="qualityScore">The Quality Score from 1 to 10, or 0 when the export has none. Above 10 is rejected.</param>
        /// <param name="impressions">The impressions of the keyword, or null when the export has none.</param>
        /// <param name="clicks">The clicks of the keyword, or null when the export has none.</param>
        /// <param name="MatchType">The match type as the export names it, or null when the export does not say.</param>
        /// <param name="status">The served state. A keyword the export reports as enabled is the default.</param>
        /// <exception cref="ArgumentException">The text is null or blank, or the score is outside 0 to 10.</exception>
        public KeywordData(
            string Text,
            int qualityScore,
            long? impressions,
            long? clicks,
            string? MatchType = null,
            EntityStatus status = EntityStatus.Enabled)
        {
            if (string.IsNullOrWhiteSpace(Text))
            {
                throw new ArgumentException("A keyword needs text.", nameof(Text));
            }
            if (qualityScore < 0 || qualityScore > 10)
            {
                throw new ArgumentException("A Quality Score is 1 to 10, or 0 when unknown.", nameof(qualityScore));
            }

            this.Text = Text;
            this.qualityScore = qualityScore;
            this.impressions = impressions;
            this.clicks = clicks;
            this.MatchType = string.IsNullOrWhiteSpace(MatchType) ? null : MatchType.Trim();
            this.status = status;
        }

        /// <summary>The clicks of the keyword, or null when the export has none.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(3)]
        public long? clicks { get; }

        /// <summary>The keyword click-through rate as a ratio, or null when the export gives no impressions or no clicks.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(4)]
        public decimal? ClickThroughRate
        {
            get
            {
                if (this.impressions == null || this.clicks == null || this.impressions == 0)
                {
                    return null;
                }

                return (decimal)this.clicks.Value / (decimal)this.impressions.Value;
            }
        }

        /// <summary>The impressions of the keyword, or null when the export has none.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(2)]
        public long? impressions { get; }

        /// <summary>True when the export reports the keyword as enabled.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(7)]
        public bool isEnabled { get { return this.status == EntityStatus.Enabled; } }

        /// <summary>True when the match type names a negative keyword, which serves no ad.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(8)]
        public bool IsNegativeMatchType
        {
            get
            {
                if (this.MatchType == null)
                {
                    return false;
                }

                return this.MatchType.IndexOf("Negative", StringComparison.OrdinalIgnoreCase) >= 0;
            }
        }

        /// <summary>The match type as the export names it, or null when the export does not say.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(5)]
        public string? MatchType { get; }

        /// <summary>The Quality Score from 1 to 10, or 0 when the export has none.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(1)]
        public int qualityScore { get; }

        /// <summary>The served state. The constructor defaults to <see cref="EntityStatus.Enabled"/>, and the importer sets Enabled, Paused or Removed from the status cell.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(6)]
        public EntityStatus status { get; }

        /// <summary>The keyword text.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(0)]
        public string Text { get; }
    }
}
