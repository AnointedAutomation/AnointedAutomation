// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.IO;
using AnointedAutomation.AiUseGuard.Tests.Matrix;
using Xunit;

namespace AnointedAutomation.AiUseGuard.Tests
{
    /// <summary>
    /// Tests the limits section of the README against the test matrix: every <c>Known miss:</c> note of the matrix must
    /// appear in the README word for word, so a documented limit is a tested limit, and the README keeps its line two.
    /// </summary>
    public class ReadmeLimitsTests
    {
        /// <summary>The marker that starts a note of a row the heuristics are known to miss.</summary>
        private const string KnownMissPrefix = "Known miss:";

        /// <summary>Proves the second line of the README is the required line.</summary>
        [Fact]
        public void Readme_SecondLineIsJesusIsKing()
        {
            string[] lines = Readme().Replace("\r\n", "\n").Split('\n');

            Assert.True(lines.Length >= 2, "The README needs a title line and the required second line.");
            Assert.Equal("Jesus is King ✝️", lines[1].Trim());
        }

        /// <summary>
        /// Proves the README repeats every known miss of the matrix word for word, and that the matrix has the four
        /// known misses this issue names: a lower-case name, a UK postcode, a number in words and an SSN over a line
        /// break.
        /// </summary>
        [Fact]
        public void Readme_ContainsEveryKnownMissNote()
        {
            string readme = Readme();
            List<string> notes = new List<string>();
            foreach (object[] row in DetectorMatrixFixtures.Rows)
            {
                string note = (string)row[2];
                if (note.StartsWith(KnownMissPrefix, StringComparison.Ordinal))
                {
                    notes.Add(note);
                }
            }

            Assert.Equal(4, notes.Count);
            for (int i = 0; i < notes.Count; i++)
            {
                Assert.Contains(notes[i], readme, StringComparison.Ordinal);
            }
        }

        /// <summary>Reads the README that the test project copies beside the test assembly.</summary>
        /// <returns>The README text.</returns>
        private static string Readme()
        {
            return File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "README.md"));
        }
    }
}
