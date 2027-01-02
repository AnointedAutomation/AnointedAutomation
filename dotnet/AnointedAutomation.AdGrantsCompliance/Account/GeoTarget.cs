// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;

namespace AnointedAutomation.AdGrantsCompliance
{

    /// <summary>One location target of a campaign.</summary>
    public sealed class GeoTarget
    {
        /// <summary>Creates a location target.</summary>
        /// <param name="Name">The target as the export names it, for example <c>Denver</c>. Not null or blank.</param>
        /// <param name="specificity">How specific the target is. <see cref="GeoSpecificity.Unknown"/> means the export does not say.</param>
        /// <param name="excluded">True when the campaign excludes the location instead of targeting it.</param>
        /// <exception cref="ArgumentException">The name is null or blank.</exception>
        public GeoTarget(string Name, GeoSpecificity specificity, bool excluded = false)
        {
            if (string.IsNullOrWhiteSpace(Name))
            {
                throw new ArgumentException("A location target needs a name.", nameof(Name));
            }

            this.Name = Name;
            this.specificity = specificity;
            this.excluded = excluded;
        }

        /// <summary>True when the campaign excludes the location instead of targeting it.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(2)]
        public bool excluded { get; }

        /// <summary>The target as the export names it.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(0)]
        public string Name { get; }

        /// <summary>How specific the target is, or <see cref="GeoSpecificity.Unknown"/> when the export does not say.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(1)]
        public GeoSpecificity specificity { get; }
    }
}
