// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using Xunit;

namespace AnointedAutomation.APIMiddlewares.Tests
{
    /// <summary>
    /// Guards the AnointedAutomation.Templates pack: versions 1.0.0 to 1.0.2 shipped no templates because .gitignore
    /// hid every .template.config/template.json. Each folder under content/ must carry a committed template.json whose
    /// sourceName and UserSecretsId match its project file, and the pack must include those folders.
    /// </summary>
    public class TemplatePackTests
    {
        private static readonly string[] ExpectedShortNames = { "anointed-razor", "anointed-blazor" };

        private static string TemplatesDirectory()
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
            return Path.Combine(dir.FullName, "dotnet", "templates", "AnointedAutomation.Templates");
        }

        private static string[] ContentFolders()
        {
            return Directory.GetDirectories(Path.Combine(TemplatesDirectory(), "content"));
        }

        [Fact]
        public void ContentFolders_AreTheExpectedTemplates()
        {
            string[] names = ContentFolders().Select(d => new DirectoryInfo(d).Name).OrderBy(n => n, StringComparer.Ordinal).ToArray();
            Assert.Equal(ExpectedShortNames.OrderBy(n => n, StringComparer.Ordinal).ToArray(), names);
        }

        [Fact]
        public void EveryTemplate_HasTemplateJsonWithMatchingShortNameSourceNameAndUserSecretsId()
        {
            foreach (string folder in ContentFolders())
            {
                string shortName = Path.GetFileName(folder);
                string jsonPath = Path.Combine(folder, ".template.config", "template.json");
                Assert.True(File.Exists(jsonPath), jsonPath + " is missing (is .gitignore hiding it again?).");

                string[] projects = Directory.GetFiles(folder, "*.csproj");
                Assert.Single(projects);
                string projectText = File.ReadAllText(projects[0]);

                using (JsonDocument doc = JsonDocument.Parse(File.ReadAllText(jsonPath)))
                {
                    JsonElement root = doc.RootElement;
                    Assert.Equal(shortName, root.GetProperty("shortName").GetString());
                    Assert.Equal(Path.GetFileNameWithoutExtension(projects[0]), root.GetProperty("sourceName").GetString());

                    string? replaces = root.GetProperty("symbols").GetProperty("UserSecretsId").GetProperty("replaces").GetString();
                    Assert.False(string.IsNullOrWhiteSpace(replaces), shortName + " UserSecretsId.replaces is empty.");
                    Assert.Contains("<UserSecretsId>" + replaces + "</UserSecretsId>", projectText);
                }
            }
        }

        [Fact]
        public void TemplateJsonFiles_AreNotGitIgnored()
        {
            string gitignore = File.ReadAllText(Path.Combine(TemplatesDirectory(), "..", "..", "..", ".gitignore"));
            List<string> lines = gitignore.Split('\n').Select(l => l.Trim()).ToList();
            Assert.Contains("!.template.config/", lines);
            Assert.Contains("!**/.template.config/*.json", lines);
        }

        [Fact]
        public void TemplatesCsproj_PacksEveryContentFileIncludingTemplateConfig()
        {
            string csproj = File.ReadAllText(Path.Combine(TemplatesDirectory(), "AnointedAutomation.Templates.csproj"));
            Assert.Contains("<Content Include=\"content\**\*\"", csproj);
            Assert.Contains("<NoDefaultExcludes>true</NoDefaultExcludes>", csproj);
            Assert.DoesNotContain("template.config", csproj);
        }
    }
}
