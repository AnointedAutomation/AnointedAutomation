// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

// Edited by Takeria Thompson
using Xunit;

namespace AnointedAutomation.Repository.Mongo.Tests
{
    /// <summary>
    /// Tests for the MongoHelperFactory class.
    /// </summary>
    public class MongoHelperFactoryTests
    {
        [Fact]
        public void Create_ReturnsNewMongoHelper_WhenNotCached()
        {
            // Arrange
            MongoHelperFactory factory = new MongoHelperFactory();
            string dbName = "test-db";
            string connectionString = "mongodb://localhost:27017";

            // Act
            IMongoHelper result = factory.Create(dbName, connectionString);

            // Assert
            Assert.NotNull(result);
            Assert.NotNull(result.Database);
            Assert.Equal(dbName, result.DbName);
        }

        [Fact]
        public void Create_ReturnsCachedMongoHelper_WhenCalledTwice()
        {
            // Arrange
            MongoHelperFactory factory = new MongoHelperFactory();
            string dbName = "test-db";
            string connectionString = "mongodb://localhost:27017";

            // Act
            IMongoHelper first = factory.Create(dbName, connectionString);
            IMongoHelper second = factory.Create(dbName, connectionString);

            // Assert
            Assert.Same(first, second);
        }

        [Fact]
        public void Create_ReturnsDifferentMongoHelpers_ForDifferentDatabases()
        {
            // Arrange
            MongoHelperFactory factory = new MongoHelperFactory();
            string dbName1 = "test-db-1";
            string dbName2 = "test-db-2";
            string connectionString = "mongodb://localhost:27017";

            // Act
            IMongoHelper first = factory.Create(dbName1, connectionString);
            IMongoHelper second = factory.Create(dbName2, connectionString);

            // Assert
            Assert.NotSame(first, second);
            Assert.Equal(dbName1, first.DbName);
            Assert.Equal(dbName2, second.DbName);
        }

        [Fact]
        public void Create_ReturnsDifferentMongoHelpers_ForDifferentConnectionStrings()
        {
            // Arrange
            MongoHelperFactory factory = new MongoHelperFactory();
            string dbName = "test-db";
            string connectionString1 = "mongodb://localhost:27017";
            string connectionString2 = "mongodb://localhost:27018";

            // Act
            IMongoHelper first = factory.Create(dbName, connectionString1);
            IMongoHelper second = factory.Create(dbName, connectionString2);

            // Assert
            Assert.NotSame(first, second);
        }

        [Fact]
        public void Create_SetsDbNameCorrectly()
        {
            // Arrange
            MongoHelperFactory factory = new MongoHelperFactory();
            string expectedDbName = "my-database";
            string connectionString = "mongodb://localhost:27017";

            // Act
            IMongoHelper result = factory.Create(expectedDbName, connectionString);

            // Assert
            Assert.Equal(expectedDbName, result.DbName);
        }

        [Fact]
        public void Create_SetsDatabaseInstanceCorrectly()
        {
            // Arrange
            MongoHelperFactory factory = new MongoHelperFactory();
            string dbName = "test-db";
            string connectionString = "mongodb://localhost:27017";

            // Act
            IMongoHelper result = factory.Create(dbName, connectionString);

            // Assert
            Assert.NotNull(result.Database);
        }

        [Fact]
        public void IMongoHelperFactory_Interface_IsImplemented()
        {
            // Arrange
            MongoHelperFactory factory = new MongoHelperFactory();

            // Assert
            Assert.IsAssignableFrom<IMongoHelperFactory>(factory);
        }
    }
}
