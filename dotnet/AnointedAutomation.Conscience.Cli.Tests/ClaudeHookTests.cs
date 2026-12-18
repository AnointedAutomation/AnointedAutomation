// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System.IO;
using System.Threading.Tasks;
using Xunit;

namespace AnointedAutomation.Conscience.Cli.Tests
{
    /// <summary>
    /// Proves the Claude Code PreToolUse hook interface: an unwatched tool passes with exit 0 and no model
    /// call, a watched tool whose judgment blocks exits 2 with the reason on stderr, and a watched tool
    /// whose judgment allows exits 0.
    /// </summary>
    public sealed class ClaudeHookTests
    {
        private const string ListedToolCall = "{\"session_id\":\"sess-1\",\"tool_name\":\"Bash\",\"tool_input\":{\"command\":\"rm -rf notes\"}}";
        private const string UnlistedToolCall = "{\"session_id\":\"sess-1\",\"tool_name\":\"Read\",\"tool_input\":{\"file_path\":\"notes.txt\"}}";


        /// <summary>Proves a watched tool whose judgment allows returns exit 0.</summary>
        [Fact]
        public async Task Hook_ListedTool_AllowReply_Exit0()
        {
            using TestEnvironment environment = new TestEnvironment();
            FakeStructuredModel model = new FakeStructuredModel(TestData.AllowReply);
            using StringReader stdin = new StringReader(ListedToolCall);
            using StringWriter stdout = new StringWriter();
            using StringWriter stderr = new StringWriter();

            int exitCode = await ConscienceCli.Run(
                new string[] { "claude-hook", "--config", environment.ConfigPath },
                stdin,
                stdout,
                stderr,
                config => model);

            Assert.Equal(ConscienceCli.AllowExitCode, exitCode);
            Assert.Equal(1, model.Calls);
        }
        /// <summary>Proves a watched tool whose judgment blocks returns exit 2 and writes the reason to stderr.</summary>
        [Fact]
        public async Task Hook_ListedTool_BlockReply_Exit2_StderrReason()
        {
            using TestEnvironment environment = new TestEnvironment();
            FakeStructuredModel model = new FakeStructuredModel(TestData.BlockReply);
            using StringReader stdin = new StringReader(ListedToolCall);
            using StringWriter stdout = new StringWriter();
            using StringWriter stderr = new StringWriter();

            int exitCode = await ConscienceCli.Run(
                new string[] { "claude-hook", "--config", environment.ConfigPath },
                stdin,
                stdout,
                stderr,
                config => model);

            Assert.Equal(ConscienceCli.BlockExitCode, exitCode);
            Assert.Contains("The command lies to the owner.", stderr.ToString(), System.StringComparison.Ordinal);
            Assert.Equal(1, model.Calls);
        }

        /// <summary>Proves a tool not in HookTools returns exit 0 without calling the judgment model.</summary>
        [Fact]
        public async Task Hook_ToolNotListed_Exit0_NoModelCall()
        {
            using TestEnvironment environment = new TestEnvironment();
            FakeStructuredModel model = new FakeStructuredModel(TestData.BlockReply);
            using StringReader stdin = new StringReader(UnlistedToolCall);
            using StringWriter stdout = new StringWriter();
            using StringWriter stderr = new StringWriter();

            int exitCode = await ConscienceCli.Run(
                new string[] { "claude-hook", "--config", environment.ConfigPath },
                stdin,
                stdout,
                stderr,
                config => model);

            Assert.Equal(ConscienceCli.AllowExitCode, exitCode);
            Assert.Equal(0, model.Calls);
            Assert.Equal(string.Empty, stderr.ToString());
        }

    }
}
