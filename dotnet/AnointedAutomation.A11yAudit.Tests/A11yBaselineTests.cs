// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.IO;
using AnointedAutomation.A11yAudit;
using Xunit;

namespace AnointedAutomation.A11yAudit.Tests
{
    /// <summary>
    /// Covers #856: the fingerprint baseline. A baseline names each accepted finding by rule, page path and selector, so a
    /// new problem fails the gate and an accepted one does not, and two runs write the same bytes.
    /// </summary>
    public class A11yBaselineTests
    {
        /// <summary>Proves a fingerprint ignores the host and the extra spaces of a selector, so staging and production share one baseline.</summary>
        [Fact]
        public void Fingerprint_IgnoresHostAndWhitespace()
        {
            A11yFinding staging = Finding("https://staging.example.com/about?x=1", "html >  body   >   img");
            A11yFinding production = Finding("https://www.example.com/about?x=1", "html > body > img");
            A11yFinding otherQuery = Finding("https://www.example.com/about?x=2", "html > body > img");
            A11yFinding otherSnippet = new A11yFinding(
                "img-alt",
                A11yStatus.Failed,
                A11yImpact.Critical,
                "https://www.example.com/about?x=1",
                "html > body > img",
                "<img src=\"other.png\">",
                "This image has no alt text.",
                2,
                1,
                A11ySource.Native);

            Assert.Equal(A11yBaseline.Fingerprint(staging), A11yBaseline.Fingerprint(production));
            Assert.NotEqual(A11yBaseline.Fingerprint(production), A11yBaseline.Fingerprint(otherQuery));
            Assert.NotEqual(A11yBaseline.Fingerprint(production), A11yBaseline.Fingerprint(otherSnippet));
            Assert.Equal(64, A11yBaseline.Fingerprint(production).Length);
        }

        /// <summary>Proves a written baseline is sorted, unique and stable, so a second run writes the same bytes.</summary>
        [Fact]
        public void WriteBaseline_IsSortedUniqueAndStable()
        {
            string directory = NewDirectory();
            string path = Path.Combine(directory, "baseline.json");
            try
            {
                A11yBaseline.Write(path, BuildSite());
                string first = File.ReadAllText(path);
                A11yBaseline.Write(path, BuildSite());
                string second = File.ReadAllText(path);

                Assert.Equal(first, second);
                Assert.Contains("\"tool\": \"anointed-a11y\"", first, StringComparison.Ordinal);
                A11yBaseline reloaded = A11yBaseline.Load(path);
                Assert.Equal(2, reloaded.Count);

                List<string> fingerprints = ReadFingerprints(first);
                Assert.Equal(2, fingerprints.Count);
                Assert.Equal(new[] { fingerprints[0], fingerprints[1] }, Sorted(fingerprints));
            }
            finally
            {
                Directory.Delete(directory, true);
            }
        }

        /// <summary>Proves an accepted finding is not new and a problem the file does not hold is, so the gate counts only new work.</summary>
        [Fact]
        public void NewFindings_ListsOnlyTheOnesTheBaselineDoesNotAccept()
        {
            A11ySiteResult accepted = BuildSite();
            A11yBaseline baseline = A11yBaseline.FromResult(accepted);
            A11ySiteResult changed = WithExtraFinding(accepted);

            IReadOnlyList<A11yFinding> newFindings = baseline.NewFindings(changed);

            Assert.Single(newFindings);
            Assert.Equal("img-alt", newFindings[0].RuleId);
            Assert.Equal(4, newFindings[0].line);
        }

        /// <summary>Proves a page URL that is not absolute is refused, because a fingerprint needs a page path.</summary>
        [Fact]
        public void Fingerprint_RelativePage_Throws()
        {
            Assert.Throws<ArgumentException>(() => A11yBaseline.Fingerprint(Finding("about.html", "html > body > img")));
        }

        /// <summary>Builds a finding on one page with one selector.</summary>
        /// <param name="pageUrl">The page URL.</param>
        /// <param name="path">The selector.</param>
        /// <returns>The finding.</returns>
        private static A11yFinding Finding(string pageUrl, string path)
        {
            return new A11yFinding(
                "img-alt",
                A11yStatus.Failed,
                A11yImpact.Critical,
                pageUrl,
                path,
                "<img src=\"a.png\">",
                "This image has no alt text.",
                2,
                1,
                A11ySource.Native);
        }

        /// <summary>Builds a run of two pages with two critical findings.</summary>
        /// <returns>The site result.</returns>
        private static A11ySiteResult BuildSite()
        {
            List<A11yPageResult> pages = new List<A11yPageResult>
            {
                new A11yPageResult(
                    "https://example.com/",
                    "https://example.com/",
                    200,
                    "text/html",
                    120,
                    false,
                    null,
                    new[] { Finding("https://example.com/", "html > body > img:nth-of-type(1)") }),
                new A11yPageResult(
                    "https://example.com/about",
                    "https://example.com/about",
                    200,
                    "text/html",
                    90,
                    false,
                    null,
                    new[] { Finding("https://example.com/about", "html > body > img:nth-of-type(1)") })
            };

            return new A11ySiteResult("https://example.com/", pages, Array.Empty<A11yFinding>(), 0, 0);
        }

        /// <summary>Adds one more unlabelled image to the first page of a run.</summary>
        /// <param name="site">The run to copy.</param>
        /// <returns>The run with one more finding.</returns>
        private static A11ySiteResult WithExtraFinding(A11ySiteResult site)
        {
            List<A11yFinding> findings = new List<A11yFinding>(site.Pages[0].Findings)
            {
                new A11yFinding(
                    "img-alt",
                    A11yStatus.Failed,
                    A11yImpact.Critical,
                    "https://example.com/",
                    "html > body > img:nth-of-type(2)",
                    "<img src=\"b.png\">",
                    "This image has no alt text.",
                    4,
                    1,
                    A11ySource.Native)
            };
            List<A11yPageResult> pages = new List<A11yPageResult>
            {
                new A11yPageResult(
                    "https://example.com/",
                    "https://example.com/",
                    200,
                    "text/html",
                    120,
                    false,
                    null,
                    findings)
            };
            pages.Add(site.Pages[1]);
            return new A11ySiteResult(site.SiteUrl, pages, site.SiteFindings, 0, 0);
        }

        /// <summary>Reads the fingerprints of a baseline document, in file order.</summary>
        /// <param name="json">The document text.</param>
        /// <returns>The fingerprints.</returns>
        private static List<string> ReadFingerprints(string json)
        {
            List<string> fingerprints = new List<string>();
            using (System.Text.Json.JsonDocument document = System.Text.Json.JsonDocument.Parse(json))
            {
                foreach (System.Text.Json.JsonElement entry in document.RootElement.GetProperty("fingerprints").EnumerateArray())
                {
                    string? value = entry.GetString();
                    if (value != null)
                    {
                        fingerprints.Add(value);
                    }
                }
            }

            return fingerprints;
        }

        /// <summary>Sorts a copy of the list the way the baseline file does.</summary>
        /// <param name="values">The fingerprints.</param>
        /// <returns>The sorted fingerprints.</returns>
        private static string[] Sorted(List<string> values)
        {
            string[] copy = values.ToArray();
            Array.Sort(copy, StringComparer.Ordinal);
            return copy;
        }

        /// <summary>Creates an empty temporary directory for a test's files.</summary>
        /// <returns>The directory path.</returns>
        private static string NewDirectory()
        {
            string directory = Path.Combine(Path.GetTempPath(), "a11y-baseline-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(directory);
            return directory;
        }

    }
}
