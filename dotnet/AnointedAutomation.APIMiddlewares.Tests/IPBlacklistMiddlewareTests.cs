// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

// Edited by Takeria Thompson
// Edited by Alexander Fields https://www.alexanderfields.me 2025-07-02 11:48:25
using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Http;
using Xunit;
using AnointedAutomation.APIMiddleware;
using AnointedAutomation.APIMiddleware.Objects;
using AnointedAutomation.Optimization.Logging;
using Moq;

namespace AnointedAutomation.APIMiddlewares.Tests
{
    [Collection("Sequential")]
    public sealed class IPBlacklistMiddlewareTests : IDisposable
    {
        public IPBlacklistMiddlewareTests()
        {
            // Clear state before each test
            IPBlacklist.ClearBlacklist();
            IPBlacklistMiddleware.ClearLogs();
        }

        [Fact]
        public void AddLog_AddsLogToQueue_AndTriggersEvent()
        {
            // Arrange
            IPBlacklistMiddleware.ClearLogs();
            var logMessage = LogMessage.Warning("Test log message");
            bool eventRaised = false;
            
            EventHandler<LogMessageEventArgs> handler = (sender, e) => 
            {
                eventRaised = true;
                Assert.Equal(logMessage, e.Log);
            };
            
            IPBlacklistMiddleware.LogAdded += handler;
            
            // Act
            IPBlacklistMiddleware.AddLog(logMessage);
            
            // Assert
            var logs = IPBlacklistMiddleware.GetLogs();
            Assert.Single(logs);
            Assert.Equal(logMessage, logs[0]);
            Assert.True(eventRaised, "LogAdded event should be triggered");
            
            // Cleanup
            IPBlacklistMiddleware.LogAdded -= handler;
        }

        /// <summary>
        /// Adding more messages than the buffer holds drops the oldest and keeps exactly the newest
        /// MaxBufferedLogs entries, while every added message still raises LogAdded. This bounds memory in a
        /// long-running process without losing the most recent evidence of a blocked request.
        /// </summary>
        [Fact]
        public void AddLog_OverCapacity_KeepsNewestAndRaisesEventPerMessage()
        {
            IPBlacklistMiddleware.ClearLogs();
            int events = 0;
            EventHandler<LogMessageEventArgs> handler = (sender, e) => events++;
            IPBlacklistMiddleware.LogAdded += handler;
            try
            {
                for (int i = 0; i < IPBlacklistMiddleware.MaxBufferedLogs + 5; i++)
                {
                    IPBlacklistMiddleware.AddLog(LogMessage.Warning("buffer test " + i.ToString(System.Globalization.CultureInfo.InvariantCulture)));
                }

                IList<LogMessage> logs = IPBlacklistMiddleware.GetLogs();
                Assert.Equal(IPBlacklistMiddleware.MaxBufferedLogs, logs.Count);
                Assert.Equal("buffer test 5", logs[0].Message);
                Assert.Equal("buffer test 1004", logs[logs.Count - 1].Message);
                Assert.Equal(IPBlacklistMiddleware.MaxBufferedLogs + 5, events);
            }
            finally
            {
                IPBlacklistMiddleware.LogAdded -= handler;
            }
        }

        [Fact]
        public void ClearLogs_EmptiesLogQueue_AndTriggersEvent()
        {
            // Arrange
            IPBlacklistMiddleware.AddLog(LogMessage.Warning("Test log message 1"));
            IPBlacklistMiddleware.AddLog(LogMessage.Warning("Test log message 2"));
            
            bool eventRaised = false;
            EventHandler handler = (sender, e) => eventRaised = true;
            
            IPBlacklistMiddleware.LogCleared += handler;
            
            // Act
            IPBlacklistMiddleware.ClearLogs();
            
            // Assert
            var logs = IPBlacklistMiddleware.GetLogs();
            Assert.Empty(logs);
            Assert.True(eventRaised, "LogCleared event should be triggered");
            
            // Cleanup
            IPBlacklistMiddleware.LogCleared -= handler;
        }
        [Fact]
        public void Constructor_CreatesInstance()
        {
            // Arrange
            RequestDelegate next = (context) => Task.CompletedTask;

            // Act
            var middleware = new IPBlacklistMiddleware(next);

            // Assert
            Assert.NotNull(middleware);
        }

