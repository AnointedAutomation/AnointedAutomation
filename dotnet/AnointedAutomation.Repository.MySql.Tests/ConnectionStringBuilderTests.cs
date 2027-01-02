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
    /// Unit tests for the ConnectionStringBuilder.
    /// </summary>
    [Collection("MySqlHelperLogs")]
    public class ConnectionStringBuilderTests
    {
        [Fact]
        public void ConnectionStringBuilder_ShouldBuildCorrectString()
        {
            // Act
            string result = MySqlHelper.ConnectionStringBuilder(
                server: "localhost",
                database: "testdb",
                username: "root",
                password: "password123",
                port: 3306
            );

            // Assert
            Assert.Contains("Server=localhost", result);
            Assert.Contains("Port=3306", result);
            Assert.Contains("Database=testdb", result);
            Assert.Contains("User=root", result);
            Assert.Contains("Password=password123", result);
        }

        [Fact]
        public void ConnectionStringBuilder_WithCustomPort_ShouldIncludePort()
        {
            // Act
            string result = MySqlHelper.ConnectionStringBuilder(
                server: "db.example.com",
                database: "mydb",
                username: "admin",
                password: "secret",
                port: 3307
            );

            // Assert
            Assert.Contains("Port=3307", result);
        }
    }
}
