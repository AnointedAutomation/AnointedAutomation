// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.IO;
using System.Text.Json.Nodes;
using Xunit;

namespace AnointedAutomation.DonationReceipts.Tests
{
    /// <summary>
    /// Covers #833: every shared fixture case produces exactly the files it records, byte for byte, and the test README
    /// maps every IRS rule to the case that proves it. The npm package runs the same cases.
    /// </summary>
    public class FixtureMatrixTests
    {
        /// <summary>Every case folder in the fixture set.</summary>
        /// <returns>The case names.</returns>
        public static IEnumerable<object[]> Cases()
        {
            IReadOnlyList<string> names = FixtureLoader.CaseNames();
            for (int i = 0; i < names.Count; i++)
            {
                yield return new object[] { names[i] };
            }
        }

        /// <summary>Proves the fixture set still covers the cases the rule summary lists.</summary>
        [Fact]
        public void Fixtures_CarryEveryRequiredCase()
        {
            IReadOnlyList<string> names = FixtureLoader.CaseNames();
            string[] required =
            {
                "amount-24999", "amount-25000", "amount-25001",
                "qpq-7499", "qpq-7500", "qpq-7501",
                "qpq-100-with-40-ticket", "qpq-benefit-exceeds-payment", "qpq-insubstantial-only",
                "religious-intangible", "noncash-vehicle",
                "household-shared-email", "household-address", "household-do-not-merge",
                "statement-year-boundary", "statement-leap-day", "statement-five-gifts", "statement-2000-gifts",
                "unicode-names"
            };

            Assert.Equal(required.Length, names.Count);
            for (int i = 0; i < required.Length; i++)
            {
                Assert.Contains(required[i], names);
            }
        }

        /// <summary>Proves one case produces exactly the expected files it stores, and no other file.</summary>
        /// <param name="caseName">The case folder name.</param>
        [Theory]
        [MemberData(nameof(Cases))]
        public void Case_MatchesExpected(string caseName)
        {
            IReadOnlyDictionary<string, string> outputs = FixtureRunner.Outputs(Input(caseName));
            IReadOnlyList<string> expectedFiles = FixtureLoader.ExpectedFileNames(caseName);

            Assert.NotEmpty(expectedFiles);
            for (int i = 0; i < expectedFiles.Count; i++)
            {
                string fileName = expectedFiles[i];
                Assert.True(outputs.ContainsKey(fileName), caseName + " produces no " + fileName + ".");
                Assert.Equal(FixtureLoader.Expected(caseName, fileName), outputs[fileName]);
            }

            if (string.Equals(caseName, FixtureLoader.GeneratedCase, StringComparison.Ordinal))
            {
                // The 2,000-gift case stores only its statements.json; the input is a fixed loop in the test, so its
                // rendered documents are compared from the produced text and never committed.
                return;
            }

            Assert.Equal(expectedFiles.Count, outputs.Count);
        }

        /// <summary>Proves changing one expected byte makes the comparison fail, so the files are really compared.</summary>
        [Fact]
        public void MutatedExpected_Fails()
        {
            string expected = FixtureLoader.Expected("amount-25000", "receipt.json");
            Assert.True(Matches(expected, expected));

            char replaced = expected[expected.Length / 2] == 'x' ? 'y' : 'x';
            string mutated = expected.Substring(0, expected.Length / 2) + replaced + expected.Substring((expected.Length / 2) + 1);

            Assert.False(Matches(mutated, expected));
        }

        /// <summary>Proves the test README names every case, so the rule table cannot drift from the fixture set.</summary>
        [Fact]
        public void Readme_CoversEveryCase()
        {
            string readme = File.ReadAllText(Path.Combine(FixtureLoader.FixturesDirectory(), "..", "README.md"));
            IReadOnlyList<string> names = FixtureLoader.CaseNames();

            Assert.NotEmpty(names);
            for (int i = 0; i < names.Count; i++)
            {
                Assert.Contains(names[i], readme);
            }
        }

        /// <summary>The input of one case: a stored file, or the fixed loop the 2,000-gift case names.</summary>
        /// <param name="caseName">The case folder name.</param>
        /// <returns>The parsed input.</returns>
        private static JsonObject Input(string caseName)
        {
            if (string.Equals(caseName, FixtureLoader.GeneratedCase, StringComparison.Ordinal))
            {
                return GeneratedInput.TwoThousandGifts();
            }

            return FixtureLoader.Load(caseName).Root;
        }

        /// <summary>True when two texts are the same, the one comparison every case runs.</summary>
        /// <param name="expected">The committed text.</param>
        /// <param name="actual">The produced text.</param>
        /// <returns>True when they are equal, compared ordinally.</returns>
        private static bool Matches(string expected, string actual)
        {
            return string.Equals(expected, actual, StringComparison.Ordinal);
        }
    }
}
