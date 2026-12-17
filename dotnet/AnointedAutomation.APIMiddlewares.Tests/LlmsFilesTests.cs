// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

// Edited by Takeria Thompson
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Xml.Linq;
using Xunit;

namespace AnointedAutomation.APIMiddlewares.Tests
{
    /// <summary>
    /// Guards the repository's machine-readable package index: llms.json must parse, and every package it lists
    /// must appear with the same version in llms.md and llms.txt so the three files never drift apart.
    /// </summary>
    public class LlmsFilesTests
    {

        /// <summary>
        /// Proves llms.json is valid JSON with a non-empty packages array and a fileHeader, so an AI client can parse
        /// the package index at all.
        /// </summary>
        [Fact]
        public void LlmsJson_Parses()
        {
            using (JsonDocument doc = JsonDocument.Parse(File.ReadAllText(Path.Combine(RepoRoot(), "llms.json"))))
            {
                Assert.True(doc.RootElement.GetProperty("packages").GetArrayLength() > 0);
                Assert.False(string.IsNullOrWhiteSpace(doc.RootElement.GetProperty("fileHeader").GetString()));
            }
        }

        /// <summary>
        /// Proves every version llms.json lists for a .NET package is the version that package's project file declares,
        /// so a version bump cannot leave the AI-facing files on the old number (a package was bumped with the
        /// index still saying the old number). Packages the index does not list are not required to be there.
        /// </summary>
        [Fact]
        public void LlmsJson_VersionsMatchEveryProjectFile()
        {
            string root = RepoRoot();
            var projectVersions = new Dictionary<string, string>(StringComparer.Ordinal);
            foreach (string file in Directory.GetFiles(Path.Combine(root, "dotnet"), "*.csproj", SearchOption.AllDirectories))
            {
                XDocument doc = XDocument.Load(file);
                Assert.NotNull(doc.Root);
                XElement? version = doc.Root.Elements("PropertyGroup").Elements("Version").FirstOrDefault();
                if (version != null)
                {
                    projectVersions[Path.GetFileNameWithoutExtension(file)] = version.Value.Trim();
                }
            }

            Assert.NotEmpty(projectVersions);

            int compared = 0;
            using (JsonDocument doc = JsonDocument.Parse(File.ReadAllText(Path.Combine(root, "llms.json"))))
            {
                foreach (JsonElement package in doc.RootElement.GetProperty("packages").EnumerateArray())
                {
                    string id = RequireString(package, "id");
                    if (!projectVersions.TryGetValue(id, out string? projectVersion))
                    {
                        continue;
                    }

                    compared++;
                    string indexedVersion = RequireString(package, "version");
                    Assert.True(
                        string.Equals(indexedVersion, projectVersion, StringComparison.Ordinal),
                        id + " is " + indexedVersion + " in llms.json but " + projectVersion + " in its project file.");
                }
            }

            Assert.True(compared > 0, "llms.json lists no .NET package whose project file was found.");
        }

        /// <summary>
        /// Proves every package and version llms.json lists also has its "### id version" heading in llms.md and a
        /// "Version x," entry in llms.txt, so the three AI-facing files never disagree about a package or its version.
        /// </summary>
        [Fact]
        public void LlmsMarkdownAndText_ListEveryJsonPackageAtTheSameVersion()
        {
            string root = RepoRoot();
            string[] md = File.ReadAllLines(Path.Combine(root, "llms.md"));
            string[] txt = File.ReadAllLines(Path.Combine(root, "llms.txt"));
            using (JsonDocument doc = JsonDocument.Parse(File.ReadAllText(Path.Combine(root, "llms.json"))))
            {
                foreach (JsonElement package in doc.RootElement.GetProperty("packages").EnumerateArray())
                {
                    string id = RequireString(package, "id");
                    string version = RequireString(package, "version");
                    string heading = "### " + id + " " + version;
                    Assert.True(md.Any(line => string.Equals(line.Trim(), heading, StringComparison.Ordinal)), "llms.md has no \"" + heading + "\" heading.");
                    string link = "- [" + id + "](";
                    Assert.True(
                        txt.Any(line => line.StartsWith(link, StringComparison.Ordinal) && line.Contains("Version " + version + ",", StringComparison.Ordinal)),
                        "llms.txt has no entry for " + id + " at version " + version + ".");
                }
            }
        }
        private static string RepoRoot()
        {
            DirectoryInfo? dir = new DirectoryInfo(AppContext.BaseDirectory);
            while (dir != null && !File.Exists(Path.Combine(dir.FullName, "llms.json")))
            {
                dir = dir.Parent;
            }
            if (dir == null)
            {
                throw new InvalidOperationException("llms.json not found above " + AppContext.BaseDirectory + ".");
            }
            return dir.FullName;
        }

        private static string RequireString(JsonElement element, string property)
        {
            string? value = element.GetProperty(property).GetString();
            Assert.False(string.IsNullOrWhiteSpace(value), "llms.json package has no " + property + ".");
            return value;
        }
    }
}
