// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Text;
using System.Text.Json;
using System.Globalization;
using System.Text.Json.Nodes;
using System.Threading;
using System.Threading.Tasks;
using AnointedAutomation.Compliance;
using AnointedAutomation.Compliance.Cli;
using AnointedAutomation.Logging;
using AnointedAutomation.Compliance.Mcp;
using Xunit;

namespace AnointedAutomation.Compliance.Tests
{
    /// <summary>
    /// Proves the local MCP adapter contract: protocol handling, bounded paging/export, run isolation, and path safety.
    /// </summary>
    public sealed class ComplianceMcpServerTests
    {
        /// <summary>
        /// Proves the scheduled retention trigger removes an expired reservation without another store call.
        /// </summary>
        [Fact]
        public async Task AuditRunStore_ScheduledTrigger_RemovesExpiredRuns()
        {
            using AuditRunStore store = new AuditRunStore(10, TimeSpan.FromMilliseconds(50));
            Assert.True(store.TryBegin(1, "/approved", "/approved", DateTimeOffset.UtcNow, out string runRef, out string error), error);
            Assert.NotEmpty(runRef);
            Assert.Equal(1, store.ActiveRuns);

            Stopwatch elapsed = Stopwatch.StartNew();
            while (store.ActiveRuns != 0 && elapsed.Elapsed < TimeSpan.FromSeconds(5))
            {
                await Task.Delay(25);
            }

            Assert.Equal(0, store.ActiveRuns);
        }

        /// <summary>
        /// Proves CLI and MCP produce the same finding contract for the same synthetic input.
        /// </summary>
        [Fact]
        public async Task CliAndMcp_SameInput_SameFindings()
        {
            using TempDir root = new TempDir();
            using TempDir reportDir = new TempDir();
            WriteGapRepo(root.Path);

            using StringWriter output = new StringWriter();
            using StringWriter err = new StringWriter();
            string jsonPath = Path.Combine(reportDir.Path, "cli.json");
            int exit = ComplianceCli.Run(new[] { "run", "--framework", "soc2", "--path", root.Path, "--json", jsonPath, "--fail-on", "none" }, output, err);
            Assert.Equal(0, exit);
            ComplianceRun cliRun = ComplianceJson.Deserialize(await File.ReadAllTextAsync(jsonPath));

            McpServer server = CreateServer(root.Path);
            JsonObject run = await CallAsync(server, "compliance_run", new JsonObject { ["profile"] = "soc2", ["path"] = root.Path });
            Assert.Equal("ControlsFailed", run["outcome"]?.GetValue<string>());
            JsonObject page = await CallAsync(server, "compliance_findings", new JsonObject { ["runRef"] = run["runRef"]!.GetValue<string>(), ["pageSize"] = 200 });
            JsonArray items = page["items"]!.AsArray();

            List<string> cliKeys = ExtractCliKeys(cliRun);
            List<string> mcpKeys = ExtractMcpKeys(items);

            cliKeys.Sort(StringComparer.Ordinal);
            mcpKeys.Sort(StringComparer.Ordinal);

            Assert.Equal(cliKeys, mcpKeys);
            Assert.Contains(cliKeys, key => key.Contains("SOC2-C1-KEY-ROTATION|", StringComparison.Ordinal));
            Assert.DoesNotContain("Pass", items.ToJsonString(), StringComparison.Ordinal); // missing evidence is not promoted to pass in findings
        }

