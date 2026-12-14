// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using Xunit;

namespace AnointedAutomation.DonationReceipts.Tests
{
    /// <summary>
    /// Covers #833: every shared fixture case produces the stored expected bytes, every stored file that waits for a
    /// later issue is present under its spec name, one changed expected byte fails, and the coverage table in the test
    /// README names every case.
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
        /// Proves one case produces every expected file this stack produces today byte for byte. The files that wait
        /// for #830 and #831 are listed in <see cref="FixtureInput.PendingOutputFileNames"/> and checked by
        /// <see cref="PendingOutputs_AreStored"/>.
        /// </summary>
        /// <param name="caseName">The case under test.</param>
        [Theory]
        [MemberData(nameof(Cases))]
        public void Case_MatchesExpected(string caseName)
        {
            FixtureInput fixture = FixtureLoader.Load(caseName);
            IReadOnlyList<string> outputs = fixture.OutputFileNames;

            for (int i = 0; i < outputs.Count; i++)
            {
                string expected = FixtureLoader.Expected(caseName, outputs[i]);
                string actual = fixture.Render(outputs[i]);
                Assert.Equal(expected, actual);
            }
        }

        /// <summary>
        /// Proves every stored expected file that waits for a later issue is present and not empty: the template files
        /// for #830 and the statement files for #831 are reviewed now, so the follow-up adds code instead of files.
        /// </summary>
        /// <param name="caseName">The case under test.</param>
        [Theory]
        [MemberData(nameof(Cases))]
        public void PendingOutputs_AreStored(string caseName)
        {
            FixtureInput fixture = FixtureLoader.Load(caseName);
            IReadOnlyList<string> pending = fixture.PendingOutputFileNames;

            Assert.NotEmpty(pending);
            for (int i = 0; i < pending.Count; i++)
            {
                Assert.NotEmpty(FixtureLoader.Expected(caseName, pending[i]));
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
            string expected = FixtureLoader.Expected(caseName, FixtureLoader.ReceiptJsonOutput);
            string actual = FixtureLoader.Load(caseName).Render(FixtureLoader.ReceiptJsonOutput);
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
        /// rule it proves, and that it records the two issues that still owe a produced comparison.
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

            Assert.Contains("#830", readme, StringComparison.Ordinal);
            Assert.Contains("#831", readme, StringComparison.Ordinal);
        }

        /// <summary>
        /// Proves a case folder holds exactly the files the matrix knows: <c>input.json</c> unless the case is generated,
        /// then its produced and pending expected files. A stray file cannot be skipped, so every stored byte is either
        /// compared or waiting for the issue that compares it.
        /// </summary>
        /// <param name="caseName">The case under test.</param>
        [Theory]
        [MemberData(nameof(Cases))]
        public void Case_HasExactFileSet(string caseName)
        {
            FixtureInput fixture = FixtureLoader.Load(caseName);
            List<string> expected = new List<string>();
            if (!string.Equals(caseName, FixtureLoader.GeneratedCaseName, StringComparison.Ordinal))
            {
                expected.Add(FixtureLoader.InputFile);
            }

            expected.AddRange(fixture.OutputFileNames);
            expected.AddRange(fixture.PendingOutputFileNames);
            expected.Sort(StringComparer.Ordinal);

            IReadOnlyList<string> stored = FixtureLoader.CaseFileNames(caseName);

            Assert.Equal(string.Join("\n", expected), string.Join("\n", stored));
        }

        /// <summary>
        /// Proves the root <c>.gitattributes</c> still marks the fixture folder <c>-text</c>, so git never rewrites a line
        /// end in an expected file and the .NET and JS stacks compare the same bytes.
        /// </summary>
        [Fact]
        public void GitAttributes_KeepsFixturesExact()
        {
            string gitAttributes = FixtureLoader.RepositoryFileText(".gitattributes");

            Assert.Contains(
                "dotnet/AnointedAutomation.DonationReceipts.Tests/Fixtures/** -text",
                gitAttributes,
                StringComparison.Ordinal);
        }

        /// <summary>Proves every case folder has the input file, its produced output and its pending output files.</summary>
        /// <param name="caseName">The case under test.</param>
        [Theory]
        [MemberData(nameof(Cases))]
        public void Case_HasEveryFile(string caseName)
        {
            FixtureInput fixture = FixtureLoader.Load(caseName);
            IReadOnlyList<string> produced = fixture.OutputFileNames;
            IReadOnlyList<string> pending = fixture.PendingOutputFileNames;

            Assert.NotEmpty(fixture.CaseName);
            Assert.NotEmpty(pending);
            for (int i = 0; i < produced.Count; i++)
            {
                Assert.NotEmpty(FixtureLoader.Expected(caseName, produced[i]));
            }

            for (int i = 0; i < pending.Count; i++)
            {
                Assert.NotEmpty(FixtureLoader.Expected(caseName, pending[i]));
            }
        }
    }
}
