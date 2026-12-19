// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

namespace AnointedAutomation.Firecrawl
{
    /// <summary>A price in major units and its optional ISO currency.</summary>
    /// <param name="amount">The price in major units.</param>
    /// <param name="Currency">The ISO currency code, when present.</param>
    public sealed record FirecrawlPrice(decimal amount, string? Currency);
}