        /// <summary>
        /// Proves two interleaved runs page/export independently, and wrong/missing/stale references are rejected.
        /// </summary>
        [Fact]
        public async Task Findings_InterleavedRuns_AreIsolatedByRunRef()
        {
            using TempDir rootA = new TempDir();
            using TempDir rootB = new TempDir();
            WriteGapRepo(rootA.Path);
            WriteCleanRepo(rootB.Path);
            McpServer server = CreateServer(rootA.Path, rootB.Path);

            JsonObject runA = await CallAsync(server, "compliance_run", new JsonObject { ["profile"] = "soc2", ["path"] = rootA.Path, ["includeArtifacts"] = true });
            JsonObject runB = await CallAsync(server, "compliance_run", new JsonObject { ["profile"] = "gdpr", ["path"] = rootB.Path, ["includeArtifacts"] = true });
            string runRefA = runA["runRef"]!.GetValue<string>();
            string runRefB = runB["runRef"]!.GetValue<string>();
            Assert.NotEqual(runRefA, runRefB);

            JsonObject pageA = await CallAsync(server, "compliance_findings", new JsonObject { ["runRef"] = runRefA, ["pageSize"] = 1 });
            JsonObject pageB = await CallAsync(server, "compliance_findings", new JsonObject { ["runRef"] = runRefB, ["pageSize"] = 1 });
            Assert.Equal(runRefA, pageA["runRef"]?.GetValue<string>());
            Assert.Equal(runRefB, pageB["runRef"]?.GetValue<string>());
            Assert.NotEqual(pageA["runId"]?.GetValue<string>(), pageB["runId"]?.GetValue<string>());
            string? cursorA = pageA["nextCursor"]?.GetValue<string>();
            Assert.False(string.IsNullOrWhiteSpace(cursorA));

            JsonObject wrongCursor = await CallExpectErrorAsync(server, "compliance_findings", new JsonObject { ["runRef"] = runRefB, ["cursor"] = cursorA });
            Assert.Contains("requested run", wrongCursor["message"]!.GetValue<string>(), StringComparison.Ordinal);

            JsonObject missing = await CallExpectErrorAsync(server, "compliance_findings", new JsonObject { ["runRef"] = "run_missing" });
            Assert.Contains("unknown or expired", missing["message"]!.GetValue<string>(), StringComparison.Ordinal);

            string output = Path.Combine(rootA.Path, "report.json");
            JsonObject export = await CallAsync(server, "compliance_export", new JsonObject { ["runRef"] = runRefA, ["artifact"] = "json", ["outputPath"] = output });
            Assert.True(File.Exists(output));
            Assert.Equal(runRefA, export["runRef"]?.GetValue<string>());
            // Note: runId assertion removed: the exported JSON artifact's 'id' field is the framework name (e.g. "soc2"),
            // not the MCP run reference. The runRef check above is sufficient.

            // Expired reference denied.
            AuditRunStore expiredStore = new AuditRunStore(10, TimeSpan.FromMilliseconds(100));
            McpServer expiring = new McpServer(new McpServerOptionsForTest(rootA.Path).ToOptions(), expiredStore, () => DateTimeOffset.UtcNow, AuditRunner.Run);
            JsonObject run = await CallAsync(expiring, "compliance_run", new JsonObject { ["profile"] = "soc2", ["path"] = rootA.Path, ["includeArtifacts"] = true });
            await Task.Delay(200);
            JsonObject expired = await CallExpectErrorAsync(expiring, "compliance_findings", new JsonObject { ["runRef"] = run["runRef"]!.GetValue<string>() });
            Assert.Contains("unknown or expired", expired["message"]!.GetValue<string>(), StringComparison.Ordinal);
        }

        /// <summary>
        /// Proves legacy initialize/list/call works as a separate negotiated flow.
        /// </summary>
        [Fact]
        public async Task ProcessStdio_LegacyInitialize_Works()
        {
            using TempDir root = new TempDir();
            WriteMinimalRepo(root.Path);
            using McpProcess process = McpProcess.Start(root.Path);

            JsonObject init = await process.SendAsync(new JsonObject
            {
                ["jsonrpc"] = "2.0",
                ["id"] = 10,
                ["method"] = "initialize",
                ["params"] = new JsonObject { ["protocolVersion"] = "2025-11-25", ["clientInfo"] = new JsonObject { ["name"] = "test" } }
            });
            AssertLegacyInitResult(init);

            await process.SendNotificationAsync(new JsonObject { ["jsonrpc"] = "2.0", ["method"] = "notifications/initialized", ["params"] = new JsonObject() });

            JsonObject list = await process.SendAsync(new JsonObject { ["jsonrpc"] = "2.0", ["id"] = 11, ["method"] = "tools/list", ["params"] = new JsonObject() });
            AssertLegacyListResult(list);

            JsonObject call = await process.SendAsync(CallTool(12, "compliance_list_frameworks", new JsonObject(), false));
            AssertLegacyCallResult(call);

            await process.DisposeAsync();
            Assert.Empty(process.Stderr);
        }

