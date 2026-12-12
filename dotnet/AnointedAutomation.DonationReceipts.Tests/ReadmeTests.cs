// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.IO;
using Xunit;

namespace AnointedAutomation.DonationReceipts.Tests
{
    /// <summary>
    /// Covers #834: both package READMEs start with the project line, so the two packages read the same way as the
    /// rest of the repository.
    /// </summary>
    public class ReadmeTests
    {
        /// <summary>The second line every README in this repository carries.</summary>
        private const string SecondLine = "Jesus is King ✝️";

        /// <summary>Proves the .NET README's second line is the project line.</summary>
        [Fact]
        public void Readme_SecondLine_IsJesusIsKing()
        {
            string[] lines = ReadLines(Path.Combine("dotnet", "AnointedAutomation.DonationReceipts", "README.md"));

            Assert.True(lines.Length > 1, "The .NET README is too short to have a second line.");
            Assert.Equal(SecondLine, lines[1]);
        }

        /// <summary>Proves the npm README's second line is the project line too.</summary>
        [Fact]
        public void NpmReadme_SecondLine_IsJesusIsKing()
        {
            string[] lines = ReadLines(Path.Combine("js", "anointed-donation-receipts", "README.md"));

            Assert.True(lines.Length > 1, "The npm README is too short to have a second line.");
            Assert.Equal(SecondLine, lines[1]);
        }

        /// <summary>Reads a repository file as lines.</summary>
        /// <param name="relativePath">The path from the repository root.</param>
        /// <returns>The lines of the file.</returns>
        /// <exception cref="InvalidOperationException">The repository root was not found above the test output folder.</exception>
        private static string[] ReadLines(string relativePath)
        {
            DirectoryInfo? current = new DirectoryInfo(AppContext.BaseDirectory);
            while (current != null)
            {
                if (File.Exists(Path.Combine(current.FullName, "dotnet", "AnointedAutomation.sln")))
                {
                    return File.ReadAllLines(Path.Combine(current.FullName, relativePath));
                }

                current = current.Parent;
            }

            throw new InvalidOperationException("Could not find dotnet/AnointedAutomation.sln above " + AppContext.BaseDirectory + ".");
        }
    }
}
