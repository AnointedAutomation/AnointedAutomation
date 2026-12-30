// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using Xunit;

namespace AnointedAutomation.A11yAudit.Tests
{
    /// <summary>
    /// Proves the #856 baseline fingerprint: ignores host and collapses selector whitespace so staging/prod share baselines.
    /// </summary>
    public class A11yBaselineFingerprintTests
    {
        /// <summary>Proves a different selector produces a different fingerprint.</summary>
        [Fact]
        public void Fingerprint_DifferentSelector_DifferentFingerprint()
        {
            A11yFinding one = Finding("html > body > img:nth-of-type(1)");
            A11yFinding two = Finding("html > body > img:nth-of-type(2)");

            Assert.NotEqual(A11yBaseline.Fingerprint(one), A11yBaseline.Fingerprint(two));
        }

        /// <summary>Proves fingerprints ignore host and normalize selector whitespace.</summary>
        [Fact]
        public void Fingerprint_IgnoresHostAndWhitespace()
        {
            A11yFinding staging = new A11yFinding(
                "img-alt",
                A11yStatus.Failed,
                A11yImpact.Critical,
                "https://staging.example.com/path?q=1",
                "html >  body   > img:nth-of-type(1)",
                "<img src=\"x.png\">",
                "Missing alt.",
                1,
                1,
                A11ySource.Native);
            A11yFinding prod = new A11yFinding(
                "img-alt",
                A11yStatus.Failed,
                A11yImpact.Critical,
                "https://www.example.com/path?q=1",
                "html > body > img:nth-of-type(1)",
                "<img src=\"x.png\">",
                "Missing alt.",
                9,
                3,
                A11ySource.Native);

            string a = A11yBaseline.Fingerprint(staging);
            string b = A11yBaseline.Fingerprint(prod);

            Assert.Equal(a, b);
            Assert.Matches("^[0-9a-f]{64}$", a);
        }

        /// <summary>Builds a finding with the given selector path.</summary>
        /// <param name="path">The selector path.</param>
        /// <returns>The finding.</returns>
        private static A11yFinding Finding(string path)
        {
            return new A11yFinding(
                "img-alt",
                A11yStatus.Failed,
                A11yImpact.Critical,
                "https://example.com/",
                path,
                "<img src=\"x.png\">",
                "Missing alt.",
                1,
                1,
                A11ySource.Native);
        }
    }
}
