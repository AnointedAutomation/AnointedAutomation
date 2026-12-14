// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Threading;
using System.Threading.Tasks;
using Xunit;

namespace AnointedAutomation.Agents.Terminal.Tests
{
    /// <summary>
    /// Tests for the tmux driver. They run against the real tmux program (CI installs it) and are skipped where it is missing.
    /// </summary>
    [Trait("Category", "RequiresTmux")]
    public class TmuxSessionTests
    {
        private const string Marker = "AA_TEST_MARKER";
        private static readonly TimeSpan WaitLimit = TimeSpan.FromSeconds(10);

        private static string NewName()
        {
            return "aatest" + Guid.NewGuid().ToString("N").Substring(0, 8);
        }

        private static Dictionary<string, string> MinimalEnvironment()
        {
            return new Dictionary<string, string> { { "PATH", "/usr/local/bin:/usr/bin:/bin" }, { "HOME", "/tmp" } };
        }

        private static async Task<string> WaitForAsync(TmuxSession session, string expected)
        {
            DateTime stop = DateTime.UtcNow + WaitLimit;
            string screen = string.Empty;
            while (DateTime.UtcNow < stop)
            {
                screen = await session.CapturePaneAsync(false, CancellationToken.None);
                if (screen.Contains(expected, StringComparison.Ordinal))
                {
                    return screen;
                }

                await Task.Delay(100);
            }

            throw new TimeoutException("Screen never showed '" + expected + "'. Last screen: " + screen);
        }

        private static async Task KillIfAliveAsync(TmuxSession session)
        {
            if (await session.IsAliveAsync(CancellationToken.None))
            {
                await session.KillAsync(CancellationToken.None);
            }
        }

        /// <summary>
        /// Proves the program in the session sees only the variables passed in, not the test process's own.
        /// </summary>
        [RequiresTmuxFact]
        public async Task Start_EnvironmentNotInherited()
        {
            Environment.SetEnvironmentVariable(Marker, "1");
            try
            {
                TmuxSession session = await TmuxSession.StartAsync(
                    NewName(), "/tmp", new[] { "sh", "-c", "env; echo env-done; sleep 60" }, MinimalEnvironment(), CancellationToken.None);
                try
                {
                    string screen = await WaitForAsync(session, "env-done");

                    Assert.DoesNotContain(Marker, screen);
                    Assert.Contains("HOME=/tmp", screen);
                }
                finally
                {
                    await KillIfAliveAsync(session);
                }
            }
            finally
            {
                Environment.SetEnvironmentVariable(Marker, null);
            }
        }

        /// <summary>
        /// Proves a tmux server already running on the default socket with a marker variable does not leak that variable into a new session.
        /// </summary>
        [RequiresTmuxFact]
        public async Task Start_WhileOtherServerRuns_EnvironmentStillIsolated()
        {
            string otherSession = NewName();
            ProcessStartInfo other = new ProcessStartInfo("tmux") { UseShellExecute = false };
            foreach (string argument in new[] { "new-session", "-d", "-s", otherSession, "sleep", "60" })
            {
                other.ArgumentList.Add(argument);
            }

            other.Environment[Marker] = "1";
            using (Process starter = Process.Start(other)!)
            {
                await starter.WaitForExitAsync();
                Assert.Equal(0, starter.ExitCode);
            }

            try
            {
                TmuxSession session = await TmuxSession.StartAsync(
                    NewName(), "/tmp", new[] { "sh", "-c", "env; echo env-done; sleep 60" }, MinimalEnvironment(), CancellationToken.None);
                try
                {
                    string screen = await WaitForAsync(session, "env-done");

                    Assert.DoesNotContain(Marker, screen);
                }
                finally
                {
                    await KillIfAliveAsync(session);
                }
            }
            finally
            {
                ProcessStartInfo cleanup = new ProcessStartInfo("tmux") { UseShellExecute = false };
                foreach (string argument in new[] { "kill-session", "-t", otherSession })
                {
                    cleanup.ArgumentList.Add(argument);
                }

                using (Process killer = Process.Start(cleanup)!)
                {
                    await killer.WaitForExitAsync();
                }
            }
        }

