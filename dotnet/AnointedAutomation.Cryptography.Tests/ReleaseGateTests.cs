// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.IO;
using System.Text.Json;
using System.Xml.Linq;
using Xunit;

namespace AnointedAutomation.Cryptography.Tests
{
    /// <summary>
    /// Guards the release gate of the end to end encrypted chat: nothing from it may be published until
    /// <c>docs/CHAT_SECURITY.md</c> reads <c>Decision: approved for release</c>. The gate page is the single input, so
    /// flipping the decision and registering the package in the publish files has to happen in the same change, and a
    /// publish file that names the package early fails the cryptography test run in <c>build-and-test.yml</c> instead of
    /// shipping unreviewed cryptography.
    /// </summary>
    public class ReleaseGateTests
    {
        /// <summary>The package id this guard protects, and the one the publish files would name.</summary>
        private const string PackageId = "AnointedAutomation.Cryptography";

        /// <summary>The project file marker the publish lists name, relative to <c>dotnet/</c>.</summary>
        private const string ProjectPath = "AnointedAutomation.Cryptography/AnointedAutomation.Cryptography.csproj";

        /// <summary>Every file that registers a package for publishing, relative to the repository root.</summary>
        private static readonly string[] PublishFiles = new string[]
        {
            "dotnet/publish-packages.sh",
            ".github/workflows/nuget-publish.yml",
            ".github/workflows/version-increment.yml",
            "dotnet/PUBLISHING.md",
            "README.md",
            "llms.txt",
            "llms.md",
            "llms.json"
        };

        /// <summary>
        /// Proves the gate page carries exactly one decision line with one of the two allowed values, so the rest of
        /// this guard reads an unambiguous input instead of guessing what the reviewer meant.
        /// </summary>
        [Fact]
        public void GatePage_StatesOneDecision()
        {
            // Arrange
            string root = RepoRoot();
            string[] lines = File.ReadAllLines(Path.Combine(root, "docs", "CHAT_SECURITY.md"));
            List<string> decisions = new List<string>();
            for (int i = 0; i < lines.Length; i++)
            {
                if (lines[i].StartsWith("Decision:", StringComparison.Ordinal))
                {
                    decisions.Add(lines[i].Substring("Decision:".Length).Trim());
                }
            }

            // Act
            bool known = decisions.Count == 1
                && (string.Equals(decisions[0], "not approved", StringComparison.Ordinal)
                    || string.Equals(decisions[0], "approved for release", StringComparison.Ordinal));

            // Assert
            Assert.True(
                known,
                "docs/CHAT_SECURITY.md must carry exactly one 'Decision:' line reading 'not approved' or"
                + " 'approved for release', found "
                + decisions.Count
                + ": "
                + string.Join(" | ", decisions));
        }

        /// <summary>
        /// Proves every publish file names the package exactly when the gate reads approved, and none of them names it
        /// while the gate reads not approved, which is the rule the chat epic sets for its first public release.
        /// </summary>
        [Fact]
        public void PublishLists_NameTheCryptographyPackage_ExactlyWhenTheGateIsApproved()
        {
            // Arrange
            string root = RepoRoot();
            bool approved = IsApprovedForRelease(root);

            // Act
            List<string> naming = FilesNamingThePackage(root);

            // Assert
            int expected = approved ? PublishFiles.Length : 0;
            Assert.True(
                naming.Count == expected,
                "The gate reads "
                + (approved ? "approved for release" : "not approved")
                + ", so "
                + expected
                + " of the "
                + PublishFiles.Length
                + " publish files must name "
                + PackageId
                + "; these do ("
                + naming.Count
                + "): "
                + (naming.Count == 0 ? "none" : string.Join(", ", naming)));
        }

        /// <summary>
        /// Proves the cryptography project is packable exactly when the gate reads approved, so an accidental
        /// <c>IsPackable</c> flip cannot produce a package before the review and the outside audit are done.
        /// </summary>
        [Fact]
        public void ProjectFile_IsPackable_ExactlyWhenTheGateIsApproved()
        {
            // Arrange
            string root = RepoRoot();
            bool approved = IsApprovedForRelease(root);
            XDocument project = XDocument.Load(Path.Combine(root, "dotnet", ProjectPath));
            Assert.NotNull(project.Root);

            // Act
            string? packable = null;
            foreach (XElement group in project.Root.Elements("PropertyGroup"))
            {
                foreach (XElement element in group.Elements("IsPackable"))
                {
                    packable = element.Value.Trim();
                }
            }

            // Assert
            bool isPackable = packable != null && string.Equals(packable, "true", StringComparison.OrdinalIgnoreCase);
            Assert.True(
                isPackable == approved,
                "The gate reads "
                + (approved ? "approved for release" : "not approved")
                + " but IsPackable is "
                + (packable != null ? "'" + packable + "'" : "absent (defaults to true)"));
        }

