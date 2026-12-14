// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using Xunit;

namespace AnointedAutomation.Agents.Terminal.Tests
{
    /// <summary>
    /// Unit tests for reading tmux error text.
    /// </summary>
    public class TmuxErrorsTests
    {
        /// <summary>
        /// Proves a "no server running" message is read as a vanished session, in any letter case.
        /// </summary>
        [Theory]
        [InlineData("no server running on /tmp/tmux-1000/pod-1")]
        [InlineData("can't find session: pod-1")]
        [InlineData("can't find pane: %0")]
        [InlineData("can't find window: 2")]
        [InlineData("Session Not Found")]
        public void IsSessionGone_NoServerRunning_True(string stderr)
        {
            Assert.True(TmuxErrors.IsSessionGone(stderr));
        }

        /// <summary>
        /// Proves an unrelated tmux error is not read as a vanished session.
        /// </summary>
        [Theory]
        [InlineData("unknown command: frobnicate")]
        [InlineData("")]
        public void IsSessionGone_UnrelatedError_False(string stderr)
        {
            Assert.False(TmuxErrors.IsSessionGone(stderr));
        }

        /// <summary>
        /// Proves a null text is refused rather than answered.
        /// </summary>
        [Fact]
        public void IsSessionGone_Null_Throws()
        {
            Assert.Throws<ArgumentNullException>(() => TmuxErrors.IsSessionGone(null!));
        }
    }
}