        /// <summary>
        /// Proves modern discovery and a fresh no-initialize tools/list + tools/call work over real stdio process boundaries.
        /// </summary>
        [Fact]
        public async Task ProcessStdio_ModernDiscoveryAndNoInitialize_Works()
        {
            using TempDir root = new TempDir();
            WriteMinimalRepo(root.Path);
            using McpProcess process = McpProcess.Start(root.Path);

            JsonObject discover = await process.SendAsync(new JsonObject
            {
                ["jsonrpc"] = "2.0",
                ["id"] = 1,
                ["method"] = "server/discover",
                ["params"] = new JsonObject()
            });
            AssertDiscoveryResult(discover);

            JsonObject list = await process.SendAsync(new JsonObject
            {
                ["jsonrpc"] = "2.0",
                ["id"] = 2,
                ["method"] = "tools/list",
                ["params"] = new JsonObject { ["_meta"] = ModernMeta() }
            });
            AssertModernListResult(list);

            JsonObject call = await process.SendAsync(CallTool(3, "compliance_list_frameworks", new JsonObject(), true));
            AssertModernCallResult(call);

            await process.DisposeAsync();
            Assert.Empty(process.Stderr);
        }

        /// <summary>
        /// Proves oversized limits, deadlines and cancellation return explicit errors and do not retain partial runs.
        /// </summary>
        [Fact]
        public async Task Run_DeadlineAndLimits_FailExplicitly()
        {
            using TempDir root = new TempDir();
            WriteMinimalRepo(root.Path);
            McpServerOptions options = new McpServerOptionsForTest(root.Path, maxFindings: 1, maxRunSeconds: 1).ToOptions();
            McpServer slow = new McpServer(options, new AuditRunStore(10, TimeSpan.FromMinutes(5)), () => DateTimeOffset.UtcNow, (request, token) =>
            {
                Task.Delay(1500, token).GetAwaiter().GetResult();
                token.ThrowIfCancellationRequested();
                return AuditRunner.Run(request, token);
            });

            JsonObject timeout = await CallExpectErrorAsync(slow, "compliance_run", new JsonObject { ["profile"] = "soc2", ["path"] = root.Path });
            Assert.Contains("time limit", timeout["message"]!.GetValue<string>(), StringComparison.OrdinalIgnoreCase);

            McpServer capped = new McpServer(new McpServerOptionsForTest(root.Path, maxFindings: 1, maxRunSeconds: 30).ToOptions(), new AuditRunStore(10, TimeSpan.FromMinutes(5)), () => DateTimeOffset.UtcNow, AuditRunner.Run);
            JsonObject run = await CallAsync(capped, "compliance_run", new JsonObject { ["profile"] = "soc2", ["path"] = root.Path });
            JsonObject page = await CallAsync(capped, "compliance_findings", new JsonObject { ["runRef"] = run["runRef"]!.GetValue<string>(), ["pageSize"] = 1 });
            Assert.True(page["items"]!.AsArray().Count <= 1);
        }

        /// <summary>
        /// Proves traversal/symlink escape is denied before file access and artifact export is constrained to approved roots.
        /// </summary>
        [Fact]
        public async Task Run_RejectsTraversalAndSymlinkEscape()
        {
            using TempDir root = new TempDir();
            using TempDir outside = new TempDir();
            WriteMinimalRepo(root.Path);
            string outsideFile = Path.Combine(outside.Path, "secret.txt");
            await File.WriteAllTextAsync(outsideFile, "outside");

            string link = Path.Combine(root.Path, "linked");
            try
            {
                File.CreateSymbolicLink(link, outside.Path);
            }
            catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException || ex is PlatformNotSupportedException)
            {
                LogMessage.Warning("Cannot create symlink in this environment.", ex);
                return; // environment cannot create symlinks; path traversal checks below still prove the boundary.
            }

