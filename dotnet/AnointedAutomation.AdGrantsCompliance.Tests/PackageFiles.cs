// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.IO;
using Xunit;

namespace AnointedAutomation.AdGrantsCompliance.Tests
{
    /// <summary>The package files the tests read from the source tree, reached from the test output folder.</summary>
    internal static class PackageFiles
    {
        /// <summary>The package README in the source tree, which the test run reads from the output folder.</summary>
        /// <returns>The absolute path.</returns>
        internal static string ReadmePath()
        {
            string path = Path.GetFullPath(Path.Combine(
                AppContext.BaseDirectory,
                "..",
                "..",
                "..",
                "..",
                "AnointedAutomation.AdGrantsCompliance",
                "README.md"));
            Assert.True(File.Exists(path), "The package README was not found at " + path + ".");
            return path;
        }
    }
}
