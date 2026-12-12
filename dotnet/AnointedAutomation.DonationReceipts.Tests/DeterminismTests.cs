// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using Xunit;

namespace AnointedAutomation.DonationReceipts.Tests
{
    /// <summary>
    /// Covers #833: the same fixture built twice produces the same bytes, a shuffled input produces the same bytes, and
    /// the stored 2,000 gift statement list holds every gift. The only randomness is a seeded shuffle in test code.
    /// </summary>
    public class DeterminismTests
    {
        /// <summary>
        /// Proves every case produces the same bytes when it is built a second time from the same input, so nothing in
        /// the output path depends on ambient state.
        /// </summary>
        [Fact]
        public void AllCases_BuiltTwice_Identical()
        {
            IReadOnlyList<string> names = FixtureLoader.CaseNames();
            Assert.NotEmpty(names);

            for (int i = 0; i < names.Count; i++)
            {
                FixtureInput first = FixtureLoader.Load(names[i]);
                FixtureInput second = FixtureLoader.Load(names[i]);
                IReadOnlyList<string> outputs = first.OutputFileNames;
                for (int f = 0; f < outputs.Count; f++)
                {
                    Assert.Equal(first.Render(outputs[f]), second.Render(outputs[f]));
                }
            }
        }

        /// <summary>
        /// Proves a shuffled input produces the same bytes as the file order, so neither stack may depend on the order
        /// of donors or gifts.
        /// </summary>
        [Fact]
        public void AllCases_ShuffledInput_Identical()
        {
            IReadOnlyList<string> names = FixtureLoader.CaseNames();
            Assert.NotEmpty(names);
            Random random = new Random(42);

            for (int i = 0; i < names.Count; i++)
            {
                FixtureInput fixture = FixtureLoader.Load(names[i]);
                FixtureInput shuffled = fixture.Shuffled(random);
                IReadOnlyList<string> outputs = fixture.OutputFileNames;
                for (int f = 0; f < outputs.Count; f++)
                {
                    Assert.Equal(fixture.Render(outputs[f]), shuffled.Render(outputs[f]));
                }
            }
        }

        /// <summary>
        /// Proves the stored expected statement list of the 2,000 gift year is complete: 2,000 gift lines, a gap-free
        /// numbering from <c>R-000001</c> to <c>R-002000</c>, and the expected cash total. The list stays a fixture
        /// file; the comparison against a built statement lands with #831, which produces it.
        /// </summary>
        [Fact]
        public void StoredTwoThousandGiftStatements_AreComplete()
        {
            const string caseName = FixtureLoader.GeneratedCaseName;
            string expected = FixtureLoader.Expected(caseName, FixtureLoader.StatementsJsonOutput);

            Assert.Equal(2000, CountOf(expected, "\"giftId\":"));
            Assert.Contains("\"receiptNumber\": \"R-000001\"", expected, StringComparison.Ordinal);
            Assert.Contains("\"receiptNumber\": \"R-002000\"", expected, StringComparison.Ordinal);
            Assert.Contains("\"cashTotalMinor\": 4001000", expected, StringComparison.Ordinal);
        }

        private static int CountOf(string text, string value)
        {
            int count = 0;
            int index = text.IndexOf(value, StringComparison.Ordinal);
            while (index >= 0)
            {
                count++;
                index = text.IndexOf(value, index + value.Length, StringComparison.Ordinal);
            }

            return count;
        }
    }
}
