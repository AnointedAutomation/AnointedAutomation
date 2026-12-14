// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

// Coded by Takeria Thompson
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
    /// LogMessage for third-party SDKs).
    /// </summary>
    public class LibraryLoggingGuardTests
    {
        private static readonly string[] BridgeProjects =
        {
            "AnointedAutomation.Logging",
        };

        /// <summary>
        /// Projects that are not libraries in this rule's sense: they never log, they report diagnostics. AA0005
        /// recognizes a logger by symbol, so the Microsoft.Extensions.Logging names sit in its default logger list as
        /// string data, and the code-fix project deliberately holds the same names; scanning either would be a false
        /// positive. Every real library source is still scanned.
        /// </summary>
        private static readonly string[] NonLoggingProjects =
        {
            "AnointedAutomation.Analyzers",
            "AnointedAutomation.Analyzers.CodeFixes",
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

        /// <summary>Library project folders: AnointedAutomation.* that hold a csproj, are not tests, are not the bridge and are not analyzers.</summary>
        private static List<string> LibraryProjects()
        {
            string root = DotnetRoot();
            List<string> libraries = Directory.GetDirectories(root, "AnointedAutomation.*")
                .Where(dir => !new DirectoryInfo(dir).Name.EndsWith(".Tests", StringComparison.Ordinal))
                .Where(dir => !BridgeProjects.Contains(new DirectoryInfo(dir).Name, StringComparer.Ordinal))
                .Where(dir => !NonLoggingProjects.Contains(new DirectoryInfo(dir).Name, StringComparer.Ordinal))
                .Where(dir => Directory.GetFiles(dir, "*.csproj").Length > 0)
                .ToList();
            Assert.NotEmpty(libraries);
            return libraries;
        }

        /// <summary>
        /// Proves the exemption is exact: the analyzer projects are skipped because they hold logging identifiers as
        /// data, while real libraries such as Cryptography and SSO are still scanned, so the rule keeps its teeth.
        /// </summary>
        [Fact]
        public void LibraryProjects_ExcludeTheAnalyzerProjectsButKeepRealLibraries()
        {
            List<string> names = LibraryProjects().Select(path => new DirectoryInfo(path).Name).ToList();
            Assert.DoesNotContain("AnointedAutomation.Analyzers", names);
            Assert.DoesNotContain("AnointedAutomation.Analyzers.CodeFixes", names);
            Assert.Contains("AnointedAutomation.Cryptography", names);
            Assert.Contains("AnointedAutomation.SSO", names);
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
                        if (code.StartsWith("//", StringComparison.Ordinal) || code.StartsWith("*", StringComparison.Ordinal))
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
