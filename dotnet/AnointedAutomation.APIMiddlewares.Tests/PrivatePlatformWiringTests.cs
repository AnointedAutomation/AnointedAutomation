// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Xunit;

namespace AnointedAutomation.APIMiddlewares.Tests
{
    /// <summary>
    /// Owner decision (2026-12-09, issue #767): private platform wiring does not belong in this open source repo.
    /// The private coding-agent pipeline, its API routes and secrets, the private partner-portal playbook and our
    /// internal host and service names were removed. These tests fail if any of them comes back into the public tree.
    /// </summary>
    public class PrivatePlatformWiringTests
    {
        /// <summary>Private coding-agent wiring: the API routes, secrets and app identity of the deleted workflow.</summary>
        private static readonly string[] PrivateAgentMarkers =
        {
            "agent-token",
            "agent-office",
            "ANOINTED_AGENT_KEY",
            "AGENT_HANDOFF_PASSPHRASE",
            "ANOINTED_BOT_PRIVATE_KEY",
            "ANOINTED_BOT_APP_ID",
        };

        /// <summary>Internal hosts and services whose names must not appear in the public tree.</summary>
        private static readonly string[] PrivatePlatformNames = { "Railway", "Perilous", "Zendrop", "Printful" };

        /// <summary>Proves the private coding-agent workflow is gone and no workflow still calls its API or reads its secrets.</summary>
        [Fact]
        public void CodingAgentWorkflow_IsRemovedFromTheRepository()
        {
            string root = RepoRoot();
            Assert.False(File.Exists(Path.Combine(root, ".github", "workflows", "coding-agent.yml")));

            List<string> offenders = new List<string>();
            foreach (string file in Directory.GetFiles(Path.Combine(root, ".github", "workflows")))
            {
                string text = File.ReadAllText(file);
                foreach (string marker in PrivateAgentMarkers)
                {
                    if (text.Contains(marker, StringComparison.Ordinal))
                    {
                        offenders.Add(Path.GetFileName(file) + " mentions " + marker);
                    }
                }
            }
            Assert.Empty(offenders);
        }

        /// <summary>Proves the private partner-portal playbook is gone and no public document still links to it.</summary>
        [Fact]
        public async Task PartnerPortalPlaybook_IsRemovedAndNothingLinksIt()
        {
            string root = RepoRoot();
            Assert.False(File.Exists(Path.Combine(root, "docs", "PARTNER_PORTAL.md")));
            Assert.Empty(await Mentions(root, new[] { "PARTNER_PORTAL" }));
        }

        /// <summary>Proves the public docs and .NET sources no longer name our internal hosts, services or bulk-operation apps.</summary>
        [Fact]
        public async Task PublicDocsAndSources_DoNotNamePrivatePlatforms()
        {
            Assert.Empty(await Mentions(RepoRoot(), PrivatePlatformNames));
        }

        /// <summary>
        /// Shipped files only: build output, test projects (whose guard tests name what they forbid) and the Search
        /// package's stemming word list, which holds English words rather than names, are not public surface.
        /// </summary>
        private static bool IsScanned(string path)
        {
            string[] parts = path.Split(Path.DirectorySeparatorChar);
            return !parts.Contains("bin")
                && !parts.Contains("obj")
                && !parts.Contains("AnointedAutomation.Search")
                && !parts.Any(part => part.EndsWith(".Tests", StringComparison.Ordinal));
        }

        private static async Task<List<string>> Mentions(string root, IEnumerable<string> terms)
        {
            List<string> offenders = new List<string>();
            foreach (string file in await ScannedFiles(root))
            {
                string[] lines = await File.ReadAllLinesAsync(file);
                for (int i = 0; i < lines.Length; i++)
                {
                    foreach (string term in terms)
                    {
                        if (lines[i].Contains(term, StringComparison.Ordinal))
                        {
                            offenders.Add(Path.GetRelativePath(root, file) + ":" + (i + 1) + " mentions " + term);
                        }
                    }
                }
            }
            return offenders;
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

        /// <summary>Every file the public tree ships as documentation or source, without build output.</summary>
        private static async Task<IEnumerable<string>> ScannedFiles(string root)
        {
            IEnumerable<string> rootDocs = Directory.GetFiles(root, "*.md", SearchOption.TopDirectoryOnly);
            IEnumerable<string> docs = Directory.GetFiles(Path.Combine(root, "docs"), "*.md", SearchOption.AllDirectories);
            string[] llms = { Path.Combine(root, "llms.md"), Path.Combine(root, "llms.txt"), Path.Combine(root, "llms.json") };
            IEnumerable<string> dotnet = Directory.GetFiles(Path.Combine(root, "dotnet"), "*.*", SearchOption.AllDirectories)
                .Where(file => file.EndsWith(".cs", StringComparison.Ordinal) || file.EndsWith(".md", StringComparison.Ordinal));
            HashSet<string> shipped = await ShippedFiles(root);
            return rootDocs.Concat(docs).Concat(llms).Concat(dotnet).Where(IsScanned).Where(shipped.Contains);
        }

        /// <summary>
        /// Returns the full paths of the files that ship: the files tracked by git. Local scratch files such as
        /// TASK.md or a failure log are untracked and are not part of the public tree.
        /// </summary>
        private static async Task<HashSet<string>> ShippedFiles(string root)
        {
            ProcessStartInfo startInfo = new ProcessStartInfo("git")
            {
                WorkingDirectory = root,
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                UseShellExecute = false,
            };
            startInfo.ArgumentList.Add("ls-files");
            startInfo.ArgumentList.Add("--cached");
            startInfo.ArgumentList.Add("-z");

            using Process process = Process.Start(startInfo) ?? throw new InvalidOperationException("Could not start git ls-files.");
            Task<string> outputTask = process.StandardOutput.ReadToEndAsync();
            Task<string> errorTask = process.StandardError.ReadToEndAsync();
            using CancellationTokenSource cts = new CancellationTokenSource(TimeSpan.FromSeconds(30));
            try
            {
                await process.WaitForExitAsync(cts.Token);
            }
            catch (OperationCanceledException ex)
            {
                if (!process.HasExited)
                {
                    process.Kill(true);
                }
                throw new InvalidOperationException("git ls-files timed out.", ex);
            }
            string output = await outputTask;
            string error = await errorTask;
            if (process.ExitCode != 0)
            {
                throw new InvalidOperationException("git ls-files failed: " + error);
            }

            HashSet<string> files = new HashSet<string>(StringComparer.Ordinal);
            foreach (string relativePath in output.Split('\0', StringSplitOptions.RemoveEmptyEntries))
            {
                files.Add(Path.GetFullPath(Path.Combine(root, relativePath)));
            }
            return files;
        }
    }
}
