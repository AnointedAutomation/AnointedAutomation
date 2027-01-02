// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

// Edited by Takeria Thompson
// Copyright 2024 Anointed Automation Corporation. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me
// Stewarded by Alexander Fields

using AnointedAutomation.Logging;
using AnointedAutomation.Repository.MySql;
using Microsoft.EntityFrameworkCore;
using Moq;
using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Threading.Tasks;
using Xunit;

namespace AnointedAutomation.Repository.MySql.Tests
{

    /// <summary>
    /// Additional edge case tests for MySqlHelper logging.
    /// </summary>
    [Collection("MySqlHelperLogs")]
    public class MySqlHelperLoggingEdgeCaseTests
    {

        [Fact]
        public void AddLog_WithMultipleLogs_MaintainsOrder()
        {
            // Arrange
            MySqlHelper.ClearLogs();
            System.Reflection.MethodInfo? addLogMethod = typeof(MySqlHelper).GetMethod("AddLog",
                System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static);
            Assert.NotNull(addLogMethod);

            // Act
            addLogMethod.Invoke(null, new object[] { LogMessage.Informational("First") });
            addLogMethod.Invoke(null, new object[] { LogMessage.Informational("Second") });
            addLogMethod.Invoke(null, new object[] { LogMessage.Informational("Third") });

            // Assert
            IList<LogMessage> logs = MySqlHelper.GetLogs();
            Assert.Equal(3, logs.Count);
            Assert.Equal("First", logs[0].Message);
            Assert.Equal("Second", logs[1].Message);
            Assert.Equal("Third", logs[2].Message);
        }

        [Fact]
        public void ClearLogs_MultipleTimes_DoesNotThrow()
        {
            // Arrange
            System.Reflection.MethodInfo? addLogMethod = typeof(MySqlHelper).GetMethod("AddLog",
                System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static);
            Assert.NotNull(addLogMethod);
            addLogMethod.Invoke(null, new object[] { LogMessage.Informational("Test") });

            // Act - Clear multiple times in a row
            Exception ex = Record.Exception(() =>
            {
                MySqlHelper.ClearLogs();
                MySqlHelper.ClearLogs();
                MySqlHelper.ClearLogs();
            });

            // Assert
            Assert.Null(ex);
            Assert.Empty(MySqlHelper.GetLogs());
        }

        [Fact]
        public void ClearLogs_WhenEmpty_DoesNotThrow()
        {
            // Arrange
            MySqlHelper.ClearLogs(); // Ensure empty first

            // Act
            Exception ex = Record.Exception(() => MySqlHelper.ClearLogs());

            // Assert
            Assert.Null(ex);
        }
        [Fact]
        public void GetLogs_ReturnsArray_NotOriginalCollection()
        {
            // Arrange
            MySqlHelper.ClearLogs();
            System.Reflection.MethodInfo? addLogMethod = typeof(MySqlHelper).GetMethod("AddLog",
                System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static);
            Assert.NotNull(addLogMethod);
            addLogMethod.Invoke(null, new object[] { LogMessage.Informational("Test log") });

            // Act
            IList<LogMessage> logs1 = MySqlHelper.GetLogs();
            IList<LogMessage> logs2 = MySqlHelper.GetLogs();

            // Assert - Should be separate array instances
            Assert.NotSame(logs1, logs2);
        }

        [Fact]
        public void LogAdded_RaisedWithCorrectEventArgs()
        {
            // Arrange
            MySqlHelper.ClearLogs();
            LogMessageEventArgs? capturedArgs = null;
            EventHandler<LogMessageEventArgs> handler = (sender, e) => capturedArgs = e;
            MySqlHelper.LogAdded += handler;

            System.Reflection.MethodInfo? addLogMethod = typeof(MySqlHelper).GetMethod("AddLog",
                System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static);
            Assert.NotNull(addLogMethod);
            LogMessage testMessage = LogMessage.Warning("Test warning");

            // Act
            addLogMethod.Invoke(null, new object[] { testMessage });

            // Assert
            Assert.NotNull(capturedArgs);
            Assert.Equal(testMessage, capturedArgs.Log);

            // Cleanup
            MySqlHelper.LogAdded -= handler;
        }

        [Fact]
        public void LogCleared_RaisedWithNullSender()
        {
            // Arrange
            object? capturedSender = new object(); // Initialize with non-null to verify it becomes null
            EventArgs? capturedArgs = null;
            EventHandler handler = (sender, e) =>
            {
                capturedSender = sender;
                capturedArgs = e;
            };
            MySqlHelper.LogCleared += handler;

            // Act
            MySqlHelper.ClearLogs();

            // Assert
            Assert.Null(capturedSender);
            Assert.Same(EventArgs.Empty, capturedArgs);

            // Cleanup
            MySqlHelper.LogCleared -= handler;
        }

        [Fact]
        public void LogCleared_WithNoHandlers_DoesNotThrow()
        {
            // Arrange - Event handlers could be attached from other tests, so we verify the behavior doesn't throw

            // Act
            Exception ex = Record.Exception(() => MySqlHelper.ClearLogs());

            // Assert
            Assert.Null(ex);
        }
    }
}
