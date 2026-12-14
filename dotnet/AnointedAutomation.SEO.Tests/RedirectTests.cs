// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using AnointedAutomation.SEO.Redirects;
using Xunit;

namespace AnointedAutomation.SEO.Tests
{
    /// <summary>Covers #696: the redirect map and canonical URL rules.</summary>
    public class RedirectTests
    {
        [Fact]
        public void ExactRuleApplies()
        {
            RedirectTable table = new RedirectTable().Add("/old", "/new");

            RedirectResult result = table.Apply("/old");

            Assert.True(result.applies);
            Assert.Equal("/new", result.Location);
            Assert.Equal(301, result.statusCode);
            Assert.False(result.loop);
        }

        [Fact]
        public void MethodPreservingStatusIsKept()
        {
            RedirectTable table = new RedirectTable().Add("/old", "/new", 308);

            RedirectResult result = table.Apply("/old");

            Assert.Equal(308, result.statusCode);
        }

        [Fact]
        public void QueryAndTrailingSlashAreIgnoredForMatching()
        {
            RedirectTable table = new RedirectTable().Add("/old/", "/new");

            RedirectResult result = table.Apply("/old?utm_source=mail");

            Assert.True(result.applies);
            Assert.Equal("/new", result.Location);
        }

        [Fact]
        public void ChainCollapsesToTheFinalTarget()
        {
            RedirectTable table = new RedirectTable()
                .Add("/a", "/b")
                .Add("/b", "/c");

            RedirectResult result = table.Apply("/a");

            Assert.True(result.applies);
            Assert.Equal("/c", result.Location);
            Assert.Equal(new[] { "/a", "/b" }, result.Chain);
            Assert.False(result.loop);
        }

        [Fact]
        public void LoopIsDetected()
        {
            RedirectTable table = new RedirectTable()
                .Add("/a", "/b")
                .Add("/b", "/a");

            RedirectResult result = table.Apply("/a");

            Assert.True(result.loop);
            Assert.Contains("/a", result.Chain);
        }

        [Fact]
        public void WildcardCarriesTheRemainder()
        {
            RedirectTable table = new RedirectTable().Add("/old/*", "/new/*");

            RedirectResult result = table.Apply("/old/products/shoe");

            Assert.True(result.applies);
            Assert.Equal("/new/products/shoe", result.Location);
        }

        [Fact]
        public void UnmatchedPathDoesNotApply()
        {
            RedirectTable table = new RedirectTable().Add("/old", "/new");

            RedirectResult result = table.Apply("/other");

            Assert.False(result.applies);
            Assert.Null(result.Location);
            Assert.Equal(0, result.statusCode);
        }

        [Fact]
        public void DuplicateSourceIsRejected()
        {
            RedirectTable table = new RedirectTable().Add("/old", "/new");

            Assert.Throws<ArgumentException>(() => table.Add("/old/", "/other"));
        }

        [Fact]
        public void InvalidStatusIsRejected()
        {
            Assert.Throws<ArgumentException>(() => new RedirectRule("/old", "/new", 302));
        }

        [Fact]
        public void SelfRedirectIsRejected()
        {
            Assert.Throws<ArgumentException>(() => new RedirectRule("/old", "/old"));
        }

        [Theory]
        [InlineData("//evil.com")]
        [InlineData("/\\evil.com")]
        [InlineData("\\evil.com")]
        public void SchemeRelativeTargetsAreRejected(string target)
        {
            Assert.Throws<ArgumentException>(() => new RedirectRule("/old", target));
        }

        [Fact]
        public void WildcardRemainderCannotEscapeTheOrigin()
        {
            RedirectTable table = new RedirectTable().Add("/old/*", "/*");

            RedirectResult result = table.Apply("/old///evil.com");

            Assert.True(result.applies);
            Assert.Equal("/evil.com", result.Location);
        }

        [Fact]
        public void CanonicalPathCollapsesLeadingSlashesAndBackslashes()
        {
            Assert.Equal("/evil.com", CanonicalUrl.NormalizePath("//evil.com/"));
            Assert.Equal("/evil.com", CanonicalUrl.NormalizePath("/\\evil.com/"));
        }

