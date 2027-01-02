// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;

namespace AnointedAutomation.AdGrantsCompliance
{

    /// <summary>One ad of an ad group.</summary>
    public sealed class AdData
    {
        /// <summary>Creates an ad.</summary>
        /// <param name="Id">The ad id from the export. Not null or blank.</param>
        /// <param name="type">The kind of ad. <see cref="AdType.Unknown"/> is rejected.</param>
        /// <param name="status">The served state. <see cref="AdStatus.Unknown"/> is rejected.</param>
        /// <exception cref="ArgumentException">The id is null or blank, or an enum is Unknown.</exception>
        public AdData(string Id, AdType type, AdStatus status)
        {
            if (string.IsNullOrWhiteSpace(Id))
            {
                throw new ArgumentException("An ad needs an id.", nameof(Id));
            }
            if (type == AdType.Unknown)
            {
                throw new ArgumentException("An ad needs a type.", nameof(type));
            }
            if (status == AdStatus.Unknown)
            {
                throw new ArgumentException("An ad needs a status.", nameof(status));
            }

            this.Id = Id;
            this.type = type;
            this.status = status;
        }

        /// <summary>The ad id from the export.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(0)]
        public string Id { get; }

        /// <summary>The served state.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(2)]
        public AdStatus status { get; }

        /// <summary>The kind of ad.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(1)]
        public AdType type { get; }
    }
}
