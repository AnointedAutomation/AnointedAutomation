// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

// Edited by Takeria Thompson
// Edited by Alexander Fields https://www.alexanderfields.me 2025-07-02 11:48:25
using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using AnointedAutomation.Logging;
using MongoDB.Driver;
using Xunit;
using Moq;

namespace AnointedAutomation.Repository.Mongo.Tests
{
    public class MongoHelperTests
    {
        [Fact]
        public void AddLog_AddsLogToQueue_AndTriggersEvent()
        {
            // Arrange
            MongoHelper.ClearLogs();
            bool eventRaised = false;

            EventHandler<LogMessageEventArgs> handler = (sender, e) => eventRaised = true;
            MongoHelper.LogAdded += handler;

            // Use reflection to call the protected method
            _ = new MongoHelper();
            System.Reflection.MethodInfo? methodInfo = typeof(MongoHelper).GetMethod("AddLog", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static);
            Assert.NotNull(methodInfo);
            object[] parameters = new object[] { LogMessage.Informational("Test log message") };

            // Act
            methodInfo.Invoke(null, parameters);

            // Assert
            IList<LogMessage> logs = MongoHelper.GetLogs();
            Assert.Single(logs);
            Assert.True(eventRaised, "LogAdded event should be triggered");

            // Cleanup
            MongoHelper.LogAdded -= handler;
        }

        [Fact]
        public void ClearLogs_EmptiesLogQueue_AndTriggersEvent()
        {
            // Arrange
            // Add some logs (using reflection to call the protected method)
            System.Reflection.MethodInfo? methodInfo = typeof(MongoHelper).GetMethod("AddLog", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static);
            Assert.NotNull(methodInfo);
            methodInfo.Invoke(null, new object[] { LogMessage.Informational("Test log message 1") });
            methodInfo.Invoke(null, new object[] { LogMessage.Informational("Test log message 2") });

            bool eventRaised = false;
            EventHandler handler = (sender, e) => eventRaised = true;

            MongoHelper.LogCleared += handler;

            // Act
            MongoHelper.ClearLogs();

            // Assert
            IList<LogMessage> logs = MongoHelper.GetLogs();
            Assert.Empty(logs);
            Assert.True(eventRaised, "LogCleared event should be triggered");

            // Cleanup
            MongoHelper.LogCleared -= handler;
        }

        [Fact]
        public void ConnectionStringBuilder_EncodesPasswordWithSpecialCharacters()
        {
            // Arrange
            string username = "testuser";
            string password = "test@pass&";
            string cluster = "testcluster";
            string region = "testregion";

            // Act
            string connectionString = MongoHelper.ConnectionStringBuilder(username, password, cluster, region);

            // Assert
            string encodedPassword = Uri.EscapeDataString(password);
            string expected = $"mongodb+srv://{username}:{encodedPassword}@{cluster}.{region}.mongodb.net/?retryWrites=true&w=majority";
            Assert.Equal(expected, connectionString);
        }

        [Fact]
        public void ConnectionStringBuilder_EscapesUsernameAndSpaces()
        {
            string connectionString = MongoHelper.ConnectionStringBuilder("us@er:/x", "pa ss", "cluster", "region");

            Assert.Equal("mongodb+srv://us%40er%3A%2Fx:pa%20ss@cluster.region.mongodb.net/?retryWrites=true&w=majority", connectionString);
        }

        [Fact]
        public void ConnectionStringBuilder_FormatsConnectionStringCorrectly()
        {
            // Arrange
            string username = "testuser";
            string password = "testpass";
            string cluster = "testcluster";
            string region = "testregion";

            // Act
            string connectionString = MongoHelper.ConnectionStringBuilder(username, password, cluster, region);

            // Assert
            string expected = $"mongodb+srv://{username}:{Uri.EscapeDataString(password)}@{cluster}.{region}.mongodb.net/?retryWrites=true&w=majority";
            Assert.Equal(expected, connectionString);
        }

        [Fact]
        public void ConnectionStringBuilder_HandlesEmptyPassword()
        {
            // Arrange
            string username = "testuser";
            string password = "";
            string cluster = "testcluster";
            string region = "testregion";

            // Act
            string connectionString = MongoHelper.ConnectionStringBuilder(username, password, cluster, region);

            // Assert
            string expected = $"mongodb+srv://{username}:@{cluster}.{region}.mongodb.net/?retryWrites=true&w=majority";
            Assert.Equal(expected, connectionString);
        }

        [Fact]
        public void CreateMongoDbInstance_ReturnsValidDatabase()
        {
            // Arrange
            MongoHelper mongoHelper = new MongoHelper();
            string dbName = "test-db";
            string connectionString = "mongodb://localhost:27017";

            // Act
            IMongoDatabase database = mongoHelper.CreateMongoDbInstance(dbName, connectionString);

            // Assert
            Assert.NotNull(database);
        }

