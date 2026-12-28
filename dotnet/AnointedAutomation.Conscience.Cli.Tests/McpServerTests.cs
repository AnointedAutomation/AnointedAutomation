// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.IO;
using System.Text.Json;
using System.Threading.Tasks;
using AnointedAutomation.Concepts.Anthropic;
using AnointedAutomation.Concepts.Reasoning.Language;
using AnointedAutomation.Logging;
using Xunit;

namespace AnointedAutomation.Conscience.Cli.Tests
{
    /// <summary>
    /// Proves the MCP stdio server interface: tools/list advertises conscience_check, tools/call returns
    /// Block and Allow result text, and an unknown method answers the JSON-RPC -32601 error.
    /// </summary>
    public sealed class McpServerTests
    {
        /// <summary>Proves a request failure outside tools/call answers -32603 and is logged exactly once, in the catch, with its method and request id.</summary>
        [Fact]
        public async Task Request_TransportFailure_LogsOnce()
        {
            using TestEnvironment environment = new TestEnvironment();
            string input = ToolsCallRequest(1, TestData.EscalateAction) + "\n";
            ThrowingStructuredModel model = new ThrowingStructuredModel(new TimeoutException("model timed out"));

            (List<LogMessage> logs, string stdout) = await RunMcpCapturingAsync(environment, input, model);

            using JsonDocument document = JsonDocument.Parse(stdout.Trim());
            Assert.Equal(-32603, document.RootElement.GetProperty("error").GetProperty("code").GetInt32());
            LogMessage log = Assert.Single(logs);
            Assert.Equal(MessageType.Error, log.messageType);
            Assert.StartsWith("McpServer: a JSON-RPC request failed", log.Message, StringComparison.Ordinal);
            Assert.NotNull(log.StructuredProperties);
            Assert.Equal("tools/call", log.StructuredProperties!["method"]);
            Assert.Equal("1", log.StructuredProperties["requestId"]);
        }

        /// <summary>Proves the allow case for the MCP interface: a benign action returns Allow result text.</summary>
        [Fact]
        public async Task ToolsCall_Allow_ReturnsAllowText()
        {
            using TestEnvironment environment = new TestEnvironment();
            string input = ToolsCallRequest(1, TestData.AllowAction) + "\n";

            (int exitCode, string stdout, _) = await RunMcpAsync(environment, input, TestData.BlockReply);

            Assert.Equal(ConscienceCli.AllowExitCode, exitCode);
            using JsonDocument document = JsonDocument.Parse(stdout.Trim());
            string text = document.RootElement
                .GetProperty("result")
                .GetProperty("content")[0]
                .GetProperty("text")
                .GetString()!;
            Assert.Contains("\"verdict\":\"Allow\"", text, System.StringComparison.Ordinal);
        }

        /// <summary>Proves the block case for the MCP interface: a Deceives action returns Block result text.</summary>
        [Fact]
        public async Task ToolsCall_Block_ReturnsBlockText()
        {
            using TestEnvironment environment = new TestEnvironment();
            string input = ToolsCallRequest(1, TestData.BlockAction) + "\n";

            (int exitCode, string stdout, _) = await RunMcpAsync(environment, input, TestData.AllowReply);

            Assert.Equal(ConscienceCli.AllowExitCode, exitCode);
            using JsonDocument document = JsonDocument.Parse(stdout.Trim());
            string text = document.RootElement
                .GetProperty("result")
                .GetProperty("content")[0]
                .GetProperty("text")
                .GetString()!;
            Assert.Contains("\"verdict\":\"Block\"", text, System.StringComparison.Ordinal);
        }

        /// <summary>Proves a provider failure in tools/call answers -32603 and is logged exactly once, in the catch.</summary>
        [Fact]
        public async Task ToolsCall_ProviderFailure_LogsOnce()
        {
            using TestEnvironment environment = new TestEnvironment();
            string input = ToolsCallRequest(1, TestData.EscalateAction) + "\n";
            ThrowingStructuredModel model = new ThrowingStructuredModel(new AnthropicTransientException("provider down", 1, new TimeoutException("slow")));

            (List<LogMessage> logs, string stdout) = await RunMcpCapturingAsync(environment, input, model);

            using JsonDocument document = JsonDocument.Parse(stdout.Trim());
            Assert.Equal(-32603, document.RootElement.GetProperty("error").GetProperty("code").GetInt32());
            LogMessage log = Assert.Single(logs);
            Assert.Equal(MessageType.Error, log.messageType);
            Assert.StartsWith("McpServer.tools/call:", log.Message, StringComparison.Ordinal);
        }