        /// <summary>
        /// Proves text sent to the session is typed into the program and shows up on the captured screen.
        /// </summary>
        [RequiresTmuxFact]
        public async Task SendText_Echo_AppearsInCapture()
        {
            TmuxSession session = await TmuxSession.StartAsync(
                NewName(), "/tmp", new[] { "cat" }, MinimalEnvironment(), CancellationToken.None);
            try
            {
                await session.SendTextAsync("hello $HOME 'quoted' world", CancellationToken.None);

                string screen = await WaitForAsync(session, "hello $HOME 'quoted' world");

                Assert.Contains("hello $HOME 'quoted' world", screen);
                Assert.True(await session.IsAliveAsync(CancellationToken.None));
            }
            finally
            {
                await KillIfAliveAsync(session);
            }
        }

        /// <summary>
        /// Proves named keys reach the program: Control-C ends cat and the session goes away.
        /// </summary>
        [RequiresTmuxFact]
        public async Task SendKeys_ControlC_EndsProgram()
        {
            TmuxSession session = await TmuxSession.StartAsync(
                NewName(), "/tmp", new[] { "cat" }, MinimalEnvironment(), CancellationToken.None);

            await session.SendKeysAsync(new[] { "C-c" }, CancellationToken.None);

            DateTime stop = DateTime.UtcNow + WaitLimit;
            while (await session.IsAliveAsync(CancellationToken.None) && DateTime.UtcNow < stop)
            {
                await Task.Delay(100);
            }

            Assert.False(await session.IsAliveAsync(CancellationToken.None));
        }

        /// <summary>
        /// Proves a capture after the session was killed throws the typed session-gone exception.
        /// </summary>
        [RequiresTmuxFact]
        public async Task Capture_AfterKill_ThrowsSessionGone()
        {
            TmuxSession session = await TmuxSession.StartAsync(
                NewName(), "/tmp", new[] { "cat" }, MinimalEnvironment(), CancellationToken.None);
            await session.KillAsync(CancellationToken.None);

            TmuxSessionGoneException exception = await Assert.ThrowsAsync<TmuxSessionGoneException>(
                () => session.CapturePaneAsync(false, CancellationToken.None));

            Assert.Equal(session.SessionName, exception.SessionName);
            Assert.False(await session.IsAliveAsync(CancellationToken.None));
        }

        /// <summary>
        /// Proves captured escapes are kept only when asked for.
        /// </summary>
        [RequiresTmuxFact]
        public async Task Capture_IncludeEscapes_KeepsColorSequences()
        {
            TmuxSession session = await TmuxSession.StartAsync(
                NewName(), "/tmp", new[] { "sh", "-c", "printf '\\033[31mred-text\\033[0m\\n'; sleep 60" }, MinimalEnvironment(), CancellationToken.None);
            try
            {
                await WaitForAsync(session, "red-text");

                string plain = await session.CapturePaneAsync(false, CancellationToken.None);
                string colored = await session.CapturePaneAsync(true, CancellationToken.None);

                Assert.DoesNotContain("\u001b[", plain);
                Assert.Contains("\u001b[", colored);
                Assert.Contains("red-text", AnsiScreen.StripAnsi(colored));
            }
            finally
            {
                await KillIfAliveAsync(session);
            }
        }

        /// <summary>
        /// Proves a name that is not safe as a socket name is refused before any process starts.
        /// </summary>
        [Theory]
        [InlineData("")]
        [InlineData("../evil")]
        [InlineData("a.b")]
        [InlineData("a:b")]
        public async Task Start_UnsafeSessionName_Throws(string name)
        {
            await Assert.ThrowsAsync<ArgumentException>(() => TmuxSession.StartAsync(
                name, "/tmp", new[] { "cat" }, MinimalEnvironment(), CancellationToken.None));
        }

        /// <summary>
        /// Proves an empty command is refused.
        /// </summary>
        [Fact]
        public async Task Start_EmptyCommand_Throws()
        {
            await Assert.ThrowsAsync<ArgumentException>(() => TmuxSession.StartAsync(
                "aatestname", "/tmp", new string[0], MinimalEnvironment(), CancellationToken.None));
        }
    }
}
