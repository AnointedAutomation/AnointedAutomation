// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;

namespace AnointedAutomation.AdGrantsCompliance
{

    /// <summary>
    /// One sitelink asset, at account level or in one campaign. Two assets are the same when their text and their final
    /// URL match after the text is trimmed and lowercased and the URL is trimmed.
    /// </summary>
    public sealed class SitelinkAsset
    {
        /// <summary>Creates a sitelink asset.</summary>
        /// <param name="Text">The asset text, for example <c>Donate today</c>. Not null or blank.</param>
        /// <param name="FinalUrl">The landing page as an absolute web address. Not null or blank.</param>
        /// <param name="status">The served state. <see cref="EntityStatus.Unknown"/> is rejected.</param>
        /// <param name="campaignName">The campaign the asset belongs to, or null for an account level asset.</param>
        /// <exception cref="ArgumentException">A string is null or blank, the URL is not an absolute web address, or the status is Unknown.</exception>
        public SitelinkAsset(string Text, string FinalUrl, EntityStatus status, string? campaignName)
        {
            if (string.IsNullOrWhiteSpace(Text))
            {
                throw new ArgumentException("A sitelink asset needs text.", nameof(Text));
            }
            if (string.IsNullOrWhiteSpace(FinalUrl))
            {
                throw new ArgumentException("A sitelink asset needs a final URL.", nameof(FinalUrl));
            }
            if (!IsWebAddress(FinalUrl))
            {
                throw new ArgumentException("A sitelink final URL is an absolute web address.", nameof(FinalUrl));
            }
            if (status == EntityStatus.Unknown)
            {
                throw new ArgumentException("A sitelink asset needs a status.", nameof(status));
            }

            this.Text = Text;
            this.FinalUrl = FinalUrl;
            this.status = status;
            this.campaignName = string.IsNullOrWhiteSpace(campaignName) ? null : campaignName;
        }

        /// <summary>The campaign the asset belongs to, or null for an account level asset.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(3)]
        public string? campaignName { get; }

        /// <summary>The landing page.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(1)]
        public string FinalUrl { get; }

        /// <summary>The served state.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(2)]
        public EntityStatus status { get; }

        /// <summary>The asset text.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(0)]
        public string Text { get; }

        /// <summary>Tells whether a text is an absolute web address with the http or https scheme.</summary>
        /// <param name="text">The URL text.</param>
        /// <returns>True when the text parses as an absolute web address.</returns>
        internal static bool IsWebAddress(string text)
        {
            if (string.IsNullOrWhiteSpace(text))
            {
                return false;
            }

            Uri? uri;
            if (!Uri.TryCreate(text, UriKind.Absolute, out uri) || uri == null)
            {
                return false;
            }

            return string.Equals(uri.Scheme, Uri.UriSchemeHttp, StringComparison.OrdinalIgnoreCase)
                || string.Equals(uri.Scheme, Uri.UriSchemeHttps, StringComparison.OrdinalIgnoreCase);
        }
    }
}
