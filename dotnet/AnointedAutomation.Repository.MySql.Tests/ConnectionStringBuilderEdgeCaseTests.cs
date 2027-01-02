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
    /// Additional edge case tests for ConnectionStringBuilder.
    /// </summary>
    [Collection("MySqlHelperLogs")]
    public class ConnectionStringBuilderEdgeCaseTests
    {

        [Fact]
        public void ConnectionStringBuilder_WithDefaultPort_UsesPort3306()
        {
            // Arrange
            string server = "localhost";
            string database = "testdb";
            string username = "root";
            string password = "pass";

            // Act - Use default port (don't specify port parameter)
            string result = MySqlHelper.ConnectionStringBuilder(server, database, username, password);

            // Assert
            Assert.Contains("Port=3306", result);
        }

        [Fact]
        public void ConnectionStringBuilder_WithEmptyDatabase_ReturnsStringWithEmptyDatabase()
        {
            // Arrange
            string server = "localhost";
            string database = "";
            string username = "root";
            string password = "pass";

            // Act
            string result = MySqlHelper.ConnectionStringBuilder(server, database, username, password);

            // Assert
            Assert.Contains("Database=;", result);
        }

        [Fact]
        public void ConnectionStringBuilder_WithEmptyPassword_ReturnsStringWithEmptyPassword()
        {
            // Arrange
            string server = "localhost";
            string database = "testdb";
            string username = "root";
            string password = "";

            // Act
            string result = MySqlHelper.ConnectionStringBuilder(server, database, username, password);

            // Assert
            Assert.Contains("Password=;", result);
        }
        [Fact]
        public void ConnectionStringBuilder_WithEmptyServer_ReturnsStringWithEmptyServer()
        {
            // Arrange
            string server = "";
            string database = "testdb";
            string username = "root";
            string password = "pass";

            // Act
            string result = MySqlHelper.ConnectionStringBuilder(server, database, username, password);

            // Assert
            Assert.Contains("Server=;", result);
            Assert.Contains("Database=testdb", result);
        }

        [Fact]
        public void ConnectionStringBuilder_WithEmptyUsername_ReturnsStringWithEmptyUser()
        {
            // Arrange
            string server = "localhost";
            string database = "testdb";
            string username = "";
            string password = "pass";

            // Act
            string result = MySqlHelper.ConnectionStringBuilder(server, database, username, password);

            // Assert
            Assert.Contains("User=;", result);
        }

        [Fact]
        public void ConnectionStringBuilder_WithMaxIntPort_IncludesMaxPort()
        {
            // Arrange
            string server = "localhost";
            string database = "testdb";
            string username = "root";
            string password = "pass";
            int port = int.MaxValue;

            // Act
            string result = MySqlHelper.ConnectionStringBuilder(server, database, username, password, port);

            // Assert
            Assert.Contains($"Port={int.MaxValue}", result);
        }

        [Fact]
        public void ConnectionStringBuilder_WithNegativePort_IncludesNegativePort()
        {
            // Arrange
            string server = "localhost";
            string database = "testdb";
            string username = "root";
            string password = "pass";
            int port = -1;

            // Act
            string result = MySqlHelper.ConnectionStringBuilder(server, database, username, password, port);

            // Assert
            Assert.Contains("Port=-1", result);
        }

        [Fact]
        public void ConnectionStringBuilder_WithSpecialCharactersInPassword_IncludesSpecialCharacters()
        {
            // Arrange
            string server = "localhost";
            string database = "testdb";
            string username = "root";
            string password = "p@ss!word#123$%^&*";

            // Act
            string result = MySqlHelper.ConnectionStringBuilder(server, database, username, password);

            // Assert
            Assert.Contains("Password=p@ss!word#123$%^&*", result);
        }

        [Fact]
        public void ConnectionStringBuilder_WithUnicodeCharacters_IncludesUnicodeCharacters()
        {
            // Arrange
            string server = "localhost";
            string database = "testdb";
            string username = "root";
            string password = "pass\u4e2d\u6587\u03b1\u03b2\u03b3";

            // Act
            string result = MySqlHelper.ConnectionStringBuilder(server, database, username, password);

            // Assert
            Assert.Contains("Password=pass\u4e2d\u6587\u03b1\u03b2\u03b3", result);
        }

        [Fact]
        public void ConnectionStringBuilder_WithVeryLongStrings_HandlesProperly()
        {
            // Arrange
            string server = new string('a', 1000);
            string database = new string('b', 1000);
            string username = new string('c', 1000);
            string password = new string('d', 1000);

            // Act
            string result = MySqlHelper.ConnectionStringBuilder(server, database, username, password);

            // Assert
            Assert.Contains($"Server={server}", result);
            Assert.Contains($"Database={database}", result);
            Assert.Contains($"User={username}", result);
            Assert.Contains($"Password={password}", result);
        }

        [Fact]
        public void ConnectionStringBuilder_WithWhitespaceValues_IncludesWhitespace()
        {
            // Arrange
            string server = "  localhost  ";
            string database = "  testdb  ";
            string username = "  root  ";
            string password = "  pass  ";

            // Act
            string result = MySqlHelper.ConnectionStringBuilder(server, database, username, password);

            // Assert
            Assert.Contains("Server=  localhost  ", result);
            Assert.Contains("Database=  testdb  ", result);
            Assert.Contains("User=  root  ", result);
            Assert.Contains("Password=  pass  ", result);
        }

        [Fact]
        public void ConnectionStringBuilder_WithZeroPort_IncludesZeroPort()
        {
            // Arrange
            string server = "localhost";
            string database = "testdb";
            string username = "root";
            string password = "pass";
            int port = 0;

            // Act
            string result = MySqlHelper.ConnectionStringBuilder(server, database, username, password, port);

            // Assert
            Assert.Contains("Port=0", result);
        }
    }
}
