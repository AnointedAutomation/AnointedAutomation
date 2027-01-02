// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

// Coded by Takeria Thompson
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.IO.Compression;
using System.Text;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using Xunit;
using Xunit.Sdk;

namespace AnointedAutomation.Templates.Tests
{
    /// <summary>
    /// Guards the AnointedAutomation.Templates pack. Versions 1.0.0 to 1.0.2 shipped no templates because .gitignore hid
    /// every .template.config/template.json. These tests pack the project for real and ask git what it ignores.
    /// </summary>
    public class TemplatePackTests : IClassFixture<PackedTemplatesFixture>
    {
        private readonly PackedTemplatesFixture _packed;

        public TemplatePackTests(PackedTemplatesFixture packed)
        {
            _packed = packed;
        }

        [Fact]
        public void EveryContentFolder_HasTemplateJsonMatchingItsFolderNameAndProjectName()
        {
            string[] folders = Directory.GetDirectories(Path.Combine(TemplateRepoPaths.TemplatesProjectDirectory(), "content"));
            Assert.Equal(2, folders.Length);
            foreach (string folder in folders)
            {
                string shortName = Path.GetFileName(folder);
                string[] projects = Directory.GetFiles(folder, "*.csproj");
                Assert.Single(projects);
                string jsonPath = Path.Combine(folder, ".template.config", "template.json");
                Assert.True(File.Exists(jsonPath), jsonPath + " is missing.");
                using (JsonDocument doc = JsonDocument.Parse(File.ReadAllText(jsonPath)))
                {
                    Assert.Equal(shortName, doc.RootElement.GetProperty("shortName").GetString());
                    Assert.Equal(Path.GetFileNameWithoutExtension(projects[0]), doc.RootElement.GetProperty("sourceName").GetString());
                }
            }
        }

        [Theory]
        [InlineData("anointed-razor", "AnointedRazorApp")]
        [InlineData("anointed-blazor", "AnointedBlazorApp")]
        public void PackedNupkg_ContainsParsableTemplateJsonWithExpectedNames(string shortName, string sourceName)
        {
            string entryName = "content/" + shortName + "/.template.config/template.json";
            using (ZipArchive archive = ZipFile.OpenRead(_packed.NupkgPath))
            {
                ZipArchiveEntry? entry = archive.GetEntry(entryName);
                if (entry == null)
                {
                    throw new XunitException(entryName + " is missing from " + Path.GetFileName(_packed.NupkgPath) + ".");
                }
                using (Stream stream = entry.Open())
                using (JsonDocument doc = JsonDocument.Parse(stream))
                {
                    Assert.Equal(shortName, doc.RootElement.GetProperty("shortName").GetString());
                    Assert.Equal(sourceName, doc.RootElement.GetProperty("sourceName").GetString());
                }
            }
        }

        [Theory]
        [InlineData("anointed-razor")]
        [InlineData("anointed-blazor")]
        public async Task TemplateJson_IsNotIgnoredByGit(string shortName)
        {
            string repoRoot = TemplateRepoPaths.RepositoryRoot();
            string relative = "dotnet/templates/AnointedAutomation.Templates/content/" + shortName + "/.template.config/template.json";
            ProcessResult result = await ProcessRunner.RunAsync("git", new[] { "check-ignore", "-q", "--", relative }, repoRoot);

            // git check-ignore exits 0 when the path is ignored, 1 when it is not, and 128 on a real error.
            Assert.True(result.ExitCode == 1, relative + " is ignored by git or git failed (exit " + result.ExitCode + "): " + result.Output);
        }
    }
}
