// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Threading;
using System.Threading.Tasks;
using AnointedAutomation.A11yAudit.Crawl;
using Xunit;

namespace AnointedAutomation.A11yAudit.Tests
{
    /// <summary>
    /// Covers #996: a fetcher names the tool's own user agent by default and the caller's agent when one is given, so the
    /// CLI flag and the fixed default come from one place.
    /// </summary>
    public class FetcherAgentTests
    {
        /// <summary>Proves a fetcher without an argument reports the tool's own agent, so the default is unchanged.</summary>
        [Fact]
        public void DefaultConstructor_NamesTheToolAgent()
        {
            GuardedFetcher fetcher = new GuardedFetcher();

            Assert.Equal(GuardedFetcher.DefaultUserAgent, fetcher.userAgent);
            Assert.Contains("anointed-a11y-audit", fetcher.userAgent);
        }

        /// <summary>Proves a caller's agent reaches the fetcher, so a site can allowlist a trial run.</summary>
        [Fact]
        public void AgentConstructor_KeepsTheCallerAgent()
        {
            GuardedFetcher fetcher = new GuardedFetcher("anointed-a11y-trial/1.0 (+https://example.org)");

            Assert.Equal("anointed-a11y-trial/1.0 (+https://example.org)", fetcher.userAgent);
        }

        /// <summary>Proves a blank agent is refused when the fetcher is built, so no read goes out without one.</summary>
        [Fact]
        public void BlankAgent_ThrowsArgumentException()
        {
            ArgumentException error = Assert.Throws<ArgumentException>(() => new GuardedFetcher(" "));

            Assert.Equal("userAgent", error.ParamName);
        }

        /// <summary>Proves the injected transport keeps the caller's agent too, so both fetcher forms agree.</summary>
        [Fact]
        public void TransportConstructor_KeepsTheCallerAgent()
        {
            CrawlHttpHandler handler = (Uri uri, CancellationToken cancellationToken) =>
                Task.FromResult(new CrawlHttpResponse(200, "text/html", Array.Empty<byte>(), null));

            GuardedFetcher fetcher = new GuardedFetcher(
                handler,
                GuardedFetcher.DefaultTimeout,
                GuardedFetcher.DefaultMaxBytes,
                "anointed-a11y-trial/2.0");

            Assert.Equal("anointed-a11y-trial/2.0", fetcher.userAgent);
            Assert.Equal(GuardedFetcher.DefaultUserAgent, new GuardedFetcher(handler, GuardedFetcher.DefaultTimeout, GuardedFetcher.DefaultMaxBytes).userAgent);
        }
    }
}
