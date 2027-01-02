// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

// Edited by Takeria Thompson
using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using AnointedAutomation.Logging;
using Microsoft.Extensions.Logging;
using Xunit;

namespace AnointedAutomation.Logging.Tests
{
    /// <summary>
    /// Debug/Trace levels, structured properties, scopes, categories, LogStoreCapture and the ILogger adapter.
    /// </summary>
    public class LogStructuredTests
    {

        private const string AaDuplicateLiteral1 = "failed";
        private const string AaDuplicateLiteral2 = "orderId";
        private const string AaDuplicateLiteral3 = "Sdk.Client";
        private const string AaDuplicateLiteral4 = "outer only";
        private const string AaDuplicateLiteral5 = "store";

        [Fact]
        public void DebugAndTrace_FactoriesSetLevelAndFileCategory()
        {
            using LogStoreCapture capture = LogStoreCapture.Start();

            LogMessage debug = LogMessage.Debug("cache miss");
            LogMessage trace = LogMessage.Trace(7, "step");

            Assert.Equal(MessageType.Debug, debug.messageType);
            Assert.Equal(MessageType.Trace, trace.messageType);
            Assert.Equal(7, trace.id);
            Assert.Equal("LogStructuredTests", debug.Category);
            Assert.StartsWith("LogStructuredTests.DebugAndTrace_FactoriesSetLevelAndFileCategory:", debug.LocalOperationName);
            Assert.Equal(2, capture.Entries.Count);
        }

        [Fact]
        public void Factory_WithoutProperties_LeavesPropertiesNull()
        {
            LogMessage log = LogMessage.Info("plain");

            Assert.Null(log.Properties);
            Assert.Null(log.StructuredProperties);
        }

        [Fact]
        public void For_SinglePropertyKeepsCallerAndCategory()
        {
            LogSource source = LogMessage.For("Orders");
            LogMessage entry = source.Info<int>("created", ("id", 42));

            Assert.Equal("Orders", entry.Category);
            Assert.Equal(42, Props(entry)["id"]);
            Assert.StartsWith("LogStructuredTests.For_SinglePropertyKeepsCallerAndCategory:", entry.LocalOperationName);

            InvalidOperationException failure = new InvalidOperationException(AaDuplicateLiteral1);
            LogMessage failed = source.Error<int>(AaDuplicateLiteral1, failure, ("id", 42));
            Assert.Equal(failure.GetType().FullName, failed.ExceptionType);
            Assert.Equal(42, Props(failed)["id"]);
            Assert.Equal(nameof(For_SinglePropertyKeepsCallerAndCategory), failed.CallerMemberName);
        }

        [Fact]
        public void For_StampsTypeCategory_AndRejectsEmptyName()
        {
            LogSource log = LogMessage.For<LogStructuredTests>();

            LogMessage message = log.Warning("late", new TimeoutException("t"), (AaDuplicateLiteral2, 5));

            Assert.Equal(typeof(LogStructuredTests).FullName, message.Category);
            Assert.Equal(MessageType.Warning, message.messageType);
            Assert.Equal(typeof(TimeoutException).FullName, message.ExceptionType);
            Assert.Equal(5, Props(message)[AaDuplicateLiteral2]);
            Assert.StartsWith("LogStructuredTests.", message.LocalOperationName);
            Assert.Equal("Custom", LogMessage.For("Custom").Debug("x").Category);
            Assert.Throws<ArgumentException>(() => LogMessage.For(""));
        }

        [Fact]
        public void LogAdded_HandlersRunSynchronouslyOnTheLoggingThread()
        {
            string marker = "sync-" + Guid.NewGuid().ToString("N");
            int handlerThread = -1;
            LogMessage.LogAddedEventHandler handler = (sender, e) =>
            {
                if (string.Equals(e.Log.Message, marker, StringComparison.Ordinal))
                {
                    handlerThread = Environment.CurrentManagedThreadId;
                }
            };
            LogMessage.LogAdded += handler;
            try
            {
                LogMessage.Info(marker);

                Assert.Equal(Environment.CurrentManagedThreadId, handlerThread);
            }
            finally
            {
                LogMessage.LogAdded -= handler;
            }
        }

        [Fact]
        public void LogMessageLoggerProvider_CreatesCategoryLoggers()
        {
            using LogMessageLoggerProvider provider = new LogMessageLoggerProvider(LogLevel.Debug);
            using LogStoreCapture capture = LogStoreCapture.Start();

            provider.CreateLogger("Third.Party").LogDebug("hello");

            Assert.Equal("Third.Party", Assert.Single(capture.Entries).Category);
        }

