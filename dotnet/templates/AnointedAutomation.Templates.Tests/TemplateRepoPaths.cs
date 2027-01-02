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

    internal static class TemplateRepoPaths
    {
        private const string ProjectRelative = "dotnet/templates/AnointedAutomation.Templates/AnointedAutomation.Templates.csproj";

        public static string RepositoryRoot()
        {
            DirectoryInfo? dir = new DirectoryInfo(AppContext.BaseDirectory);
            while (dir != null && !File.Exists(Path.Combine(dir.FullName, ProjectRelative)))
            {
                dir = dir.Parent;
            }
            if (dir == null)
            {
                throw new InvalidOperationException(ProjectRelative + " not found above " + AppContext.BaseDirectory + ".");
            }
            return dir.FullName;
        }

        public static string TemplatesProjectDirectory()
        {
            return Path.Combine(RepositoryRoot(), "dotnet", "templates", "AnointedAutomation.Templates");
        }
    }
}