        [Fact]
        public void Database_Property_CanBeSetAndRetrieved()
        {
            // Arrange
            MongoHelper mongoHelper = new MongoHelper();
            Mock<IMongoDatabase> mockDatabase = new Mock<IMongoDatabase>();

            // Act
            mongoHelper.Database = mockDatabase.Object;

            // Assert
            Assert.Equal(mockDatabase.Object, mongoHelper.Database);
        }

        [Fact]
        public void Database_RejectsNull_AndKeepsThePreviousValue()
        {
            MongoHelper mongoHelper = new MongoHelper();
            Mock<IMongoDatabase> mockDatabase = new Mock<IMongoDatabase>();
            mongoHelper.Database = mockDatabase.Object;

            Assert.Throws<ArgumentNullException>(() => mongoHelper.Database = NullArgument.Of<IMongoDatabase>());

            Assert.Same(mockDatabase.Object, mongoHelper.Database);
        }

        [Fact]
        public void DbName_Property_CanBeSetAndRetrieved()
        {
            // Arrange
            MongoHelper mongoHelper = new MongoHelper();
            string expectedDbName = "test-database-name";

            // Act
            mongoHelper.DbName = expectedDbName;

            // Assert
            Assert.Equal(expectedDbName, mongoHelper.DbName);
        }

        [Fact]
        public void DefaultConstructor_CreatesInstance()
        {
            // Act
            MongoHelper mongoHelper = new MongoHelper();

            // Assert
            Assert.NotNull(mongoHelper);
            InvalidOperationException error = Assert.Throws<InvalidOperationException>(() => mongoHelper.Database);
            Assert.Contains("has not been set", error.Message);
        }

        [Fact]
        public void GetIdFromObjAsString_ReturnsIdAsString()
        {
            // Arrange
            MongoTestDocument testDoc = new MongoTestDocument { _id = "test-id", Name = "Test", Age = 30 };

            // Act
            string? id = MongoHelper.GetIdFromObjAsString(testDoc);

            // Assert
            Assert.Equal("test-id", id);
        }

        [Fact]
        public void GetIdFromObjAsString_ReturnsNull_WhenNoIdProperty()
        {
            // Arrange
            object objWithNoId = new { Name = "Test", Age = 30 };

            // Act
            string? id = MongoHelper.GetIdFromObjAsString(objWithNoId);

            // Assert
            Assert.Null(id);
        }

        [Fact]
        public void GetIdFromObjAsString_WithNullObject_ThrowsTargetException()
        {
            // Arrange
            MongoTestDocument testDoc = NullArgument.Of<MongoTestDocument>();

            // Act & Assert
            // When the object is null but the type has an _id property,
            // GetValue throws TargetException because you can't get a property from null
            Exception ex = Record.Exception(() => MongoHelper.GetIdFromObjAsString(testDoc));

            Assert.NotNull(ex);
            Assert.IsType<System.Reflection.TargetException>(ex);
        }

        [Fact]
        public void GetIdFromObj_ReturnsIdProperty()
        {
            // Arrange
            MongoTestDocument testDoc = new MongoTestDocument { _id = "test-id", Name = "Test", Age = 30 };

            // Act
            object? id = MongoHelper.GetIdFromObj(testDoc);

            // Assert
            Assert.Equal("test-id", id);
        }

        [Fact]
        public void GetIdFromObj_ReturnsNull_WhenNoIdProperty()
        {
            // Arrange
            object objWithNoId = new { Name = "Test", Age = 30 };

            // Act
            object? id = MongoHelper.GetIdFromObj(objWithNoId);

            // Assert
            Assert.Null(id);
        }

        [Fact]
        public void GetIdFromObj_WithNullObject_ThrowsTargetException()
        {
            // Arrange
            MongoTestDocument testDoc = NullArgument.Of<MongoTestDocument>();

            // Act & Assert
            // When the object is null but the type has an _id property,
            // GetValue throws TargetException because you can't get a property from null
            Exception ex = Record.Exception(() => MongoHelper.GetIdFromObj(testDoc));

            Assert.NotNull(ex);
            Assert.IsType<System.Reflection.TargetException>(ex);
        }

        [Fact]
        public void GetLogs_ReturnsAllLogs()
        {
            // Arrange
            MongoHelper.ClearLogs();

            // Add some logs (using reflection to call the protected method)
            System.Reflection.MethodInfo? methodInfo = typeof(MongoHelper).GetMethod("AddLog", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static);
            Assert.NotNull(methodInfo);

            LogMessage log1 = LogMessage.Informational("Test log message 1");
            LogMessage log2 = LogMessage.Informational("Test log message 2");
            LogMessage log3 = LogMessage.Informational("Test log message 3");

            methodInfo.Invoke(null, new object[] { log1 });
            methodInfo.Invoke(null, new object[] { log2 });
            methodInfo.Invoke(null, new object[] { log3 });

            // Act
            IList<LogMessage> logs = MongoHelper.GetLogs();

            // Assert
            Assert.Equal(3, logs.Count);
        }

