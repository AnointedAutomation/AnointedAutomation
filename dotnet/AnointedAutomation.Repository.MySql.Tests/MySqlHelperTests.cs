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
    /// Unit tests for the MySqlHelper class.
    /// </summary>
    [Collection("MySqlHelperLogs")]
    public class MySqlHelperTests
    {

        [Fact]
        public void AddLog_AddsLogToQueue()
        {
            // Arrange
            MySqlHelper.ClearLogs();
            System.Reflection.MethodInfo? addLogMethod = typeof(MySqlHelper).GetMethod("AddLog",
                System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static);
            Assert.NotNull(addLogMethod);

            // Act
            addLogMethod.Invoke(null, new object[] { LogMessage.Informational("Test message") });

            // Assert
            IList<LogMessage> logs = MySqlHelper.GetLogs();
            Assert.Single(logs);
        }

        [Fact]
        public void AddLog_TriggersLogAddedEvent()
        {
            // Arrange
            MySqlHelper.ClearLogs();
            bool eventRaised = false;
            LogMessage? capturedLog = null;

            EventHandler<LogMessageEventArgs> handler = (sender, e) =>
            {
                eventRaised = true;
                capturedLog = e.Log;
            };
            MySqlHelper.LogAdded += handler;

            System.Reflection.MethodInfo? addLogMethod = typeof(MySqlHelper).GetMethod("AddLog",
                System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static);
            Assert.NotNull(addLogMethod);

            // Act
            LogMessage testLog = LogMessage.Error("Test error");
            addLogMethod.Invoke(null, new object[] { testLog });

            // Assert
            Assert.True(eventRaised);
            Assert.Equal(testLog, capturedLog);

            // Cleanup
            MySqlHelper.LogAdded -= handler;
        }

        [Fact]
        public void ClearLogs_EmptiesLogQueue()
        {
            // Arrange - Add some logs using reflection
            System.Reflection.MethodInfo? addLogMethod = typeof(MySqlHelper).GetMethod("AddLog",
                System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static);
            Assert.NotNull(addLogMethod);
            addLogMethod.Invoke(null, new object[] { LogMessage.Informational("Test log 1") });
            addLogMethod.Invoke(null, new object[] { LogMessage.Informational("Test log 2") });

            // Act
            MySqlHelper.ClearLogs();

            // Assert
            IList<LogMessage> logs = MySqlHelper.GetLogs();
            Assert.Empty(logs);
        }

        [Fact]
        public void ClearLogs_TriggersLogClearedEvent()
        {
            // Arrange
            bool eventRaised = false;
            EventHandler handler = (sender, e) => eventRaised = true;
            MySqlHelper.LogCleared += handler;

            // Act
            MySqlHelper.ClearLogs();

            // Assert
            Assert.True(eventRaised);

            // Cleanup
            MySqlHelper.LogCleared -= handler;
        }
        [Fact]
        public void DefaultConstructor_CreatesInstance()
        {
            // Act
            MySqlHelper helper = new MySqlHelper();

            // Assert
            Assert.NotNull(helper);
            InvalidOperationException error = Assert.Throws<InvalidOperationException>(() => helper.Database);
            Assert.Contains("has not been set", error.Message);
            Assert.Null(helper.DbName);
            Assert.Null(helper.ConnectionString);
        }

        [Fact]
        public void GetLogs_ReturnsLogCollection()
        {
            // Arrange
            MySqlHelper.ClearLogs();

            // Act
            IList<LogMessage> logs = MySqlHelper.GetLogs();

            // Assert
            Assert.NotNull(logs);
            Assert.Empty(logs);
        }

        [Fact]
        public void Interface_IsImplemented()
        {
            // Arrange
            MySqlHelper helper = new MySqlHelper();

            // Assert
            Assert.IsAssignableFrom<IMySqlHelper>(helper);
        }

        [Fact]
        public void MySqlHelperConnector_LogsError_WhenConnectionFails()
        {
            // Arrange
            Mock<IMySqlHelper> mockHelper = new Mock<IMySqlHelper>();
            Mock<DbContext> mockContext = new Mock<DbContext>();

            mockHelper.Setup(x => x.CreateDbContext(It.IsAny<string>()))
                .Returns(mockContext.Object);
            mockHelper.SetupProperty(x => x.Database);
            mockHelper.SetupProperty(x => x.ConnectionString);
            mockHelper.Setup(x => x.TestConnection()).Returns(false);

            MySqlHelper.ClearLogs();

            // Act
            MySqlHelper.MySqlHelperConnector(mockHelper.Object, "invalid-connection");

            // Assert
            IList<LogMessage> logs = MySqlHelper.GetLogs();
            Assert.True(logs.Count > 0, "Error should be logged when connection fails");
        }

        [Fact]
        public void MySqlHelperConnector_LogsError_WhenExceptionThrown()
        {
            // Arrange
            Mock<IMySqlHelper> mockHelper = new Mock<IMySqlHelper>();
            Mock<DbContext> mockContext = new Mock<DbContext>();

            mockHelper.Setup(x => x.CreateDbContext(It.IsAny<string>()))
                .Returns(mockContext.Object);
            mockHelper.SetupProperty(x => x.Database);
            mockHelper.SetupProperty(x => x.ConnectionString);
            mockHelper.Setup(x => x.TestConnection())
                .Throws(new Exception("Connection error"));

            MySqlHelper.ClearLogs();

            // Act
            MySqlHelper.MySqlHelperConnector(mockHelper.Object, "error-connection");

            // Assert
            IList<LogMessage> logs = MySqlHelper.GetLogs();
            Assert.True(logs.Count > 0, "Error should be logged when exception is thrown");
        }

        [Fact]
        public void MySqlHelperConnector_PropagatesFatalException()
        {
            // Arrange - a fatal exception is not swallowed per the catch contract.
            Mock<IMySqlHelper> mockHelper = new Mock<IMySqlHelper>();
            Mock<DbContext> mockContext = new Mock<DbContext>();

            mockHelper.Setup(x => x.CreateDbContext(It.IsAny<string>()))
                .Returns(mockContext.Object);
            mockHelper.SetupProperty(x => x.Database);
            mockHelper.SetupProperty(x => x.ConnectionString);
            mockHelper.Setup(x => x.TestConnection())
                .Throws(new OutOfMemoryException("Fatal error"));

            MySqlHelper.ClearLogs();

            // Act & Assert
            Assert.Throws<OutOfMemoryException>(() => MySqlHelper.MySqlHelperConnector(mockHelper.Object, "error-connection"));
            Assert.Empty(MySqlHelper.GetLogs());
        }

        [Fact]
        public void MySqlHelperConnector_SetsUpHelper()
        {
            // Arrange
            Mock<IMySqlHelper> mockHelper = new Mock<IMySqlHelper>();
            Mock<DbContext> mockContext = new Mock<DbContext>();

            mockHelper.Setup(x => x.CreateDbContext(It.IsAny<string>()))
                .Returns(mockContext.Object);
            mockHelper.SetupProperty(x => x.Database);
            mockHelper.SetupProperty(x => x.ConnectionString);
            mockHelper.Setup(x => x.TestConnection()).Returns(true);

            string connectionString = "Server=localhost;Database=test;";

            MySqlHelper.ClearLogs();

            // Act
            IMySqlHelper result = MySqlHelper.MySqlHelperConnector(mockHelper.Object, connectionString);

            // Assert
            Assert.NotNull(result);
            Assert.Equal(connectionString, result.ConnectionString);
            mockHelper.Verify(x => x.CreateDbContext(connectionString), Times.Once);
            mockHelper.Verify(x => x.TestConnection(), Times.Once);
        }

        [Fact]
        public void Properties_CanBeSetAndRetrieved()
        {
            // Arrange
            MySqlHelper helper = new MySqlHelper();
            Mock<DbContext> mockContext = new Mock<DbContext>();

            // Act
            helper.Database = mockContext.Object;
            helper.DbName = "test-database";
            helper.ConnectionString = "Server=localhost;Database=test;";

            // Assert
            Assert.Equal(mockContext.Object, helper.Database);
            Assert.Equal("test-database", helper.DbName);
            Assert.Equal("Server=localhost;Database=test;", helper.ConnectionString);
        }
    }
}