        [Fact]
        public void LogMessageLogger_IsEnabledRespectsFloorAndNone_AndScopesAddProperties()
        {
            LogMessageLogger logger = new LogMessageLogger("c", LogLevel.Warning);
            Assert.False(logger.IsEnabled(LogLevel.Information));
            Assert.True(logger.IsEnabled(LogLevel.Critical));
            Assert.False(logger.IsEnabled(LogLevel.None));
            Assert.False(new LogMessageLogger("c", LogLevel.None).IsEnabled(LogLevel.Critical));
            Assert.Throws<ArgumentException>(() => new LogMessageLogger("", LogLevel.Warning));
            Assert.Equal(MessageType.Trace, LogMessageLogger.ToMessageType(LogLevel.Trace));
            Assert.Equal(MessageType.Informational, LogMessageLogger.ToMessageType(LogLevel.Information));
            Assert.Throws<ArgumentOutOfRangeException>(() => LogMessageLogger.ToMessageType(LogLevel.None));

            using LogStoreCapture capture = LogStoreCapture.Start();
            using (logger.BeginScope(new Dictionary<string, object> { ["jobId"] = "j1" }))
            using (logger.BeginScope("plain text"))
            {
                logger.LogError(AaDuplicateLiteral1);
            }

            LogMessage log = Assert.Single(capture.Entries);
            Assert.Equal("j1", Props(log)["jobId"]);
            Assert.Equal("plain text", Props(log)["scope"]);
        }

        [Fact]
        public void LogMessageLogger_MapsLevelsStateEventIdAndException()
        {
            using LogStoreCapture capture = LogStoreCapture.Start();
            LogMessageLogger logger = new LogMessageLogger(AaDuplicateLiteral3, LogLevel.Information);

            logger.LogWarning(new EventId(12), new InvalidOperationException("x"), "Retry {Attempt} for {Url}", 3, "https://a");
            logger.LogDebug("dropped");

            LogMessage log = Assert.Single(capture.Entries);
            Assert.Equal(MessageType.Warning, log.messageType);
            Assert.Equal(AaDuplicateLiteral3, log.Category);
            Assert.Equal(AaDuplicateLiteral3, log.LocalOperationName);
            Assert.StartsWith("Retry 3 for https://a", log.Message);
            Assert.Equal(typeof(InvalidOperationException).FullName, log.ExceptionType);
            Assert.Equal(3, Props(log)["Attempt"]);
            Assert.Equal("Retry {Attempt} for {Url}", Props(log)["template"]);
            Assert.Equal(12, Props(log)["eventId"]);
        }

        [Fact]
        public async Task LogStoreCapture_IsIsolatedPerAsyncFlow()
        {
            string markerA = "cap-a-" + Guid.NewGuid().ToString("N");
            string markerB = "cap-b-" + Guid.NewGuid().ToString("N");
            using Barrier barrier = new Barrier(2);

            Task<IReadOnlyList<LogMessage>> a = Task.Run(() => CaptureWhileOtherLogs(markerA, barrier));
            Task<IReadOnlyList<LogMessage>> b = Task.Run(() => CaptureWhileOtherLogs(markerB, barrier));

            IReadOnlyList<LogMessage> entriesA = await a;
            IReadOnlyList<LogMessage> entriesB = await b;
            Assert.Single(entriesA);
            Assert.Equal(markerA, entriesA[0].Message);
            Assert.Single(entriesB);
            Assert.Equal(markerB, entriesB[0].Message);
        }

        [Fact]
        public void LogStoreCapture_NestsAndStopsOnDispose()
        {
            using LogStoreCapture outer = LogStoreCapture.Start();
            LogStoreCapture inner = LogStoreCapture.Start();
            LogMessage.Error("both");
            inner.Dispose();
            LogMessage.Error(AaDuplicateLiteral4);

            Assert.Single(inner.Entries);
            Assert.Equal(2, outer.Entries.Count);
            Assert.True(outer.Contains(MessageType.Error, AaDuplicateLiteral4));
            Assert.False(inner.Contains(MessageType.Error, AaDuplicateLiteral4));
            Assert.Equal(2, outer.OfLevel(MessageType.Error).Count);
            Assert.Empty(outer.OfLevel(MessageType.Warning));
        }

