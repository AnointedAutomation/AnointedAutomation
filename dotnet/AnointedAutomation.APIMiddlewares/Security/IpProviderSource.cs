// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

// Edited by Takeria Thompson
using System;
using System.Collections.Generic;

namespace AnointedAutomation.APIMiddleware.Security
{

    /// <summary>Where a provider publishes its ranges.</summary>
    public sealed class IpProviderSource
    {
        /// <summary>Initializes a new instance of the <see cref="IpProviderSource"/> class.</summary>
        /// <param name="name">The preset name.</param>
        /// <param name="urls">The official URLs.</param>
        /// <param name="format">The published format.</param>
        public IpProviderSource(string name, IReadOnlyList<string> urls, IpProviderFormat format)
        {
            ArgumentNullException.ThrowIfNull(name);
            ArgumentNullException.ThrowIfNull(urls);
            Name = name;
            Urls = urls;
            Format = format;
        }

        /// <summary>Gets the published format.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(2)]
        public IpProviderFormat Format { get; }

        /// <summary>Gets the preset name.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(0)]
        public string Name { get; }

        /// <summary>Gets the official URLs the ranges are published at.</summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(1)]
        public IReadOnlyList<string> Urls { get; }
    }
}