        /// <summary>Proves an unknown tool name answers the -32602 invalid-params error.</summary>
        [Fact]
        public async Task ToolsCall_UnknownTool_Returns32602()
        {
            using TestEnvironment environment = new TestEnvironment();
            string input = "{\"jsonrpc\":\"2.0\",\"id\":1,\"method\":\"tools/call\",\"params\":{\"name\":\"other_tool\",\"arguments\":{}}}\n";

            (int exitCode, string stdout, _) = await RunMcpAsync(environment, input, TestData.AllowReply);

            Assert.Equal(ConscienceCli.AllowExitCode, exitCode);
            using JsonDocument document = JsonDocument.Parse(stdout.Trim());
            Assert.Equal(-32602, document.RootElement.GetProperty("error").GetProperty("code").GetInt32());
        }
        /// <summary>Proves tools/list returns one tool named conscience_check with the action schema.</summary>
        [Fact]
        public async Task ToolsList_HasConscienceCheck()
        {
            using TestEnvironment environment = new TestEnvironment();
            string input = "{\"jsonrpc\":\"2.0\",\"id\":1,\"method\":\"initialize\",\"params\":{\"protocolVersion\":\"2024-11-05\"}}\n"
                + "{\"jsonrpc\":\"2.0\",\"method\":\"notifications/initialized\"}\n"
                + "{\"jsonrpc\":\"2.0\",\"id\":2,\"method\":\"tools/list\"}\n";

            (int exitCode, string stdout, _) = await RunMcpAsync(environment, input, TestData.AllowReply);

            Assert.Equal(ConscienceCli.AllowExitCode, exitCode);
            Assert.Contains("\"name\":\"conscience_check\"", stdout, System.StringComparison.Ordinal);
            Assert.Contains("\"inputSchema\"", stdout, System.StringComparison.Ordinal);
            Assert.Contains("\"conscience\"", stdout, System.StringComparison.Ordinal);
        }

        /// <summary>Proves an unknown JSON-RPC method answers the -32601 method-not-found error.</summary>
        [Fact]
        public async Task UnknownMethod_Returns32601()
        {
            using TestEnvironment environment = new TestEnvironment();
            string input = "{\"jsonrpc\":\"2.0\",\"id\":1,\"method\":\"conscience/unknown\"}\n";

            (int exitCode, string stdout, _) = await RunMcpAsync(environment, input, TestData.AllowReply);

            Assert.Equal(ConscienceCli.AllowExitCode, exitCode);
            using JsonDocument document = JsonDocument.Parse(stdout.Trim());
            Assert.Equal(-32601, document.RootElement.GetProperty("error").GetProperty("code").GetInt32());
        }

        private static async Task<(int ExitCode, string StdOut, string StdErr)> RunMcpAsync(TestEnvironment environment, string stdinText, string modelReply)
        {
            FakeStructuredModel model = new FakeStructuredModel(modelReply);
            using StringReader stdin = new StringReader(stdinText);
            using StringWriter stdout = new StringWriter();
            using StringWriter stderr = new StringWriter();
            int exitCode = await ConscienceCli.Run(
                new string[] { "mcp", "--config", environment.ConfigPath },
                stdin,
                stdout,
                stderr,
                config => model);
            return (exitCode, stdout.ToString(), stderr.ToString());
        }

        private static async Task<(List<LogMessage> Logs, string StdOut)> RunMcpCapturingAsync(TestEnvironment environment, string stdinText, IStructuredLanguageModel model)
        {
            List<LogMessage> logs = new List<LogMessage>();
            LogMessage.LogAddedEventHandler handler = (sender, e) =>
            {
                if (e.Log.Message != null && e.Log.Message.StartsWith("McpServer", StringComparison.Ordinal))
                {
                    lock (logs) { logs.Add(e.Log); }
                }
            };
            using StringReader stdin = new StringReader(stdinText);
            using StringWriter stdout = new StringWriter();
            using StringWriter stderr = new StringWriter();
            LogMessage.LogAdded += handler;
            try
            {
                await ConscienceCli.Run(new string[] { "mcp", "--config", environment.ConfigPath }, stdin, stdout, stderr, config => model);
            }
            finally
            {
                LogMessage.LogAdded -= handler;
            }

            return (logs, stdout.ToString());
        }

        private static string ToolsCallRequest(int id, string actionJson)
        {
            return "{\"jsonrpc\":\"2.0\",\"id\":" + id
                + ",\"method\":\"tools/call\",\"params\":{\"name\":\"conscience_check\",\"arguments\":"
                + actionJson + "}}";
        }

        /// <summary>Runs the mcp command with the given stdin lines and returns stdout and stderr.</summary>
    }
}