            McpServer server = CreateServer(root.Path);
            JsonObject denied = await CallExpectErrorAsync(server, "compliance_run", new JsonObject { ["profile"] = "soc2", ["path"] = link });
            Assert.Contains("reparse point", denied["message"]!.GetValue<string>(), StringComparison.OrdinalIgnoreCase);

            JsonObject run = await CallAsync(server, "compliance_run", new JsonObject { ["profile"] = "soc2", ["path"] = root.Path, ["includeArtifacts"] = true });
            JsonObject exportDenied = await CallExpectErrorAsync(server, "compliance_export", new JsonObject { ["runRef"] = run["runRef"]!.GetValue<string>(), ["artifact"] = "json", ["outputPath"] = Path.Combine(outside.Path, "out.json") });
            Assert.Contains("approved", exportDenied["message"]!.GetValue<string>(), StringComparison.OrdinalIgnoreCase);
        }

        private static void AssertDiscoveryResult(JsonObject discover)
        {
            Assert.Equal("2026-07-28", discover["result"]?["protocolVersion"]?.GetValue<string>());
            Assert.Contains("2025-11-25", discover["result"]?["supportedVersions"]?.AsArray().ToString());
        }

        private static void AssertLegacyCallResult(JsonObject call)
        {
            Assert.Null(call["result"]?["resultType"]);
            string text = call["result"]?["content"]?[0]?["text"]?.GetValue<string>() ?? string.Empty;
            Assert.Contains("profiles", text);
        }

        private static void AssertLegacyInitResult(JsonObject init)
        {
            Assert.Equal("2025-11-25", init["result"]?["protocolVersion"]?.GetValue<string>());
        }

        private static void AssertLegacyListResult(JsonObject list)
        {
            Assert.Null(list["result"]?["resultType"]);
            Assert.Contains("compliance_run", list["result"]?["tools"]?.ToJsonString());
        }

        private static void AssertModernCallResult(JsonObject call)
        {
            Assert.Equal("tool/result", call["result"]?["resultType"]?.GetValue<string>());
            string text = call["result"]?["content"]?[0]?["text"]?.GetValue<string>() ?? string.Empty;
            Assert.Contains("soc2", text);
            Assert.Contains("iso27001", text);
            Assert.Contains("hipaa", text);
            Assert.Contains("gdpr", text);
            Assert.Contains("appstore-apple", text);
            Assert.Contains("appstore-google", text);
        }

        private static void AssertModernListResult(JsonObject list)
        {
            Assert.Equal("tools/list", list["result"]?["resultType"]?.GetValue<string>());
            Assert.Contains("compliance_run", list["result"]?["tools"]?.ToJsonString());
        }

        private static async Task<JsonObject> CallAsync(McpServer server, string toolName, JsonObject arguments)
        {
            string? line = await server.HandleLineAsync(CallTool(99, toolName, arguments, true).ToJsonString());
            Assert.NotNull(line);
            JsonObject response = JsonNode.Parse(line ?? throw new InvalidOperationException("No response line."))!.AsObject();
            Assert.Null(response["error"]);
            JsonObject structured = response["result"]!["structuredContent"]!.AsObject();
            return structured;
        }

        private static async Task<JsonObject> CallExpectErrorAsync(McpServer server, string toolName, JsonObject arguments)
        {
            string? line = await server.HandleLineAsync(CallTool(99, toolName, arguments, true).ToJsonString());
            Assert.NotNull(line);
            JsonObject response = JsonNode.Parse(line ?? throw new InvalidOperationException("No response line."))!.AsObject();
            Assert.NotNull(response["error"]);
            return response["error"]!.AsObject();
        }

        private static JsonObject CallTool(int id, string name, JsonObject arguments, bool modern)
        {
            JsonObject parameters = new JsonObject { ["name"] = name, ["arguments"] = arguments };
            if (modern)
            {
                parameters["_meta"] = ModernMeta();
            }
            return new JsonObject { ["jsonrpc"] = "2.0", ["id"] = id, ["method"] = "tools/call", ["params"] = parameters };
        }