        [Fact]
        public void MongoHelperConnector_LogsAndThrows_WhenConnectionTestReturnsNull()
        {
            Mock<IMongoHelper> mockHelper = new Mock<IMongoHelper>();
            Mock<IMongoDatabase> mockDatabase = new Mock<IMongoDatabase>();
            mockHelper.Setup(x => x.CreateMongoDbInstance(It.IsAny<string>(), It.IsAny<string>()))
                .Returns(mockDatabase.Object);
            mockHelper.SetupProperty(x => x.Database);
            mockHelper.SetupProperty(x => x.DbName);
            mockHelper.Setup(x => x.TestConnection()).Returns((List<string>?)null);

            MongoHelper.ClearLogs();

            Assert.Throws<InvalidOperationException>(() => MongoHelper.MongoHelperConnector(
                mockHelper.Object, "test-db", "user", "pass", "cluster", "region"));
            Assert.True(MongoHelper.GetLogs().Count > 0, "Error should be logged when the connection test fails");
        }

        [Fact]
        public void MongoHelperConnector_LogsAndThrows_WhenConnectionTestThrows()
        {
            Mock<IMongoHelper> mockHelper = new Mock<IMongoHelper>();
            Mock<IMongoDatabase> mockDatabase = new Mock<IMongoDatabase>();
            mockHelper.Setup(x => x.CreateMongoDbInstance(It.IsAny<string>(), It.IsAny<string>()))
                .Returns(mockDatabase.Object);
            mockHelper.SetupProperty(x => x.Database);
            mockHelper.SetupProperty(x => x.DbName);
            Exception cause = new Exception("Connection failed");
            mockHelper.Setup(x => x.TestConnection()).Throws(cause);

            MongoHelper.ClearLogs();

            InvalidOperationException thrown = Assert.Throws<InvalidOperationException>(() => MongoHelper.MongoHelperConnector(
                mockHelper.Object, "test-db", "user", "pass", "cluster", "region"));

            Assert.Same(cause, thrown.InnerException);
            IList<LogMessage> logs = MongoHelper.GetLogs();
            Assert.True(logs.Count > 0, "Error should be logged when connection fails");
        }

        [Fact]
        public void MongoHelperConnector_SetsUpMongoHelper_WhenConnectionTestSucceeds()
        {
            Mock<IMongoHelper> mockHelper = new Mock<IMongoHelper>();
            Mock<IMongoDatabase> mockDatabase = new Mock<IMongoDatabase>();
            mockHelper.Setup(x => x.CreateMongoDbInstance(It.IsAny<string>(), It.IsAny<string>()))
                .Returns(mockDatabase.Object);
            mockHelper.SetupProperty(x => x.Database);
            mockHelper.SetupProperty(x => x.DbName);
            mockHelper.Setup(x => x.TestConnection()).Returns(new List<string> { "users" });

            IMongoHelper result = MongoHelper.MongoHelperConnector(
                mockHelper.Object, "test-db", "user", "pass", "cluster", "region");

            Assert.Same(mockDatabase.Object, result.Database);
            Assert.Equal("test-db", result.DbName);
        }

        [Fact]
        public void ParameterizedConstructor_InitializesDatabase()
        {
            // Arrange - This test requires a real MongoDB instance, so we'll skip actual validation
            string dbName = "test-db";
            string connectionString = "mongodb://localhost:27017";

            // Act
            MongoHelper mongoHelper = new MongoHelper(dbName, connectionString);

            // Assert
            Assert.NotNull(mongoHelper);
            Assert.NotNull(mongoHelper.Database);
        }

        [Fact]
        public void TestConnection_ReturnsNull_WhenDatabaseNotSet()
        {
            // Arrange
            MongoHelper mongoHelper = new MongoHelper();
            // database is null

            // Act & Assert - Should return null and log error
            MongoHelper.ClearLogs();
            List<string>? result = mongoHelper.TestConnection();

            // Assert
            Assert.Null(result);
        }

        [Fact]
        public void TestConnection_WithLocalhost_ShouldNotThrowException()
        {
            // Arrange
            MongoHelper mongoHelper = new MongoHelper("test-db", "mongodb://localhost:27017");

            // Act - Verify no unhandled exception is thrown
            // The method handles its own exceptions internally and returns null on failure
            Exception ex = Record.Exception(() => mongoHelper.TestConnection());

            // Assert - Method should not throw (it handles exceptions internally)
            Assert.Null(ex);
        }
        private class MongoTestDocument
        {
            public int Age { get; set; }
            public string? Name { get; set; }
            public string? _id { get; set; }
        }
    }


}