        /// <summary>
        /// Finds the repository root by walking up from the test binaries to the folder holding the solution.
        /// </summary>
        private static string RepoRoot()
        {
            DirectoryInfo? directory = new DirectoryInfo(AppContext.BaseDirectory);
            while (directory != null
                && !File.Exists(Path.Combine(directory.FullName, "dotnet", "AnointedAutomation.sln")))
            {
                directory = directory.Parent;
            }
            if (directory == null)
            {
                throw new InvalidOperationException(
                    "dotnet/AnointedAutomation.sln not found above " + AppContext.BaseDirectory + ".");
            }
            return directory.FullName;
        }

        /// <summary>
        /// Reads the release decision out of the gate page.
        /// </summary>
        private static bool IsApprovedForRelease(string root)
        {
            string[] lines = File.ReadAllLines(Path.Combine(root, "docs", "CHAT_SECURITY.md"));
            for (int i = 0; i < lines.Length; i++)
            {
                if (lines[i].StartsWith("Decision:", StringComparison.Ordinal))
                {
                    return string.Equals(
                        lines[i].Substring("Decision:".Length).Trim(),
                        "approved for release",
                        StringComparison.Ordinal);
                }
            }
            return false;
        }

        /// <summary>
        /// Lists the publish files that register the cryptography package, using the marker each file uses for a
        /// package entry so a dependency mention in prose does not count as a registration.
        /// </summary>
        private static List<string> FilesNamingThePackage(string root)
        {
            List<string> naming = new List<string>();

            string scripts = File.ReadAllText(Path.Combine(root, "dotnet", "publish-packages.sh"));
            if (scripts.Contains(ProjectPath, StringComparison.Ordinal))
            {
                naming.Add("dotnet/publish-packages.sh");
            }

            string nugetPublish = File.ReadAllText(Path.Combine(root, ".github", "workflows", "nuget-publish.yml"));
            if (nugetPublish.Contains(ProjectPath, StringComparison.Ordinal))
            {
                naming.Add(".github/workflows/nuget-publish.yml");
            }

            string versionIncrement = File.ReadAllText(Path.Combine(root, ".github", "workflows", "version-increment.yml"));
            if (versionIncrement.Contains(ProjectPath, StringComparison.Ordinal))
            {
                naming.Add(".github/workflows/version-increment.yml");
            }

            string publishing = File.ReadAllText(Path.Combine(root, "dotnet", "PUBLISHING.md"));
            if (publishing.Contains("nuget.org/packages/" + PackageId, StringComparison.Ordinal))
            {
                naming.Add("dotnet/PUBLISHING.md");
            }

            string readme = File.ReadAllText(Path.Combine(root, "README.md"));
            if (readme.Contains("nuget.org/packages/" + PackageId, StringComparison.Ordinal))
            {
                naming.Add("README.md");
            }

            string index = File.ReadAllText(Path.Combine(root, "llms.txt"));
            if (index.Contains("[" + PackageId + "](", StringComparison.Ordinal))
            {
                naming.Add("llms.txt");
            }

            string guide = File.ReadAllText(Path.Combine(root, "llms.md"));
            if (guide.Contains("[" + PackageId + "](", StringComparison.Ordinal))
            {
                naming.Add("llms.md");
            }

            using (JsonDocument json = JsonDocument.Parse(File.ReadAllText(Path.Combine(root, "llms.json"))))
            {
                foreach (JsonElement package in json.RootElement.GetProperty("packages").EnumerateArray())
                {
                    JsonElement id;
                    if (package.TryGetProperty("id", out id)
                        && string.Equals(id.GetString(), PackageId, StringComparison.Ordinal))
                    {
                        naming.Add("llms.json");
                        break;
                    }
                }
            }

            return naming;
        }
    }
}
