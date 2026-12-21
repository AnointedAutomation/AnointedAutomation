// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using Xunit;

namespace AnointedAutomation.Deliverability.Tests
{
    /// <summary>
    /// Covers #847: the plain-language fix guide at <c>docs/deliverability/fix-guide.md</c> carries one entry per finding
    /// code, and every entry says what the code means, why the receiver cares and how to fix it. The document is copied
    /// next to the test assembly, so the test reads the file the package ships.
    /// </summary>
    public class FixGuideTests
    {
        private static readonly string GuidePath = Path.Combine(AppContext.BaseDirectory, "fix-guide.md");

        /// <summary>
        /// Proves each guide entry carries the three labelled parts a non-technical reader needs: what the finding means,
        /// why Gmail and Yahoo (or, for the 10DLC codes, the carriers) care, and the fix with its example record or field.
        /// </summary>
        [Fact]
        public void EveryEntry_HasThreeLabelledParts()
        {
            foreach (KeyValuePair<string, string> section in Sections())
            {
                Assert.Contains("**What it means:**", section.Value, StringComparison.Ordinal);
                Assert.Contains("**Fix:**", section.Value, StringComparison.Ordinal);
                Assert.Matches(@"\*\*Why [^*]* care:\*\*", section.Value);
                Assert.Contains("```", section.Value, StringComparison.Ordinal);
            }
        }

        /// <summary>
        /// Proves every code in <see cref="FindingCodes.All"/> has a <c>### &lt;code&gt;</c> heading in the fix guide, so a
        /// reader who sees a finding in a report always finds an entry that explains it.
        /// </summary>
        [Fact]
        public void EveryFindingCode_HasGuideHeading()
        {
            Dictionary<string, string> sections = Sections();
            List<string> missing = new List<string>();
            foreach (string code in FindingCodes.All)
            {
                if (!sections.ContainsKey(code))
                {
                    missing.Add(code);
                }
            }

            Assert.True(missing.Count == 0, "The fix guide has no entry for: " + string.Join(", ", missing));
        }

        /// <summary>
        /// Proves every <c>###</c> heading in the fix guide is a code a checker can report, so the guide cannot keep a
        /// heading for a renamed or removed code.
        /// </summary>
        [Fact]
        public void GuideHeadings_AreAllKnownCodes()
        {
            SortedSet<string> known = new SortedSet<string>(FindingCodes.All, StringComparer.Ordinal);
            List<string> stale = new List<string>();
            foreach (string heading in Sections().Keys)
            {
                if (!known.Contains(heading))
                {
                    stale.Add(heading);
                }
            }

            Assert.True(stale.Count == 0, "The fix guide has headings for unknown codes: " + string.Join(", ", stale));
        }

        /// <summary>Reads the guide and splits it into one body per <c>###</c> heading.</summary>
        /// <returns>The body text of each entry, keyed by code, in document order.</returns>
        private static Dictionary<string, string> Sections()
        {
            Assert.True(File.Exists(GuidePath), "Expected the copied fix guide at " + GuidePath + ".");
            Dictionary<string, string> sections = new Dictionary<string, string>(StringComparer.Ordinal);
            string? heading = null;
            StringBuilder body = new StringBuilder();
            foreach (string line in File.ReadAllLines(GuidePath))
            {
                if (line.StartsWith("### ", StringComparison.Ordinal))
                {
                    if (heading != null)
                    {
                        sections.Add(heading, body.ToString());
                        body.Clear();
                    }

                    heading = line.Substring(4).Trim();
                    continue;
                }

                if (heading != null)
                {
                    body.AppendLine(line);
                }
            }

            if (heading != null)
            {
                sections.Add(heading, body.ToString());
            }

            return sections;
        }
    }
}
