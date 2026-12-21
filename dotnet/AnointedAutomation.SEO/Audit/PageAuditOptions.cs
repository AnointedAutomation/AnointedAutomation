// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System.Collections.Generic;

namespace AnointedAutomation.SEO.Audit
{
    /// <summary>
    /// Which pages a multi-page audit reads and how it reads them. <see cref="Source"/> is required: an unset value
    /// throws instead of choosing a mode, and a value outside the stated ranges throws instead of being clamped.
    /// </summary>
    [System.Runtime.Serialization.DataContract]
    public sealed class PageAuditOptions
    {

        /// <summary>
        /// How many page requests may be in flight at once, 1 to 16. Default 4. A value outside that range is an error.
        /// </summary>
        public int Concurrency { get; set; } = 4;

        /// <summary>
        /// How many pages the audit reads, at most. Default 25; the hard ceiling is 500. A value outside 1 to 500
        /// is an error.
        /// </summary>
        public int MaxPages { get; set; } = 25;
        /// <summary>
        /// How many page requests may be in flight at once, 1 to 16. Default 4. A value outside that range is an error.
        /// </summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(3)]
        [System.Runtime.Serialization.DataMember(Order = 3)]
        public int Concurrency { get; set; } = 4;

        /// <summary>
        /// How many pages the audit reads, at most. Default 25; the hard ceiling is 500. A value outside 1 to 500
        /// is an error.
        /// </summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(2)]
        [System.Runtime.Serialization.DataMember(Order = 2)]
        public int MaxPages { get; set; } = 25;

        /// <summary>
        /// Where the URLs come from. Must be <see cref="PageSource.Sitemap"/> or <see cref="PageSource.List"/>.
        /// </summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(0)]
        [System.Runtime.Serialization.DataMember(Order = 0)]
        public PageSource? Source { get; set; }

        /// <summary>
        /// The absolute http or https URLs to audit, in order. Required when <see cref="Source"/> is
        /// <see cref="PageSource.List"/>; a URL on another host is reported and never fetched.
        /// </summary>
        [System.Text.Json.Serialization.JsonPropertyOrder(1)]
        [System.Runtime.Serialization.DataMember(Order = 1)]
        public IReadOnlyList<string>? Urls { get; set; }
    }
}
