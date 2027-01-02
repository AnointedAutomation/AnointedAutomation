// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

// Edited by Takeria Thompson
using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using AnointedAutomation.Logging;
using Xunit;

namespace AnointedAutomation.Logging.Tests
{
    /// <summary>
    /// The shared LogStoreThrottle limits and summaries.
    /// </summary>
    public class LogStoreThrottleTests
    {

        private const string AaDuplicateLiteral1 = "same text";
        private DateTime _now = new DateTime(2026, 11, 12, 0, 0, 0, DateTimeKind.Utc);

        [Fact]
        public async Task ConcurrentPassesAndSummaries_NeverLoseACount()
        {
            long ticks = new DateTime(2026, 11, 12, 0, 0, 0, DateTimeKind.Utc).Ticks;
            LogStoreThrottle throttle = new LogStoreThrottle(TimeSpan.FromMinutes(10), () => new DateTime(Interlocked.Read(ref ticks), DateTimeKind.Utc));
            const int writers = 4;
            const int perWriter = 5000;
            int passed = 0;
            long suppressed = 0;
            using CancellationTokenSource stop = new CancellationTokenSource();

            Task sweeper = Task.Run(() =>
            {
                while (!stop.IsCancellationRequested)
                {
                    Interlocked.Add(ref ticks, TimeSpan.FromMinutes(3).Ticks);
                    foreach (LogStoreThrottleSummary summary in throttle.TakeSummaries(force: true))
                    {
                        Interlocked.Add(ref suppressed, summary.Suppressed);
                    }
                }
            });
            Parallel.For(0, writers, _ =>
            {
                for (int i = 0; i < perWriter; i++)
                {
                    if (throttle.TryPass("Cat", MessageType.Warning, null, "same"))
                    {
                        Interlocked.Increment(ref passed);
                    }
                }
            });
            await stop.CancelAsync();
            await sweeper;
            foreach (LogStoreThrottleSummary summary in throttle.TakeSummaries(force: true))
            {
                suppressed += summary.Suppressed;
            }

            Assert.Equal(writers * perWriter, passed + suppressed);
        }

        [Fact]
        public void Constructor_RejectsBadArguments()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => new LogStoreThrottle(TimeSpan.Zero, () => DateTime.UtcNow));
            // The nulls are deliberate: the test proves the non-nullable parameters reject them. Dynamic locals
            // carry them to the calls without null literals.
            dynamic? nullClock = null;
            dynamic? nullText = null;
            dynamic? nullCategory = null;
            Assert.Throws<ArgumentNullException>(() => new LogStoreThrottle(TimeSpan.FromMinutes(1), nullClock));
            Assert.Throws<ArgumentNullException>(() => new LogStoreThrottle().TryPass("c", MessageType.Warning, null, nullText));
            Assert.Throws<ArgumentNullException>(() => new LogStoreThrottle().TryPass(nullCategory, MessageType.Warning, null, "x"));
            Assert.Throws<ArgumentNullException>(() => new LogStoreThrottle().TryPass(nullCategory, MessageType.Critical, null, "x"));
        }

        [Fact]
        public void Critical_IsNeverThrottled()
        {
            LogStoreThrottle throttle = NewThrottle();
            for (int i = 0; i < 50; i++)
            {
                Assert.True(throttle.TryPass("Cat", MessageType.Critical, null, "same"));
            }
        }

        [Fact]
        public void ForcedSummaries_ReportOpenWindowsOnce_AndRolledWindowsQueueTheirSummary()
        {
            LogStoreThrottle throttle = NewThrottle();
            for (int i = 0; i < 7; i++)
            {
                throttle.TryPass("Cat", MessageType.Error, null, "x");
            }

            Assert.Equal(2, Assert.Single(throttle.TakeSummaries(force: true)).Suppressed);
            Assert.Empty(throttle.TakeSummaries(force: true));

            throttle.TryPass("Cat", MessageType.Error, null, "x");
            _now = _now.AddMinutes(10);
            Assert.True(throttle.TryPass("Cat", MessageType.Error, null, "x"));
            Assert.Equal(1, Assert.Single(throttle.TakeSummaries(force: false)).Suppressed);
        }

        [Fact]
        public void IdenticalText_PassesFiveTimesPerWindow_ThenSummarizesWhenWindowEnds()
        {
            LogStoreThrottle throttle = NewThrottle();
            int passed = 0;
            for (int i = 0; i < 8; i++)
            {
                if (throttle.TryPass("Cat", MessageType.Warning, null, AaDuplicateLiteral1))
                {
                    passed++;
                }
            }

            Assert.Equal(LogStoreThrottle.MaxIdenticalPerWindow, passed);
            Assert.Empty(throttle.TakeSummaries(force: false));

            _now = _now.AddMinutes(11);
            IReadOnlyList<LogStoreThrottleSummary> summaries = throttle.TakeSummaries(force: false);
            LogStoreThrottleSummary summary = Assert.Single(summaries);
            Assert.Equal(3, summary.Suppressed);
            Assert.Equal("Cat", summary.Category);
            Assert.Equal(MessageType.Warning, summary.Level);
            Assert.Contains(AaDuplicateLiteral1, summary.Text);
            Assert.True(throttle.TryPass("Cat", MessageType.Warning, null, AaDuplicateLiteral1));
        }

        [Fact]
        public void Template_CapsWarningsAndErrorsSeparately()
        {
            LogStoreThrottle throttle = NewThrottle();
            int warnings = 0;
            int errors = 0;
            for (int i = 0; i < 300; i++)
            {
                if (throttle.TryPass("Cat", MessageType.Warning, "order {Id}", "order " + i)) warnings++;
                if (throttle.TryPass("Cat", MessageType.Error, "order {Id}", "order " + i)) errors++;
            }

            Assert.Equal(LogStoreThrottle.MaxWarningsPerTemplatePerWindow, warnings);
            Assert.Equal(LogStoreThrottle.MaxErrorsPerTemplatePerWindow, errors);
        }

        private LogStoreThrottle NewThrottle() => new LogStoreThrottle(TimeSpan.FromMinutes(10), () => _now);
    }
}
