// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using Xunit;

namespace AnointedAutomation.Ownership.Analyzers.Tests
{
    /// <summary>
    /// Proves the package metadata and props file stay true to the analyzer and its README.
    /// </summary>
    public class PackageMetadataTests
    {
        /// <summary>
        /// Proves the csproj packs the props and targets files under build/ and the analyzer dll under analyzers/dotnet/cs.
        /// </summary>
        [Fact]
        public void PropsPackedUnderBuild()
        {
            string csproj = ReadPackageFile("AnointedAutomation.Ownership.Analyzers.csproj.txt");

            Assert.Contains("<None Update=\"build\\AnointedAutomation.Ownership.Analyzers.props\" Pack=\"true\" PackagePath=\"build\\AnointedAutomation.Ownership.Analyzers.props\"", csproj);
            Assert.Contains("<None Include=\"build\\AnointedAutomation.Ownership.Analyzers.targets\" Pack=\"true\" PackagePath=\"build\\AnointedAutomation.Ownership.Analyzers.targets\"", csproj);
            Assert.Contains("PackagePath=\"analyzers/dotnet/cs\"", csproj);
        }

        /// <summary>
        /// Proves the README rules table covers the full AA1000 to AA1015 range.
        /// </summary>
        [Fact]
        public void ReadmeRuleTable_CoversAA1000ToAA1015()
        {
            string readme = ReadPackageFile("README.md");

            List<string> listed = Regex.Matches(readme, @"^\| \[?(AA\d{4})", RegexOptions.Multiline | RegexOptions.CultureInvariant)
                .Cast<Match>()
                .Select(m => m.Groups[1].Value)
                .ToList();
            List<string> expected = Enumerable.Range(1000, 16).Select(n => "AA" + n.ToString("D4")).ToList();

            Assert.Equal(expected, listed);
        }

        /// <summary>
        /// Proves strict mode is opt-in: the props file hands the property to the analyzer, the packed targets
        /// elevate every AA10xx rule to an error only when it is true, and an unset or empty property stays standard.
        /// </summary>
        [Fact]
        public void TargetsElevatesAllReservedRulesOnlyWhenStrict()
        {
            string props = ReadPackageFile("AnointedAutomation.Ownership.Analyzers.props");
            string targets = ReadPackageFile("AnointedAutomation.Ownership.Analyzers.targets");

            Assert.Contains("<CompilerVisibleProperty Include=\"AnointedOwnershipStrict\" />", props);
            Assert.Contains("Condition=\"'$(AnointedOwnershipStrict)' == 'true'\"", targets);
            Assert.Contains("<WarningsAsErrors>$(WarningsAsErrors);AA1000;", targets);
            for (int n = 1000; n <= 1015; n++)
            {
                Assert.Contains("AA" + n.ToString("D4"), targets);
            }
        }

        private static string ReadPackageFile(string name)
        {
            return File.ReadAllText(Path.Combine("package-metadata", name));
        }
    }
}
