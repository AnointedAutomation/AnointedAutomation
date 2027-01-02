// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

// Edited by Takeria Thompson
using System;
using System.Collections.Generic;

namespace AnointedAutomation.APIMiddleware.Security
{
    /// <summary>The format of a provider's published range list.</summary>
    public enum IpProviderFormat
    {
        /// <summary>One CIDR per line (Cloudflare ips-v4 and ips-v6).</summary>
        LineSeparated = 0,

        /// <summary>Fastly public-ip-list JSON: addresses and ipv6_addresses arrays.</summary>
        FastlyJson = 1,

        /// <summary>AWS ip-ranges.json filtered to service CLOUDFRONT.</summary>
        AwsCloudFrontJson = 2
    }
}
