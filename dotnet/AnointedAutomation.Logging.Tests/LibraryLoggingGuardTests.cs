// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me on 2026-11-29 Jesus is King ✝️
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Xunit;

namespace AnointedAutomation.Logging.Tests
{
    /// <summary>
    /// Owner rule (2026-11-28, #591): every library in this repo logs only through AnointedAutomation.Logging
    /// (<c>LogMessage</c>), never Microsoft.Extensions.Logging or the OWIN logger. There is no baseline: the only
    /// exceptions are the framework bridge (<c>AnointedAutomation.Logging</c>, which implements ILogger on top of
    /// LogMessage for third-party SDKs) and the Voice.Host program wiring.
    /// </summary>
    public class LibraryLoggingGuardTests
    {
        private static readonly string[] BridgeProjects =
        {
            "AnointedAutomation.Logging",
            "AnointedAutomation.Voice.Host",
        };

        private static readonly string[] ForbiddenInSource =
        {
            "Microsoft.Extensions.Logging",
            "Microsoft.Owin.Logging",
            "ILogger",
            "ILoggerFactory",
            "AddLogging(",
        };

        private static string DotnetRoot()
        {
            DirectoryInfo? directory = new DirectoryInfo(AppContext.BaseDirectory);
            while (directory != null)
            {
                if (File.Exists(Path.Combine(directory.FullName, "AnointedAutomation.sln")))
                {
                    return directory.FullName;
                }
                directory = directory.Parent;
            }
            throw new InvalidOperationException("AnointedAutomation.sln was not found above " + AppContext.BaseDirectory + ".");
        }

        /// <summary>Library project folders: AnointedAutomation.* that hold a csproj, are not tests and are not the bridge.</summary>
        private static List<string> LibraryProjects()
        {
            string root = DotnetRoot();
            List<string> libraries = Directory.GetDirectories(root, "AnointedAutomation.*")
                .Where(dir => !Path.GetFileName(dir).EndsWith(".Tests", StringComparison.Ordinal))
                .Where(dir => !BridgeProjects.Contains(Path.GetFileName(dir), StringComparer.Ordinal))
                .Where(dir => Directory.GetFiles(dir, "*.csproj").Length > 0)
                .ToList();
            Assert.NotEmpty(libraries);
            return libraries;
        }

        private static bool InBuildOutput(string path)
        {
            string normalized = path.Replace('\\', '/');
            return normalized.Contains("/obj/", StringComparison.Ordinal) || normalized.Contains("/bin/", StringComparison.Ordinal);
        }

        [Fact]
        public void LibraryProjects_DoNotReferenceMicrosoftLoggingPackages()
        {
            List<string> offenders = new List<string>();
            foreach (string project in LibraryProjects())
            {
                foreach (string csproj in Directory.GetFiles(project, "*.csproj"))
                {
                    foreach (string line in File.ReadAllLines(csproj))
                    {
                        if (line.Contains("PackageReference", StringComparison.Ordinal)
                            && (line.Contains("Microsoft.Extensions.Logging", StringComparison.Ordinal) || line.Contains("Microsoft.Owin.Logging", StringComparison.Ordinal)))
                        {
                            offenders.Add(Path.GetFileName(csproj) + ": " + line.Trim());
                        }
                    }
                }
            }
            Assert.True(offenders.Count == 0, "Library projects must log through AnointedAutomation.Logging only:" + Environment.NewLine + string.Join(Environment.NewLine, offenders));
        }

        [Fact]
        public void LibrarySource_DoesNotUseMicrosoftOrOwinLogging()
        {
            List<string> offenders = new List<string>();
            foreach (string project in LibraryProjects())
            {
                foreach (string file in Directory.GetFiles(project, "*.cs", SearchOption.AllDirectories).Where(f => !InBuildOutput(f)))
                {
                    string[] lines = File.ReadAllLines(file);
                    for (int i = 0; i < lines.Length; i++)
                    {
                        string line = lines[i];
                        string code = line.TrimStart();
                        if (code.StartsWith("//", StringComparison.Ordinal) || code.StartsWith("///", StringComparison.Ordinal) || code.StartsWith("*", StringComparison.Ordinal))
                        {
                            continue;
                        }
                        if (ForbiddenInSource.Any(token => line.Contains(token, StringComparison.Ordinal)))
                        {
                            offenders.Add(Path.GetRelativePath(DotnetRoot(), file) + ":" + (i + 1) + ": " + code);
                        }
                    }
                }
            }
            Assert.True(offenders.Count == 0, "Library code must log through LogMessage only:" + Environment.NewLine + string.Join(Environment.NewLine, offenders));
        }
    }
}