        public void Dispose()
        {
            // Clear state after each test
            IPBlacklist.ClearBlacklist();
            IPBlacklistMiddleware.ClearLogs();
        }

        [Fact]
        public void GetLogs_ReturnsAllLogs()
        {
            // Arrange
            IPBlacklistMiddleware.ClearLogs();
            var log1 = LogMessage.Warning("Test log message 1");
            var log2 = LogMessage.Warning("Test log message 2");
            var log3 = LogMessage.Warning("Test log message 3");
            
            IPBlacklistMiddleware.AddLog(log1);
            IPBlacklistMiddleware.AddLog(log2);
            IPBlacklistMiddleware.AddLog(log3);
            
            // Act
            var logs = IPBlacklistMiddleware.GetLogs();
            
            // Assert
            Assert.Equal(3, logs.Count);
            Assert.Contains(log1, logs);
            Assert.Contains(log2, logs);
            Assert.Contains(log3, logs);
        }

        /// <summary>
        /// A request whose peer address is on the block list is answered with 403 and the rest of the pipeline never
        /// runs, with a log entry left behind for the operator. This is the core promise of the middleware: once an
        /// address has been banned, its traffic must not reach application code at all, or the ban would only be
        /// advisory while the application kept doing the work the ban was meant to prevent.
        /// </summary>
        [Fact]
        public async Task InvokeAsync_WithBlockedIP_Returns403()
        {
            // Arrange
            bool nextCalled = false;
            RequestDelegate next = (context) => 
            {
                nextCalled = true;
                return Task.CompletedTask;
            };
            
            var middleware = new IPBlacklistMiddleware(next);
            
            var context = new DefaultHttpContext();
            context.Connection.RemoteIpAddress = System.Net.IPAddress.Parse("203.0.113.20");
            
            // Add IP to blacklist
            IPBlacklist.AddBannedIP("203.0.113.20", "Test blocking for middleware test");
            
            // Clear any existing logs
            IPBlacklistMiddleware.ClearLogs();
            
            // Act
            await middleware.InvokeAsync(context);
            
            // Assert
            Assert.Equal(StatusCodes.Status403Forbidden, context.Response.StatusCode);
            Assert.False(nextCalled, "Next middleware should not be called for blocked IP");
            
            // Check if a log was added
            var logs = IPBlacklistMiddleware.GetLogs();
            Assert.NotEmpty(logs);
        }

        /// <summary>
        /// An address that is not on the block list is passed straight through to the rest of the pipeline and is not
        /// answered with 403. Without this every visitor would be blocked whenever the list happened to be empty or
        /// stale, turning a protective feature into a site-wide outage the moment the list was cleared.
        /// </summary>
        [Fact]
        public async Task InvokeAsync_WithNonBlockedIP_CallsNext()
        {
            // Arrange
            bool nextCalled = false;
            RequestDelegate next = (context) => 
            {
                nextCalled = true;
                return Task.CompletedTask;
            };
            
            var middleware = new IPBlacklistMiddleware(next);
            
            var context = new DefaultHttpContext();
            context.Connection.RemoteIpAddress = System.Net.IPAddress.Parse("203.0.113.21");
            
            // IP should not be blacklisted due to test setup
            
            // Act
            await middleware.InvokeAsync(context);
            
            // Assert
            Assert.True(nextCalled, "Next middleware should be called for non-blocked IP");
            Assert.NotEqual(StatusCodes.Status403Forbidden, context.Response.StatusCode);
        }
    }
}
