// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.IO;
using Xunit;

namespace AnointedAutomation.AiUseGuard.Tests
{
    /// <summary>Tests that the detector source stays offline: no network client and no file access.</summary>
    public sealed class DetectorSourceTests
    {
        /// <summary>Proves no detector source file uses a network type or reads a file, so detection needs no I/O.</summary>
        [Fact]
        public void DetectorSources_ContainNoNetworkOrFileAccess()
        {
            string[] sources = Directory.GetFiles(FindDetectorDirectory(), "*.cs", SearchOption.AllDirectories);
            Assert.NotEmpty(sources);

            string[] forbidden =
            {
                "System.Net",
                "HttpClient",
                "System.IO.File",
                "FileStream",
                "Directory."
            };

            for (int fileIndex = 0; fileIndex < sources.Length; fileIndex++)
            {
                string source = File.ReadAllText(sources[fileIndex]);
                for (int tokenIndex = 0; tokenIndex < forbidden.Length; tokenIndex++)
                {
                    Assert.False(
                        source.Contains(forbidden[tokenIndex], StringComparison.Ordinal),
                        Path.GetFileName(sources[fileIndex]) + " contains " + forbidden[tokenIndex]);
                }
            }
        }

        /// <summary>Finds the detector source folder by walking up from the test binaries to the solution folder.</summary>
        /// <returns>The full path of the detector source folder.</returns>
        /// <exception cref="InvalidOperationException">The folder was not found above the test binaries.</exception>
        private static string FindDetectorDirectory()
        {
            DirectoryInfo? current = new DirectoryInfo(AppContext.BaseDirectory);
            while (current != null)
            {
                string candidate = Path.Combine(current.FullName, "AnointedAutomation.AiUseGuard", "Detectors");
                if (Directory.Exists(candidate) && File.Exists(Path.Combine(current.FullName, "AnointedAutomation.sln")))
                {
                    return candidate;
                }

                current = current.Parent;
            }

            throw new InvalidOperationException(
                "The AiUseGuard detector source folder was not found above " + AppContext.BaseDirectory + ".");
        }
    }
}
