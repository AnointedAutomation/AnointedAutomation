// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.IO;
using AnointedAutomation.AdGrantsCompliance;
using Xunit;

namespace AnointedAutomation.AdGrantsCompliance.Tests
{
    /// <summary>
    /// Holds the package README to the policy pages it must cite and to the two rules the policy wording does not
    /// confirm, so a reader always finds the citations and the caveat.
    /// </summary>
    public class ReadmeTests
    {
        /// <summary>The two rule ids whose policy wording is not confirmed.</summary>
        private static readonly string[] UnconfirmedRules = new string[] { "quality-score", "structure.ads-per-ad-group" };

        /// <summary>
        /// Proves that the README cites all three policy pages with their URLs, so every rule source is one click away.
        /// </summary>
        [Fact]
        public void CitesThreePolicyUrls()
        {
            string readme = File.ReadAllText(PackageFiles.ReadmePath());

            Assert.Equal(3, PolicySources.All.Count);
            for (int i = 0; i < PolicySources.All.Count; i++)
            {
                Assert.Contains(PolicySources.All[i].Url, readme, StringComparison.Ordinal);
            }
        }

        /// <summary>
        /// Proves that the README states the two unconfirmed rules in its open questions section, so a reader is never
        /// told the policy text says more than it does.
        /// </summary>
        [Fact]
        public void StatesUnconfirmedRules()
        {
            string readme = File.ReadAllText(PackageFiles.ReadmePath());
            string section = Section(readme, "## Open questions in the policy text");

            for (int i = 0; i < UnconfirmedRules.Length; i++)
            {
                Assert.Contains(UnconfirmedRules[i], section, StringComparison.Ordinal);
            }
        }

        /// <summary>Reads one level two section of the README.</summary>
        /// <param name="readme">The README text.</param>
        /// <param name="heading">The heading line.</param>
        /// <returns>The section text, from the heading to the next heading of the same level.</returns>
        private static string Section(string readme, string heading)
        {
            int start = readme.IndexOf(heading, StringComparison.Ordinal);
            Assert.True(start >= 0, "The README has no section '" + heading + "'.");
            int next = readme.IndexOf("\n## ", start + heading.Length, StringComparison.Ordinal);
            if (next < 0)
            {
                return readme.Substring(start);
            }

            return readme.Substring(start, next - start);
        }
    }
}
