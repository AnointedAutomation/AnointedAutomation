// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using Xunit;

namespace AnointedAutomation.WebCrawling.Tests
{
    public sealed class CrawlerPolicyTests
    {
        [Fact]
        public void AiCatalogContainsOnlyAiEntries()
        {
            CrawlerEntry[] entries = CrawlerCatalog.Ai();
            Assert.NotEmpty(entries);
            Assert.All(entries, entry => Assert.True(entry.IsAi));
        }

        [Fact]
        public void LoopbackIsBlocked()
        {
            Assert.True(HostGuard.IsBlockedAddress(System.Net.IPAddress.Loopback));
        }
    }
}
