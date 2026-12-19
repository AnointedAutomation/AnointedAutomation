// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

namespace AnointedAutomation.Firecrawl
{
    /// <summary>Structured product response with reported credit usage.</summary>
    /// <param name="Title">The product title.</param>
    /// <param name="Variants">The product variants.</param>
    /// <param name="creditsUsed">The credits reported in the response metadata.</param>
    public sealed record FirecrawlProductResult(string Title, FirecrawlVariant[] Variants, int creditsUsed);
}
