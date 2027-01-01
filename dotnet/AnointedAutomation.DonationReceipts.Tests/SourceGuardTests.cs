// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.IO;
using AnointedAutomation.DonationReceipts;
using Xunit;

namespace AnointedAutomation.DonationReceipts.Tests
{
    /// <summary>
    /// Covers #827: the receipt output path reads no machine clock, no random value and no generated id, so the same
    /// inputs always produce the same receipt.
    /// </summary>
    public class SourceGuardTests
    {

        /// <summary>Proves the guard found the real package folder and not an empty build directory.</summary>
        [Fact]
        public void PackageDirectory_Exists()
        {
            string packageDirectory = PackageDirectory();

            Assert.True(Directory.Exists(packageDirectory));
            Assert.True(File.Exists(Path.Combine(packageDirectory, "AnointedAutomation.DonationReceipts.csproj")));
        }
        /// <summary>
        /// Proves no source file of the package reads the machine clock or creates a random value: no
        /// <c>DateTime.Now</c>, <c>DateTime.UtcNow</c>, <c>DateTime.Today</c>, <c>Environment.TickCount</c>,
        /// <c>Guid.NewGuid</c> or <c>new Random</c>.
        /// </summary>
        [Fact]
        public void Source_HasNoClockOrRandom()
        {
            string packageDirectory = PackageDirectory();
            string[] files = Directory.GetFiles(packageDirectory, "*.cs", SearchOption.AllDirectories);
            string[] forbidden =
            {
                "DateTime.Now",
                "DateTime.UtcNow",
                "DateTime.Today",
                "Environment.TickCount",
                "Guid.NewGuid",
                "new Random"
            };
            List<string> offenders = new List<string>();

            Assert.NotEmpty(files);
            for (int i = 0; i < files.Length; i++)
            {
                if (IsBuildOutput(files[i]))
                {
                    continue;
                }
                string text = File.ReadAllText(files[i]);
                for (int j = 0; j < forbidden.Length; j++)
                {
                    if (text.Contains(forbidden[j], StringComparison.Ordinal))
                    {
                        offenders.Add(files[i] + " contains " + forbidden[j]);
                    }
                }
            }

            Assert.Empty(offenders);
        }

        /// <summary>True for a generated file under a bin or obj folder.</summary>
        /// <param name="path">The file path.</param>
        /// <returns>True when the path is under a bin or obj folder.</returns>
        private static bool IsBuildOutput(string path)
        {
            string separator = Path.DirectorySeparatorChar.ToString();
            return path.Contains(separator + "bin" + separator, StringComparison.Ordinal)
                || path.Contains(separator + "obj" + separator, StringComparison.Ordinal);
        }

        /// <summary>Walks up from the test output folder to the repository root and returns the package folder.</summary>
        /// <returns>The package source folder.</returns>
        private static string PackageDirectory()
        {
            DirectoryInfo? current = new DirectoryInfo(AppContext.BaseDirectory);
            while (current != null)
            {
                if (File.Exists(Path.Combine(current.FullName, "dotnet", "AnointedAutomation.sln")))
                {
                    return Path.Combine(current.FullName, "dotnet", "AnointedAutomation.DonationReceipts");
                }
                current = current.Parent;
            }
            throw new InvalidOperationException("Could not find dotnet/AnointedAutomation.sln above " + AppContext.BaseDirectory + ".");
        }
    }
}
