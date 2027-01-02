// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

// Edited by Takeria Thompson
using System;
using System.Collections.Generic;
using AnointedAutomation.Logging;
using Xunit;

namespace AnointedAutomation.Logging.Tests
{
    /// <summary>
    /// The pre-subscription buffer behind LogAdded (each test uses its own dispatcher, never the global one).
    /// </summary>
    public class LogDispatcherTests
    {

        private const string AaDuplicateLiteral1 = "Named";
        private const string AaDuplicateLiteral2 = "three";
        private const string AaDuplicateLiteral3 = "subscriber failure";

        [Fact]
        public void AfterAllUnsubscribe_NothingIsBufferedAgain()
        {
            LogDispatcher dispatcher = new LogDispatcher(5);
            Assert.True(dispatcher.EnableBuffering());
            LogMessage.LogAddedEventHandler handler = (s, e) => { };
            dispatcher.Subscribe(handler);
            dispatcher.Unsubscribe(handler);

            dispatcher.Raise(Row("late", "S"));

            Assert.Equal(0, dispatcher.PendingCount);
        }

        [Fact]
        public void BufferingIsOffByDefault_AndCannotStartAfterASubscriber()
        {
            LogDispatcher dispatcher = new LogDispatcher(5);
            dispatcher.Raise(Row("unbuffered", "S"));
            Assert.Equal(0, dispatcher.PendingCount);
            List<string?> seen = new List<string?>();

            dispatcher.Subscribe((s, e) => seen.Add(e.Log.Message));

            Assert.Empty(seen);
            Assert.False(dispatcher.EnableBuffering());
        }

        [Fact]
        public void FirstSubscriber_ReceivesBufferedLogsInOrder_WithSourceRestamped()
        {
            LogDispatcher dispatcher = new LogDispatcher(10);
            Assert.True(dispatcher.EnableBuffering());
            dispatcher.Raise(Row("one", LogMessage.UnsetMessageSource));
            dispatcher.Raise(Row("two", AaDuplicateLiteral1));
            Assert.Equal(2, dispatcher.PendingCount);
            List<LogMessage> first = new List<LogMessage>();
            List<LogMessage> second = new List<LogMessage>();

            dispatcher.Subscribe((s, e) => first.Add(e.Log));
            dispatcher.Subscribe((s, e) => second.Add(e.Log));
            dispatcher.Raise(Row(AaDuplicateLiteral2, AaDuplicateLiteral1));

            Assert.Equal(new[] { "one", "two", AaDuplicateLiteral2 }, first.ConvertAll(l => l.Message));
            Assert.Equal(LogMessage.MessageSourceSetter, first[0].MessageSource);
            Assert.Equal(AaDuplicateLiteral1, first[1].MessageSource);
            Assert.Equal(new[] { AaDuplicateLiteral2 }, second.ConvertAll(l => l.Message));
            Assert.Equal(0, dispatcher.PendingCount);
        }

        [Fact]
        public void LoggingFaults_FailureWhileAnotherIsBeingLogged_GoesToConsoleErrorOnly()
        {
            string outer = "outer-probe-" + Guid.NewGuid().ToString("N");
            string nested = "nested-probe-" + Guid.NewGuid().ToString("N");
            LogMessage.LogAddedEventHandler handler = (s, e) =>
            {
                if (e.Log.Message != null && e.Log.Message.Contains(outer, StringComparison.Ordinal))
                {
                    LoggingFaults.LogFailure(nested, new InvalidOperationException("nested failure"));
                }
            };
            System.IO.TextWriter original = Console.Error;
            System.IO.StringWriter captured = new System.IO.StringWriter();
            Console.SetError(captured);
            LogMessage.LogAdded += handler;
            try
            {
                using LogStoreCapture capture = LogStoreCapture.Start();

                LoggingFaults.LogFailure(outer, new InvalidOperationException("outer failure"));

                Assert.True(capture.Contains(MessageType.Warning, outer));
                Assert.False(capture.Contains(MessageType.Warning, nested));
                Assert.Contains(nested, captured.ToString());
                Assert.Contains("nested failure", captured.ToString());
            }
            finally
            {
                LogMessage.LogAdded -= handler;
                Console.SetError(original);
            }
        }

        [Fact]
        public void Overflow_DropsOldest_AndWarnsWithTheDroppedCount()
        {
            LogDispatcher dispatcher = new LogDispatcher(2);
            Assert.True(dispatcher.EnableBuffering());
            dispatcher.Raise(Row("a", "S"));
            dispatcher.Raise(Row("b", "S"));
            dispatcher.Raise(Row("c", "S"));
            List<string?> seen = new List<string?>();
            using LogStoreCapture capture = LogStoreCapture.Start();

            dispatcher.Subscribe((s, e) => seen.Add(e.Log.Message));

            Assert.Equal(new[] { "b", "c" }, seen);
            Assert.True(capture.Contains(MessageType.Warning, "1 log message(s) raised before the first LogAdded subscriber were dropped"));
        }

        [Fact]
        public void ThrowingSubscriber_DoesNotStopOthers_AndNullIsIgnored()
        {
            LogDispatcher dispatcher = new LogDispatcher(5);
            bool secondCalled = false;
            dispatcher.Subscribe(null);
            dispatcher.Subscribe((s, e) => throw new InvalidOperationException(AaDuplicateLiteral3));
            dispatcher.Subscribe((s, e) => secondCalled = true);

            dispatcher.Raise(Row("x", "S"));

            Assert.True(secondCalled);
            Assert.Throws<ArgumentOutOfRangeException>(() => new LogDispatcher(0));
        }

        [Fact]
        public void ThrowingSubscriber_IsLoggedAtWarningWithTheFullException()
        {
            LogDispatcher dispatcher = new LogDispatcher(5);
            dispatcher.Subscribe((s, e) => throw new InvalidOperationException(AaDuplicateLiteral3));
            using LogStoreCapture capture = LogStoreCapture.Start();

            dispatcher.Raise(Row("payload that must not be copied into the failure log", "S"));

            Assert.True(capture.Contains(MessageType.Warning, "LogAdded subscriber"));
            LogMessage failure = capture.OfLevel(MessageType.Warning)[0];
            Assert.Equal("System.InvalidOperationException", failure.ExceptionType);
            Assert.Contains(AaDuplicateLiteral3, failure.Message);
            Assert.DoesNotContain("payload that must not be copied", failure.Message);
        }
        private static LogMessage Row(string text, string source)
        {
            return new LogMessage { Message = text, MessageSource = source, messageType = MessageType.Informational };
        }
    }
}