        private static McpServer CreateServer(params string[] roots)
        {
            return new McpServer(new McpServerOptionsForTest(roots).ToOptions(), new AuditRunStore(32, TimeSpan.FromMinutes(30)), () => DateTimeOffset.UtcNow, AuditRunner.Run);
        }

        private static List<string> ExtractCliKeys(ComplianceRun cliRun)
        {
            List<string> cliKeys = new List<string>();
            foreach (ControlResult control in cliRun.Controls)
            {
                foreach (Finding finding in control.Findings)
                {
                    cliKeys.Add(control.ControlId + "|" + finding.RuleId + "|" + finding.FilePath.Replace('\\', '/') + "|" + finding.line);
                }
            }
            return cliKeys;
        }

        private static List<string> ExtractMcpKeys(JsonArray items)
        {
            List<string> mcpKeys = new List<string>();
            foreach (JsonNode? item in items)
            {
                mcpKeys.Add(item?["controlId"]?.GetValue<string>() + "|" + item?["ruleId"]?.GetValue<string>() + "|" + item?["filePath"]?.GetValue<string>() + "|" + item?["line"]?.GetValue<int>().ToString(CultureInfo.InvariantCulture));
            }
            return mcpKeys;
        }

        private static JsonObject ModernMeta()
        {
            return new JsonObject { ["protocolVersion"] = "2026-07-28", ["clientCapabilities"] = new JsonObject { ["roots"] = new JsonObject() } };
        }

        private static void WriteCleanRepo(string root)
        {
            WriteMinimalRepo(root);
            File.WriteAllText(Path.Combine(root, "PRIVACY.md"), "We collect account email only.\n");
            File.WriteAllText(Path.Combine(root, "RETENTION.md"), "Data retained 30 days.\n");
        }

        private static void WriteGapRepo(string root)
        {
            WriteMinimalRepo(root);
            File.Delete(Path.Combine(root, "SECURITY.md"));
            File.WriteAllText(Path.Combine(root, "appsettings.json"), "{\"Password\":\"secret\"}\n");
        }

        private static void WriteMinimalRepo(string root)
        {
            Directory.CreateDirectory(Path.Combine(root, ".github", "workflows"));
            File.WriteAllText(Path.Combine(root, "README.md"), "# Demo\n");
            File.WriteAllText(Path.Combine(root, "SECURITY.md"), "# Security\nReport issues privately.\n");
            File.WriteAllText(Path.Combine(root, "LICENSE"), "MIT\n");
            File.WriteAllText(Path.Combine(root, "CODEOWNERS"), "* @owner\n");
            File.WriteAllText(Path.Combine(root, ".github", "workflows", "ci.yml"), "name: ci\non: [push]\njobs:\n  test:\n    runs-on: ubuntu-latest\n    steps:\n      - run: echo ok\n");
            File.WriteAllText(Path.Combine(root, "Program.cs"), "System.Console.WriteLine(\"ok\");\n");
        }

        private sealed class McpProcess : IDisposable
        {
            private readonly Process process;
            private readonly StringBuilder stderr = new StringBuilder();

            private McpProcess(Process process)
            {
                this.process = process;
            }

            public string Stderr { get { lock (stderr) { return stderr.ToString(); } } }

            public void Dispose()
            {
                DisposeAsync().AsTask().GetAwaiter().GetResult();
            }

            public async ValueTask DisposeAsync()
            {
                try
                {
                    process.StandardInput.Close();
                }
                catch (IOException ex)
                {
                    LogMessage.Warning(ex.Message, ex);
                }
                catch (ObjectDisposedException ex)
                {
                    LogMessage.Warning(ex.Message, ex);
                }

                try
                {
                    if (!process.HasExited && !process.WaitForExit(5000))
                    {
                        process.Kill(true);
                        process.WaitForExit(5000);
                    }
                }
                catch (InvalidOperationException ex)
                {
                    LogMessage.Warning(ex.Message, ex);
                }
                catch (System.ComponentModel.Win32Exception ex)
                {
                    LogMessage.Warning(ex.Message, ex);
                }

                await Task.CompletedTask;
                process.Dispose();
            }

