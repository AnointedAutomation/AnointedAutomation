// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using Xunit;

namespace AnointedAutomation.DonationReceipts.Tests
{
    /// <summary>
    /// Covers #833: every shared fixture case produces the stored expected bytes, one changed expected byte fails, and
    /// the coverage table in the test README names every case.
    /// </summary>
    public class FixtureMatrixTests
    {
        /// <summary>The case names as xunit theory rows.</summary>
        /// <returns>One row per case folder.</returns>
        public static IEnumerable<object[]> Cases()
        {
            IReadOnlyList<string> names = FixtureLoader.CaseNames();
            List<object[]> rows = new List<object[]>(names.Count);
            for (int i = 0; i < names.Count; i++)
            {
                rows.Add(new object[] { names[i] });
            }

            return rows;
        }

        /// <summary>
        /// Proves one case produces every one of its expected files byte for byte, so both stacks must agree with the
        /// stored output and with each other.
        /// </summary>
        /// <param name="caseName">The case under test.</param>
        [Theory]
        [MemberData(nameof(Cases))]
        public void Case_MatchesExpected(string caseName)
        {
            FixtureInput fixture = FixtureLoader.Load(caseName);
            IReadOnlyList<string> outputs = fixture.OutputFileNames;

            Assert.NotEmpty(outputs);
            for (int i = 0; i < outputs.Count; i++)
            {
                string expected = FixtureLoader.Expected(caseName, outputs[i]);
                string actual = fixture.Render(outputs[i]);
                Assert.Equal(expected, actual);
            }
        }

        /// <summary>
        /// Proves the comparison the matrix uses is exact: one changed character in the 250.00 receipt fails it, so a
        /// wrong output cannot pass as a small difference.
        /// </summary>
        [Fact]
        public void MutatedExpected_Fails()
        {
            const string caseName = "amount-25000";
            string expected = FixtureLoader.Expected(caseName, FixtureLoader.ReceiptOutput);
            string actual = FixtureLoader.Load(caseName).Render(FixtureLoader.ReceiptOutput);
            Assert.Equal(expected, actual);

            int index = expected.IndexOf("\"acknowledgment\": \"required\"", StringComparison.Ordinal);
            Assert.True(index >= 0, "The 250.00 fixture must state the required acknowledgment.");
            char[] characters = expected.ToCharArray();
            characters[index + "\"acknowledgment\": \"".Length] = 'q';

            string mutated = new string(characters);

            Assert.NotEqual(expected, mutated);
            Assert.NotEqual(mutated, actual);
        }

        /// <summary>
        /// Proves the coverage table in the test README names every case folder, so a new case cannot ship without the
        /// rule it proves.
        /// </summary>
        [Fact]
        public void Readme_CoversEveryCase()
        {
            string readme = FixtureLoader.RepositoryFileText(
                "dotnet",
                "AnointedAutomation.DonationReceipts.Tests",
                "README.md");
            IReadOnlyList<string> names = FixtureLoader.CaseNames();

            Assert.NotEmpty(names);
            for (int i = 0; i < names.Count; i++)
            {
                Assert.Contains(names[i], readme, StringComparison.Ordinal);
            }
        }

        /// <summary>Proves every case folder has the input file and its expected output files.</summary>
        /// <param name="caseName">The case under test.</param>
        [Theory]
        [MemberData(nameof(Cases))]
        public void Case_HasEveryFile(string caseName)
        {
            FixtureInput fixture = FixtureLoader.Load(caseName);
            IReadOnlyList<string> outputs = fixture.OutputFileNames;

            Assert.NotEmpty(fixture.CaseName);
            for (int i = 0; i < outputs.Count; i++)
            {
                Assert.NotEmpty(FixtureLoader.Expected(caseName, outputs[i]));
            }
        }
    }
}
