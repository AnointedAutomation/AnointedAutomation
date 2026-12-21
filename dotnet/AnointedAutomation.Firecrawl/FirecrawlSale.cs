// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

namespace AnointedAutomation.Firecrawl
{
    /// <summary>Original price before a sale.</summary>
    /// <param name="OriginalPrice">The price before the sale, when present.</param>
    public sealed record FirecrawlSale(FirecrawlPrice? OriginalPrice);
}
