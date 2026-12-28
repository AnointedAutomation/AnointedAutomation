// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.IO;
using System.Text.RegularExpressions;
using Xunit;

namespace AnointedAutomation.Deliverability.Tests
{
    /// <summary>
    /// Covers #836: the package metadata the epic fixes. The library is a NuGet package with no runtime package
    /// reference (its one dependency is the AnointedAutomation.Logging project), and the CLI is the
    /// <c>anointed-deliverability</c> dotnet tool.
    /// </summary>
    public class PackageMetadataTests
    {

        /// <summary>
        /// Proves the CLI csproj packs as a dotnet tool named <c>anointed-deliverability</c> and can grant
        /// internal access to its test project, the same packaging shape as the SEO CLI.
        /// </summary>
        [Fact]
        public void Cli_Csproj_IsTheAnointedDeliverabilityTool()
        {
            string csproj = ProjectFile(
                "AnointedAutomation.Deliverability.Cli",
                "AnointedAutomation.Deliverability.Cli.csproj");

            Assert.Contains("<PackAsTool>true</PackAsTool>", csproj, StringComparison.Ordinal);
            Assert.Contains("<ToolCommandName>anointed-deliverability</ToolCommandName>", csproj, StringComparison.Ordinal);
            Assert.Contains("<PackageId>AnointedAutomation.Deliverability.Cli</PackageId>", csproj, StringComparison.Ordinal);
            AssertValidVersion(csproj);
            Assert.Contains(
                "<InternalsVisibleTo Include=\"AnointedAutomation.Deliverability.Cli.Tests\" />",
                csproj,
                StringComparison.Ordinal);
        }
        /// <summary>
        /// Proves the library csproj is the AnointedAutomation.Deliverability package, packs its README, is
        /// MIT licensed and has no PackageReference, so its only dependency is the AnointedAutomation.Logging project reference.
        /// </summary>
        [Fact]
        public void Library_Csproj_HasNoPackageReference()
        {
            string csproj = ProjectFile(
                "AnointedAutomation.Deliverability",
                "AnointedAutomation.Deliverability.csproj");

            Assert.Contains("<PackageId>AnointedAutomation.Deliverability</PackageId>", csproj, StringComparison.Ordinal);
            AssertValidVersion(csproj);
            Assert.Contains("<PackageReadmeFile>README.md</PackageReadmeFile>", csproj, StringComparison.Ordinal);
            Assert.Contains("<PackageLicenseExpression>MIT</PackageLicenseExpression>", csproj, StringComparison.Ordinal);
            Assert.DoesNotContain("<PackageReference", csproj, StringComparison.Ordinal);
        }

        /// <summary>Proves the test csproj is a test project that references the library, not a package copy.</summary>
        [Fact]
        public void Tests_Csproj_ReferencesTheLibrary()
        {
            string csproj = ProjectFile(
                "AnointedAutomation.Deliverability.Tests",
                "AnointedAutomation.Deliverability.Tests.csproj");

            Assert.Contains("<IsTestProject>true</IsTestProject>", csproj, StringComparison.Ordinal);
            Assert.Contains(
                "<ProjectReference Include=\"..\\AnointedAutomation.Deliverability\\AnointedAutomation.Deliverability.csproj\" />",
                csproj,
                StringComparison.Ordinal);
        }

        /// <summary>Proves the csproj declares a <c>&lt;Version&gt;</c> element that holds a valid three-part version.</summary>
        /// <param name="csproj">The text of the project file.</param>
        private static void AssertValidVersion(string csproj)
        {
            Match match = Regex.Match(csproj, "<Version>([^<]+)</Version>", RegexOptions.CultureInvariant);
            Assert.True(match.Success, "Expected a <Version> element in the csproj.");
            string value = match.Groups[1].Value;
            Assert.True(
                Regex.IsMatch(value, @"^\d+\.\d+\.\d+$", RegexOptions.CultureInvariant),
                "Expected <Version> to hold a three-part version, but found '" + value + "'.");
        }

        /// <summary>Walks up from the test output folder to the repository root and reads one project file.</summary>
        /// <param name="project">The project folder under <c>dotnet/</c>.</param>
        /// <param name="fileName">The csproj file name.</param>
        /// <returns>The text of the project file.</returns>
        private static string ProjectFile(string project, string fileName)
        {
            DirectoryInfo? current = new DirectoryInfo(AppContext.BaseDirectory);
            while (current != null)
            {
                if (File.Exists(Path.Combine(current.FullName, "dotnet", "AnointedAutomation.sln")))
                {
                    string path = Path.Combine(current.FullName, "dotnet", project, fileName);
                    Assert.True(File.Exists(path), "Expected project file " + path + ".");
                    return File.ReadAllText(path);
                }
                current = current.Parent;
            }
            throw new InvalidOperationException(
                "Could not find dotnet/AnointedAutomation.sln above " + AppContext.BaseDirectory + ".");
        }
    }
}
