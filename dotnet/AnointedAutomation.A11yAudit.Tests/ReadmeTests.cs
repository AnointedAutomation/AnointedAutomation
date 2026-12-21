// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.IO;
using System.Runtime.CompilerServices;
using System.Text.RegularExpressions;
using Xunit;

namespace AnointedAutomation.A11yAudit.Tests
{
    /// <summary>
    /// Covers #859: the two .NET READMEs are the pages a reader sees on NuGet and on GitHub, so they keep the repository
    /// rule for the second line and link only to absolute URLs. NuGet does not resolve a relative link, so a relative
    /// link there is a dead link on the package page.
    /// </summary>
    public class ReadmeTests
    {
        /// <summary>Every link that is not an absolute http(s) URL and not an in-page anchor.</summary>
        private static readonly Regex RelativeLink = new Regex(@"\]\((?!https?://|#)", RegexOptions.CultureInvariant);

        /// <summary>
        /// Proves both READMEs link only to absolute URLs or in-page anchors, so every link still resolves on the NuGet
        /// package page, where a relative path points at no file.
        /// </summary>
        [Fact]
        public void Readme_HasNoRelativeLinks()
        {
            List<string> failures = new List<string>();
            foreach (string path in Readmes())
            {
                MatchCollection matches = RelativeLink.Matches(File.ReadAllText(path));
                for (int i = 0; i < matches.Count; i++)
                {
                    failures.Add(path + " at index " + matches[i].Index.ToString(System.Globalization.CultureInfo.InvariantCulture));
                }
            }

            Assert.True(failures.Count == 0, "The READMEs have relative links: " + string.Join(", ", failures));
        }

        /// <summary>
        /// Proves both READMEs keep "Jesus is King ✝️" on their second line, so each package page carries the same
        /// witness as every other kit in AnointedAutomation.
        /// </summary>
        [Fact]
        public void Readme_SecondLineIsJesusIsKing()
        {
            foreach (string path in Readmes())
            {
                string[] lines = File.ReadAllLines(path);
                Assert.True(lines.Length > 1, path + " has no second line.");
                Assert.Equal("Jesus is King ✝️", lines[1].Trim());
            }
        }

        /// <summary>The two READMEs of this kit, found from the path of this source file.</summary>
        /// <returns>The full path of each README.</returns>
        /// <exception cref="InvalidOperationException">The source path has no directory.</exception>
        private static IReadOnlyList<string> Readmes()
        {
            string root = RepositoryRoot();
            return new string[]
            {
                Path.Combine(root, "dotnet", "AnointedAutomation.A11yAudit", "README.md"),
                Path.Combine(root, "dotnet", "AnointedAutomation.A11yAudit.Cli", "README.md")
            };
        }

        /// <summary>Finds the repository root from the path of this source file.</summary>
        /// <param name="sourceFile">The path the compiler recorded for this file.</param>
        /// <returns>The repository root.</returns>
        /// <exception cref="InvalidOperationException">The source path has no directory.</exception>
        private static string RepositoryRoot([CallerFilePath] string sourceFile = "")
        {
            string? directory = Path.GetDirectoryName(sourceFile);
            if (directory == null)
            {
                throw new InvalidOperationException("The source path has no directory, so the repository root cannot be found.");
            }

            return Path.GetFullPath(Path.Combine(directory, "..", ".."));
        }
    }
}
