// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text.Json;
using AnointedAutomation.A11yAudit;
using Xunit;

namespace AnointedAutomation.A11yAudit.Tests
{
    /// <summary>
    /// Covers #858: parity with the npm kit. The fixtures and the expected sequence live in the npm package, and both
    /// stacks read them, so a rule that changes on one side fails the other side's test.
    /// </summary>
    public class ParityTests
    {
        /// <summary>Proves the .NET engine reports the same rules, statuses and impacts as the expected sequence the npm kit also asserts.</summary>
        [Fact]
        public void SharedFixtures_MatchTheExpectedSequence()
        {
            using (JsonDocument expected = JsonDocument.Parse(Read("expected.json")))
            {
                Assert.Equal(Sequence("broken.html"), ReadSequence(expected.RootElement.GetProperty("broken")));
                Assert.Equal(Sequence("good.html"), ReadSequence(expected.RootElement.GetProperty("good")));
            }
        }

        /// <summary>Runs the page rules over one fixture and renders each finding as <c>rule|status|impact</c>.</summary>
        /// <param name="name">The fixture file name.</param>
        /// <returns>The sequence the npm kit writes.</returns>
        private static List<string> Sequence(string name)
        {
            IReadOnlyList<A11yFinding> findings = A11yEngine.EvaluatePage(
                Read(name),
                new PageContext("https://example.com/", false));

            List<string> sequence = new List<string>(findings.Count);
            for (int i = 0; i < findings.Count; i++)
            {
                A11yFinding finding = findings[i];
                sequence.Add(
                    finding.RuleId + "|"
                    + (finding.status == A11yStatus.NeedsReview ? "needsReview" : "failed") + "|"
                    + ((int)finding.impact).ToString(CultureInfo.InvariantCulture));
            }

            return sequence;
        }

        /// <summary>Reads one expected sequence from the JSON array.</summary>
        /// <param name="array">The array.</param>
        /// <returns>The sequence.</returns>
        private static List<string> ReadSequence(JsonElement array)
        {
            List<string> sequence = new List<string>();
            foreach (JsonElement entry in array.EnumerateArray())
            {
                string? text = entry.GetString();
                if (string.IsNullOrWhiteSpace(text))
                {
                    throw new InvalidOperationException("The expected sequence holds an empty entry.");
                }

                sequence.Add(text!);
            }

            return sequence;
        }

        /// <summary>Reads one shared fixture from the copied fixture folder.</summary>
        /// <param name="name">The file name.</param>
        /// <returns>The file text.</returns>
        private static string Read(string name)
        {
            string path = Path.Combine(AppContext.BaseDirectory, "fixtures", name);
            if (!File.Exists(path))
            {
                throw new FileNotFoundException("The shared fixture is missing; the test project copies it from the npm package.", path);
            }

            return File.ReadAllText(path);
        }
    }
}