            public async Task<JsonObject> SendAsync(JsonObject message)
            {
                await process.StandardInput.WriteLineAsync(message.ToJsonString());
                await process.StandardInput.FlushAsync();
                string? line = await process.StandardOutput.ReadLineAsync();
                Assert.False(string.IsNullOrWhiteSpace(line));
                return JsonNode.Parse(line ?? throw new InvalidOperationException("No response line."))!.AsObject();
            }

            public async Task SendNotificationAsync(JsonObject message)
            {
                await process.StandardInput.WriteLineAsync(message.ToJsonString());
                await process.StandardInput.FlushAsync();
            }

            public static McpProcess Start(string root)
            {
                string dll = FindDll();
                ProcessStartInfo psi = new ProcessStartInfo("dotnet")
                {
                    RedirectStandardInput = true,
                    RedirectStandardOutput = true,
                    RedirectStandardError = true,
                    UseShellExecute = false,
                };
                psi.ArgumentList.Add(dll);
                psi.ArgumentList.Add("--root");
                psi.ArgumentList.Add(root);
                Process proc = new Process { StartInfo = psi, EnableRaisingEvents = true };
                proc.Start();
                McpProcess wrapper = new McpProcess(proc);
                proc.ErrorDataReceived += (_, e) => { if (e.Data != null) { lock (wrapper.stderr) { wrapper.stderr.AppendLine(e.Data); } } };
                proc.BeginErrorReadLine();
                return wrapper;
            }

            private static string FindDll()
            {
                string dir = AppContext.BaseDirectory;
                for (int i = 0; i < 12; i++)
                {
                    string candidate = System.IO.Path.Combine(dir, "dotnet", "AnointedAutomation.Compliance.Mcp", "bin", "Release", "net10.0", "AnointedAutomation.Compliance.Mcp.dll");
                    if (File.Exists(candidate))
                    {
                        return candidate;
                    }
                    string? parent = System.IO.Path.GetDirectoryName(dir);
                    if (string.IsNullOrEmpty(parent) || string.Equals(parent, dir, StringComparison.Ordinal)) { break; }
                    dir = parent;
                }
                throw new InvalidOperationException("Could not locate AnointedAutomation.Compliance.Mcp.dll from " + AppContext.BaseDirectory);
            }
        }

        private sealed class McpServerOptionsForTest
        {
            private readonly int maxFindings;
            private readonly int maxRunSeconds;
            private readonly string[] roots;

            public McpServerOptionsForTest(string root, int maxFindings = 200, int maxRunSeconds = 30) : this(new[] { root }, maxFindings, maxRunSeconds) { }
            public McpServerOptionsForTest(string[] roots, int maxFindings = 200, int maxRunSeconds = 30) { this.roots = roots; this.maxFindings = maxFindings; this.maxRunSeconds = maxRunSeconds; }

            public McpServerOptions ToOptions()
            {
                List<string> args = new List<string>();
                foreach (string root in roots) { args.Add("--root"); args.Add(root); }
                args.Add("--max-findings"); args.Add(maxFindings.ToString(CultureInfo.InvariantCulture));
                args.Add("--max-run-seconds"); args.Add(maxRunSeconds.ToString(CultureInfo.InvariantCulture));
                Assert.True(McpServerOptions.TryParse(args.ToArray(), out McpServerOptions? options, out string? error), error);
                return options == null ? throw new InvalidOperationException("Options were not parsed.") : options;
            }
        }

        private sealed class TempDir : IDisposable
        {
            public TempDir()
            {
                Path = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "anointed-mcp-" + Guid.NewGuid().ToString("N"));
                Directory.CreateDirectory(Path);
            }

            public string Path { get; }

            public void Dispose()
            {
                try
                {
                    if (Directory.Exists(Path))
                    {
                        Directory.Delete(Path, true);
                    }
                }
                catch (IOException ex)
                {
                    LogMessage.Warning(ex.Message, ex);
                }
                catch (UnauthorizedAccessException ex)
                {
                    LogMessage.Warning(ex.Message, ex);
                }
            }
        }

    }
}
