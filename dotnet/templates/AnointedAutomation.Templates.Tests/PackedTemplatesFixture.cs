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

    /// <summary>Runs dotnet pack once on the Templates project into a temporary folder and exposes the nupkg.</summary>
    public sealed class PackedTemplatesFixture : IAsyncLifetime
    {
        private string _outputDirectory = string.Empty;

        public string NupkgPath { get; private set; } = string.Empty;

        public Task DisposeAsync()
        {
            if (Directory.Exists(_outputDirectory))
            {
                Directory.Delete(_outputDirectory, true);
            }
            return Task.CompletedTask;
        }

        public async Task InitializeAsync()
        {
            _outputDirectory = Path.Combine(Path.GetTempPath(), "anointed-templates-pack-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(_outputDirectory);
            string project = Path.Combine(TemplateRepoPaths.TemplatesProjectDirectory(), "AnointedAutomation.Templates.csproj");
            ProcessResult result = await ProcessRunner.RunAsync(
                "dotnet",
                new[] { "pack", project, "--disable-build-servers", "--configuration", "Release", "--output", _outputDirectory, "--nologo" },
                TemplateRepoPaths.TemplatesProjectDirectory());
            Assert.True(result.ExitCode == 0, "dotnet pack failed (exit " + result.ExitCode + "): " + result.Output);

            string[] packages = Directory.GetFiles(_outputDirectory, "AnointedAutomation.Templates.*.nupkg");
            Assert.Single(packages);
            NupkgPath = packages[0];
        }
    }
}
