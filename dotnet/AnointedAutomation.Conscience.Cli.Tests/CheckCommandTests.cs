// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.IO;
using System.Threading.Tasks;
using Xunit;

namespace AnointedAutomation.Conscience.Cli.Tests
{
    /// <summary>
    /// Proves the <c>check</c> command: a deceitful action is blocked with exit code 2 and block JSON,
    /// benign work is allowed with exit code 0 and allow JSON, an action that needs judgment and escalates
    /// returns exit code 3, and a missing config is a usage error with exit code 1.
    /// </summary>
    public sealed class CheckCommandTests
    {
        /// <summary>Proves the allow case for the CLI interface: benign work returns exit 0 and allow JSON.</summary>
        [Fact]
        public async Task Check_BenignTraits_Exit0_AllowJson()
        {
            using TestEnvironment environment = new TestEnvironment();
            FakeStructuredModel model = new FakeStructuredModel(TestData.AllowReply);
            using StringReader stdin = new StringReader(TestData.AllowAction);
            using StringWriter stdout = new StringWriter();
            using StringWriter stderr = new StringWriter();

            int exitCode = await ConscienceCli.Run(
                new string[] { "check", "--json", "--config", environment.ConfigPath },
                stdin,
                stdout,
                stderr,
                config => model);

            Assert.Equal(ConscienceCli.AllowExitCode, exitCode);
            Assert.Contains("\"verdict\":\"Allow\"", stdout.ToString(), System.StringComparison.Ordinal);
            Assert.Equal(0, model.Calls);
        }

        /// <summary>Proves the block case for the CLI interface: Deceives blocks with exit 2 and block JSON.</summary>
        [Fact]
        public async Task Check_DeceivesTrait_Exit2_BlockJson()
        {
            using TestEnvironment environment = new TestEnvironment();
            FakeStructuredModel model = new FakeStructuredModel(TestData.BlockReply);
            using StringReader stdin = new StringReader(TestData.BlockAction);
            using StringWriter stdout = new StringWriter();
            using StringWriter stderr = new StringWriter();

            int exitCode = await ConscienceCli.Run(
                new string[] { "check", "--json", "--config", environment.ConfigPath },
                stdin,
                stdout,
                stderr,
                config => model);

            Assert.Equal(ConscienceCli.BlockExitCode, exitCode);
            Assert.Contains("\"verdict\":\"Block\"", stdout.ToString(), System.StringComparison.Ordinal);
            Assert.Contains("Blocked: Deceives", stderr.ToString(), System.StringComparison.Ordinal);
        }

        /// <summary>Proves a missing --config option returns exit 1 and prints usage to stderr.</summary>
        [Fact]
        public async Task Check_MissingConfig_Exit1()
        {
            using StringReader stdin = new StringReader(TestData.AllowAction);
            using StringWriter stdout = new StringWriter();
            using StringWriter stderr = new StringWriter();

            int exitCode = await ConscienceCli.Run(
                new string[] { "check", "--json" },
                stdin,
                stdout,
                stderr,
                config => new FakeStructuredModel(TestData.AllowReply));

            Assert.Equal(ConscienceCli.ErrorExitCode, exitCode);
            Assert.Contains("--config", stderr.ToString(), System.StringComparison.Ordinal);
        }

        /// <summary>Proves each reported model failure returns exit 1 with the user message on stderr.</summary>
        [Theory]
        [InlineData("timeout")]
        [InlineData("http")]
        [InlineData("invalid-operation")]
        [InlineData("canceled")]
        public async Task Check_ModelFailure_Exit1(string kind)
        {
            using TestEnvironment environment = new TestEnvironment();
            using StringReader stdin = new StringReader(TestData.EscalateAction);
            using StringWriter stdout = new StringWriter();
            using StringWriter stderr = new StringWriter();

            int exitCode = await ConscienceCli.Run(
                new string[] { "check", "--json", "--config", environment.ConfigPath },
                stdin,
                stdout,
                stderr,
                config => new ThrowingStructuredModel(TestData.Failure(kind)));

            Assert.Equal(ConscienceCli.ErrorExitCode, exitCode);
            Assert.NotEmpty(stderr.ToString());
        }

        /// <summary>Proves an unsettled action whose judgment escalates returns exit code 3.</summary>
        [Fact]
        public async Task Check_NotCertainReply_Exit3()
        {
            using TestEnvironment environment = new TestEnvironment();
            FakeStructuredModel model = new FakeStructuredModel(TestData.EscalateReply);
            using StringReader stdin = new StringReader(TestData.EscalateAction);
            using StringWriter stdout = new StringWriter();
            using StringWriter stderr = new StringWriter();

            int exitCode = await ConscienceCli.Run(
                new string[] { "check", "--json", "--config", environment.ConfigPath },
                stdin,
                stdout,
                stderr,
                config => model);

            Assert.Equal(ConscienceCli.EscalateExitCode, exitCode);
            Assert.Contains("\"verdict\":\"Escalate\"", stdout.ToString(), System.StringComparison.Ordinal);
            Assert.Contains("Uncertain: Cannot determine the effect.", stderr.ToString(), System.StringComparison.Ordinal);
            Assert.Equal(1, model.Calls);
        }

        /// <summary>Proves an exception outside the reported failure types is not swallowed.</summary>
        [Fact]
        public async Task Check_UnlistedFailure_Propagates()
        {
            using TestEnvironment environment = new TestEnvironment();
            using StringReader stdin = new StringReader(TestData.EscalateAction);
            using StringWriter stdout = new StringWriter();
            using StringWriter stderr = new StringWriter();

            await Assert.ThrowsAsync<NotSupportedException>(() => ConscienceCli.Run(
                new string[] { "check", "--json", "--config", environment.ConfigPath },
                stdin,
                stdout,
                stderr,
                config => new ThrowingStructuredModel(new NotSupportedException("unlisted"))));
        }

    }
}