        [Fact]
        public void Properties_SerializeEveryValueKindWithoutThrowing()
        {
            DateTime when = new DateTime(2026, 11, 12, 1, 2, 3, DateTimeKind.Utc);

            LogMessage log = LogMessage.Error("kinds", ("nan", double.NaN), ("when", when), ("level", MessageType.Debug), ("none", null));

            Assert.Equal("{\"nan\":\"NaN\",\"when\":\"2026-11-12T01:02:03.0000000Z\",\"level\":\"Debug\",\"none\":null}", log.Properties);
        }

        [Fact]
        public void Property_WhoseToStringThrows_DoesNotBreakLogging()
        {
            LogMessage log = LogMessage.Warning("still logged", ("bad", new ThrowingToString()));

            Assert.Contains("ToString threw InvalidOperationException", log.Properties);
        }

        [Fact]
        public void Property_WhoseToStringThrows_IsLoggedAtWarningWithTheException()
        {
            using LogStoreCapture capture = LogStoreCapture.Start();

            LogMessage.Warning("still logged", ("bad", new ThrowingToString()));

            Assert.True(capture.Contains(MessageType.Warning, "ToString of a"));
            LogMessage failure = capture.OfLevel(MessageType.Warning)[0];
            Assert.Equal("System.InvalidOperationException", failure.ExceptionType);
            Assert.Contains("bad ToString", failure.Message);
        }

        [Fact]
        public async Task Scope_FlowsIntoTasksAndIsIsolatedBetweenFlows()
        {
            TaskCompletionSource firstReady = new(TaskCreationOptions.RunContinuationsAsynchronously);
            TaskCompletionSource secondReady = new(TaskCreationOptions.RunContinuationsAsynchronously);
            Task<LogMessage> a = Task.Run(async () =>
            {
                using (LogMessage.Scope(("flow", "a")))
                {
                    firstReady.SetResult();
                    await secondReady.Task.WaitAsync(TimeSpan.FromSeconds(5));
                    return LogMessage.Info("a");
                }
            });
            Task<LogMessage> b = Task.Run(async () =>
            {
                using (LogMessage.Scope(("flow", "b")))
                {
                    secondReady.SetResult();
                    await firstReady.Task.WaitAsync(TimeSpan.FromSeconds(5));
                    return LogMessage.Info("b");
                }
            });
            LogMessage inner;
            using (LogMessage.Scope(("flow", "parent")))
            {
                inner = await Task.Run(() => LogMessage.Info("child"));
            }

            Assert.Equal("a", Props((await a))["flow"]);
            Assert.Equal("b", Props((await b))["flow"]);
            Assert.Equal("parent", Props(inner)["flow"]);
        }

        [Fact]
        public void Scope_MergesOuterFirstAndCallSiteWins()
        {
            using (LogMessage.Scope((AaDuplicateLiteral2, 1), (AaDuplicateLiteral5, "outer")))
            using (LogMessage.Scope((AaDuplicateLiteral5, "inner")))
            {
                LogMessage log = LogMessage.Info("scoped", (AaDuplicateLiteral2, 2));

                Assert.Equal(2, Props(log)[AaDuplicateLiteral2]);
                Assert.Equal("inner", Props(log)[AaDuplicateLiteral5]);
            }

            Assert.Null(LogMessage.Info("after").StructuredProperties);
        }

        [Fact]
        public void Warning_WithExceptionAndProperties_StoresAll()
        {
            InvalidOperationException ex = new InvalidOperationException("boom");

            LogMessage log = LogMessage.Warning("Refund failed", ex, (AaDuplicateLiteral2, 42L), (AaDuplicateLiteral5, "aaa"));

            Assert.Equal(MessageType.Warning, log.messageType);
            Assert.Equal(typeof(InvalidOperationException).FullName, log.ExceptionType);
            Assert.Contains("boom", log.Message);
            Assert.Equal(42L, Props(log)[AaDuplicateLiteral2]);
            Assert.Equal("aaa", Props(log)[AaDuplicateLiteral5]);
            Assert.Equal("{\"orderId\":42,\"store\":\"aaa\"}", log.Properties);
        }

        private static IReadOnlyList<LogMessage> CaptureWhileOtherLogs(string marker, Barrier barrier)
        {
            using LogStoreCapture capture = LogStoreCapture.Start();
            barrier.SignalAndWait();
            LogMessage.Warning(marker);
            barrier.SignalAndWait();
            return capture.Entries;
        }
        private static IReadOnlyDictionary<string, object?> Props(LogMessage log)
        {
            Assert.NotNull(log.StructuredProperties);
            return log.StructuredProperties;
        }

        private sealed class ThrowingToString
        {
            public override string ToString() => FailFormatting();

            private static string FailFormatting() => throw new InvalidOperationException("bad ToString");
        }
    }
}
