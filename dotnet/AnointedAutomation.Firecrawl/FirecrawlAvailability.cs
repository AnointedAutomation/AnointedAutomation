// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

namespace AnointedAutomation.Firecrawl
{
    /// <summary>Unknown stock is distinct from sold out.</summary>
    /// <param name="inStock">True when in stock, false when sold out, or null when unknown.</param>
    public sealed record FirecrawlAvailability(bool? inStock);
}