        [Fact]
        public void EngineCannotBuildASchemeRelativeLocation()
        {
            RedirectEngine engine = new RedirectEngine(new RedirectTable().Add("/old/*", "/*"), new Uri("https://example.com"));

            RedirectResult result = engine.Evaluate("/old//evil.com");

            Assert.Equal("https://example.com/evil.com", result.Location);
        }

        [Fact]
        public void CanonicalUrlLowercasesHostAndDropsTracking()
        {
            string canonical = CanonicalUrl.Normalize("https://Example.COM:443/Path/?utm_source=mail&b=2&a=1#top");

            Assert.Equal("https://example.com/Path?a=1&b=2", canonical);
        }

        /// <summary>
        /// Proves an absolute URL with an empty path is normalized as the root path, so
        /// <c>https://example.com</c> and <c>https://example.com/</c> have one canonical spelling.
        /// </summary>
        [Fact]
        public void CanonicalUrlTreatsAMissingPathAsTheRoot()
        {
            Assert.Equal("https://example.com/", CanonicalUrl.Normalize("https://example.com"));
            Assert.Equal(CanonicalUrl.Normalize("https://example.com/"), CanonicalUrl.Normalize("https://example.com"));
        }

        [Fact]
        public void CanonicalPathHandlesTrailingSlashAndQuery()
        {
            string canonical = CanonicalUrl.NormalizePath("/Shop/Shoe/?utm_source=x&b=2&a=1");

            Assert.Equal("/Shop/Shoe?a=1&b=2", canonical);
        }

        [Fact]
        public void CanonicalPathCanAddATrailingSlash()
        {
            CanonicalOptions options = new CanonicalOptions { trailingSlash = TrailingSlashMode.Add };

            Assert.Equal("/shop/", CanonicalUrl.NormalizePath("/shop", options));
        }

        [Fact]
        public void TrackingParametersAreRecognised()
        {
            Assert.True(CanonicalUrl.IsTrackingParameter("utm_campaign"));
            Assert.True(CanonicalUrl.IsTrackingParameter("fbclid"));
            Assert.False(CanonicalUrl.IsTrackingParameter("page"));
        }

        [Fact]
        public void KeptParametersSurviveRemoval()
        {
            CanonicalOptions options = new CanonicalOptions();
            options.keepQueryParameters = new System.Collections.Generic.HashSet<string> { "utm_source" };

            Assert.Equal("/page?utm_source=mail", CanonicalUrl.NormalizePath("/page?utm_source=mail&fbclid=1", options));
        }

        [Fact]
        public void EngineResolvesAgainstTheOrigin()
        {
            RedirectEngine engine = new RedirectEngine(new RedirectTable().Add("/old", "/new"), new Uri("https://example.com"));

            RedirectResult result = engine.Evaluate("/old");

            Assert.Equal("https://example.com/new", result.Location);
        }

        [Fact]
        public void NonCanonicalPathIsDetected()
        {
            bool nonCanonical = RedirectEngine.IsNonCanonical("/x/?utm_source=mail", out string canonical);

            Assert.True(nonCanonical);
            Assert.Equal("/x", canonical);
        }

        [Fact]
        public void ValidateFindsLoopsAndChainsAcrossTheWholeTable()
        {
            RedirectTable table = new RedirectTable()
                .Add("/a", "/b")
                .Add("/b", "/c")
                .Add("/x", "/y")
                .Add("/y", "/x");

            SeoReport report = table.Validate();

            Assert.False(report.Passed);
            Assert.Contains(report.Findings, finding => string.Equals(finding.Code, "redirect.chain", StringComparison.Ordinal) && finding.Severity == SeoSeverity.Warning);
            Assert.Contains(report.Findings, finding => string.Equals(finding.Code, "redirect.loop", StringComparison.Ordinal) && finding.Severity == SeoSeverity.Error);
        }

        [Fact]
        public void CanonicalUrlCanLowercaseThePath()
        {
            CanonicalOptions options = new CanonicalOptions { lowercasePath = true };

            Assert.Equal("https://example.com/shop/shoe", CanonicalUrl.Normalize("https://Example.com/Shop/Shoe", options));
        }

        [Fact]
        public void CanonicalPathIsNotFlagged()
        {
            bool nonCanonical = RedirectEngine.IsNonCanonical("/x?a=1", out string canonical);

            Assert.False(nonCanonical);
            Assert.Equal("/x?a=1", canonical);
        }
    }
}
