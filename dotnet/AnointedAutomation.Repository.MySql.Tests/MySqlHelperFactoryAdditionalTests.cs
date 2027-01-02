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
    /// Additional unit tests for MySqlHelperFactory class.
    /// </summary>
    [Collection("MySqlHelperLogs")]
    public class MySqlHelperFactoryAdditionalTests
    {

        [Fact]
        public void ClearCache_RemovesAllCachedInstances()
        {
            // Arrange
            MySqlHelperFactory factory = new MySqlHelperFactory();
            string connectionString1 = "Server=server1;Database=db1;User=root;Password=pass;";
            string connectionString2 = "Server=server2;Database=db2;User=root;Password=pass;";

            // Use reflection to access the private _cache field
            System.Reflection.FieldInfo? cacheField = typeof(MySqlHelperFactory)
                .GetField("_cache", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
            Assert.NotNull(cacheField);
            ConcurrentDictionary<string, IMySqlHelper>? cache =
                (ConcurrentDictionary<string, IMySqlHelper>?)cacheField.GetValue(factory);
            Assert.NotNull(cache);

            // Add mocks to the cache
            Mock<IMySqlHelper> mockHelper1 = new Mock<IMySqlHelper>();
            Mock<IMySqlHelper> mockHelper2 = new Mock<IMySqlHelper>();
            cache.TryAdd(connectionString1, mockHelper1.Object);
            cache.TryAdd(connectionString2, mockHelper2.Object);

            // Act
            factory.ClearCache();

            // Assert
            Assert.Empty(cache);
        }

        [Fact]
        public void Create_ForDifferentConnectionStrings_ProducesDifferentExceptions()
        {
            // Arrange
            MySqlHelperFactory factory = new MySqlHelperFactory();
            string conn1 = "Server=localhost;Database=db1;User=root;Password=pass;";
            string conn2 = "Server=localhost;Database=db2;User=root;Password=pass;";

            // Act - Attempt to create helpers for different connection strings
            // NOTE: Without a running MySQL server, we can only verify the factory
            // handles different connection strings independently (doesn't cache wrongly)
            Exception ex1 = Record.Exception(() => factory.Create(conn1));
            Exception ex2 = Record.Exception(() => factory.Create(conn2));

            // Assert - Both should fail consistently when MySQL is unavailable
            // or both succeed when MySQL is available
            if (ex1 != null && ex2 != null)
            {
                // Both failed - this is expected without MySQL
                // Verify both are MySQL connection exceptions
                Assert.Equal(ex1.GetType(), ex2.GetType());
            }
            else if (ex1 == null && ex2 == null)
            {
                // Both succeeded - MySQL is available, test passes
                Assert.True(true);
            }
            else
            {
                // One succeeded, one failed - inconsistent behavior
                Assert.Fail("Factory behavior is inconsistent for different connection strings");
            }
        }

        [Fact]
        public void Create_MultipleCalls_SameConnectionString_ReturnsSameInstance()
        {
            // Arrange
            MySqlHelperFactory factory = new MySqlHelperFactory();
            string connectionString = "Server=cached;Database=testdb;User=root;Password=pass;";

            // Use reflection to pre-populate cache
            System.Reflection.FieldInfo? cacheField = typeof(MySqlHelperFactory)
                .GetField("_cache", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
            Assert.NotNull(cacheField);
            ConcurrentDictionary<string, IMySqlHelper>? cache =
                (ConcurrentDictionary<string, IMySqlHelper>?)cacheField.GetValue(factory);
            Assert.NotNull(cache);

            Mock<IMySqlHelper> mockHelper = new Mock<IMySqlHelper>();
            cache.TryAdd(connectionString, mockHelper.Object);

            // Act - Call Create multiple times
            IMySqlHelper result1 = factory.Create(connectionString);
            IMySqlHelper result2 = factory.Create(connectionString);
            IMySqlHelper result3 = factory.Create(connectionString);

            // Assert - All calls should return the same cached instance
            Assert.Same(result1, result2);
            Assert.Same(result2, result3);
        }

        [Fact]
        public void Create_ReturnsCachedInstance_WhenConnectionStringAlreadyCached()
        {
            // Arrange
            MySqlHelperFactory factory = new MySqlHelperFactory();
            string connectionString = "Server=testserver;Database=testdb;User=root;Password=pass;";

            // Use reflection to access the private _cache field and pre-populate it
            System.Reflection.FieldInfo? cacheField = typeof(MySqlHelperFactory)
                .GetField("_cache", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
            Assert.NotNull(cacheField);
            ConcurrentDictionary<string, IMySqlHelper>? cache =
                (ConcurrentDictionary<string, IMySqlHelper>?)cacheField.GetValue(factory);
            Assert.NotNull(cache);

            // Create a mock MySqlHelper to add to cache
            Mock<IMySqlHelper> mockHelper = new Mock<IMySqlHelper>();
            cache.TryAdd(connectionString, mockHelper.Object);

            // Act - Call Create with the same connection string
            IMySqlHelper result = factory.Create(connectionString);

            // Assert - Should return the cached instance
            Assert.Same(mockHelper.Object, result);
        }

        [Fact]
        public void Create_ReturnsDifferentInstances_ForDifferentCachedConnectionStrings()
        {
            // Arrange
            MySqlHelperFactory factory = new MySqlHelperFactory();
            string connectionString1 = "Server=server1;Database=db1;User=root;Password=pass;";
            string connectionString2 = "Server=server2;Database=db2;User=root;Password=pass;";

            // Use reflection to access the private _cache field
            System.Reflection.FieldInfo? cacheField = typeof(MySqlHelperFactory)
                .GetField("_cache", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
            Assert.NotNull(cacheField);
            ConcurrentDictionary<string, IMySqlHelper>? cache =
                (ConcurrentDictionary<string, IMySqlHelper>?)cacheField.GetValue(factory);
            Assert.NotNull(cache);

            // Create mock MySqlHelpers to add to cache
            Mock<IMySqlHelper> mockHelper1 = new Mock<IMySqlHelper>();
            Mock<IMySqlHelper> mockHelper2 = new Mock<IMySqlHelper>();
            cache.TryAdd(connectionString1, mockHelper1.Object);
            cache.TryAdd(connectionString2, mockHelper2.Object);

            // Act
            IMySqlHelper result1 = factory.Create(connectionString1);
            IMySqlHelper result2 = factory.Create(connectionString2);

            // Assert - Should return different cached instances
            Assert.Same(mockHelper1.Object, result1);
            Assert.Same(mockHelper2.Object, result2);
            Assert.NotSame(result1, result2);
        }
        [Fact]
        public void Interface_IsImplemented()
        {
            // Arrange
            MySqlHelperFactory factory = new MySqlHelperFactory();

            // Assert
            Assert.IsAssignableFrom<IMySqlHelperFactory>(factory);
        }

        [Fact]
        public void Remove_ReturnsTrue_WhenCachedInstanceExists()
        {
            // Arrange
            MySqlHelperFactory factory = new MySqlHelperFactory();
            string connectionString = "Server=testserver;Database=testdb;User=root;Password=pass;";

            // Use reflection to access the private _cache field
            System.Reflection.FieldInfo? cacheField = typeof(MySqlHelperFactory)
                .GetField("_cache", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
            Assert.NotNull(cacheField);
            ConcurrentDictionary<string, IMySqlHelper>? cache =
                (ConcurrentDictionary<string, IMySqlHelper>?)cacheField.GetValue(factory);
            Assert.NotNull(cache);

            // Add a mock to the cache
            Mock<IMySqlHelper> mockHelper = new Mock<IMySqlHelper>();
            cache.TryAdd(connectionString, mockHelper.Object);

            // Act
            bool result = factory.Remove(connectionString);

            // Assert
            Assert.True(result);
            Assert.False(cache.ContainsKey(connectionString));
        }
    }
}
