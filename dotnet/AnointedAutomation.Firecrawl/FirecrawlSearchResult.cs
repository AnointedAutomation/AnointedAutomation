// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

namespace AnointedAutomation.Firecrawl
{
    /// <summary>One Firecrawl web search result.</summary>
    /// <param name="Url">The result URL.</param>
    /// <param name="Title">The page title, empty when Firecrawl returned none.</param>
    /// <param name="Description">The result snippet, when returned.</param>
    /// <param name="Markdown">The page as markdown, when markdown scraping was requested and succeeded.</param>
    public sealed record FirecrawlSearchResult(string Url, string Title, string? Description, string? Markdown);
}
