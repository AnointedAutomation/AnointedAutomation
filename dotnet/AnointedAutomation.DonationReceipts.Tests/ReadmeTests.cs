// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.IO;
using Xunit;

namespace AnointedAutomation.DonationReceipts.Tests
{
    /// <summary>
    /// Holds the package README to the shape every Anointed README has, so an edit cannot drop the witness line unseen.
    /// </summary>
    public class ReadmeTests
    {
        /// <summary>
        /// Proves that line 2 of the package README is "Jesus is King ✝️", the witness line every README starts with.
        /// </summary>
        [Fact]
        public void Readme_SecondLine_IsJesusIsKing()
        {
            string path = Path.GetFullPath(Path.Combine(
                AppContext.BaseDirectory,
                "..",
                "..",
                "..",
                "..",
                "AnointedAutomation.DonationReceipts",
                "README.md"));

            Assert.True(File.Exists(path), "the package README was not found at " + path);
            string[] lines = File.ReadAllLines(path);
            Assert.True(lines.Length >= 2, "the package README has fewer than two lines.");
            Assert.Equal("Jesus is King ✝️", lines[1]);
        }
    }
}
