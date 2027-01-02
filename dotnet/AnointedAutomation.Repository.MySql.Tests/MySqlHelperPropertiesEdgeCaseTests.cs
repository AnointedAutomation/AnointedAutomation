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
    /// Tests for MySqlHelper properties edge cases.
    /// </summary>
    [Collection("MySqlHelperLogs")]
    public class MySqlHelperPropertiesEdgeCaseTests
    {

        [Fact]
        public void ConnectionString_CanBeSetToEmptyString()
        {
            // Arrange
            MySqlHelper helper = new MySqlHelper();

            // Act
            helper.ConnectionString = "";

            // Assert
            Assert.Equal("", helper.ConnectionString);
        }

        [Fact]
        public void ConnectionString_CanBeSetToNull()
        {
            // Arrange
            MySqlHelper helper = new MySqlHelper();
            helper.ConnectionString = "Server=localhost;";

            // Act
            helper.ConnectionString = null;

            // Assert
            Assert.Null(helper.ConnectionString);
        }

        [Fact]
        public void Database_RejectsNull_AndKeepsThePreviousValue()
        {
            // Arrange
            MySqlHelper helper = new MySqlHelper();
            Mock<DbContext> mockContext = new Mock<DbContext>();
            helper.Database = mockContext.Object;

            // Act
            Assert.Throws<ArgumentNullException>(() => helper.Database = NullArgument.Of<DbContext>());

            // Assert
            Assert.Same(mockContext.Object, helper.Database);
        }

        [Fact]
        public void DbName_CanBeSetToEmptyString()
        {
            // Arrange
            MySqlHelper helper = new MySqlHelper();

            // Act
            helper.DbName = "";

            // Assert
            Assert.Equal("", helper.DbName);
        }
        [Fact]
        public void DbName_CanBeSetToNull()
        {
            // Arrange
            MySqlHelper helper = new MySqlHelper();
            helper.DbName = "test";

            // Act
            helper.DbName = null;

            // Assert
            Assert.Null(helper.DbName);
        }

        [Fact]
        public void Properties_CanBeSetMultipleTimes()
        {
            // Arrange
            MySqlHelper helper = new MySqlHelper();
            Mock<DbContext> mockContext1 = new Mock<DbContext>();
            Mock<DbContext> mockContext2 = new Mock<DbContext>();

            // Act - Set multiple times
            helper.Database = mockContext1.Object;
            helper.Database = mockContext2.Object;
            helper.DbName = "db1";
            helper.DbName = "db2";
            helper.ConnectionString = "conn1";
            helper.ConnectionString = "conn2";

            // Assert - Last value should be retained
            Assert.Equal(mockContext2.Object, helper.Database);
            Assert.Equal("db2", helper.DbName);
            Assert.Equal("conn2", helper.ConnectionString);
        }
    }
}
