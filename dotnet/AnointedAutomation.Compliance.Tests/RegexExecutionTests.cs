// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Concurrent;
using System.Text.RegularExpressions;
using AnointedAutomation.Optimization.Logging;
using Xunit;

namespace AnointedAutomation.Compliance.Tests
{
    /// <summary>Checks that scan failures remain visible without copying source text to the log.</summary>
    public sealed class RegexExecutionTests
    {
        [Fact]
        public void Run_LogsAndPropagatesTimeoutWithoutInput()
        {
            RegexMatchTimeoutException timeout = new RegexMatchTimeoutException("input-marker", "pattern-marker", TimeSpan.FromSeconds(2));
            ConcurrentQueue<LogMessage> entries = new ConcurrentQueue<LogMessage>();
            LogMessage.LogAddedEventHandler handler = (sender, args) => entries.Enqueue(args.Log);
            LogMessage.LogAdded += handler;
            try
            {
                Assert.Same(timeout, Assert.Throws<RegexMatchTimeoutException>(() => RegexExecution.Run<bool>(() => throw timeout)));
            }
            finally
            {
                LogMessage.LogAdded -= handler;
            }

            LogMessage warning = Assert.Single(entries, entry => entry.messageType == MessageType.Warning
                && entry.Message != null && entry.Message.Contains(nameof(Run_LogsAndPropagatesTimeoutWithoutInput), StringComparison.Ordinal)
                && entry.Message.StartsWith("Regex match timed out", StringComparison.Ordinal));
            Assert.DoesNotContain(timeout.Input, warning.Message);
            Assert.DoesNotContain(timeout.Pattern, warning.Message);
        }
    }
}
