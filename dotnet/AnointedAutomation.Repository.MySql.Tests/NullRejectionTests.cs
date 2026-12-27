// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

// Coded by Takeria Thompson
// Unit tests for the arguments that the nullable-enabled API rejects up front.

using AnointedAutomation.Repository.MySql;
using Microsoft.EntityFrameworkCore;
using System;
using Xunit;

namespace AnointedAutomation.Repository.MySql.Tests
{
    [Collection("MySqlHelperLogs")]
    public class NullRejectionTests
    {

        [Fact]
        public void Database_NotSet_ThrowsInvalidOperation()
        {
            MySqlHelper helper = new MySqlHelper();

            Assert.Throws<InvalidOperationException>(() => helper.Database);
        }
        [Fact]
        public void GenericRepository_NullContext_Throws()
        {
            ArgumentNullException error = Assert.Throws<ArgumentNullException>(() =>
                new GenericRepository<TestEntity>(NullArgument.Of<DbContext>()));

            Assert.Equal("context", error.ParamName);
        }

        [Fact]
        public void MySqlHelperConnector_NullHelper_Throws()
        {
            ArgumentNullException error = Assert.Throws<ArgumentNullException>(() =>
                MySqlHelper.MySqlHelperConnector(NullArgument.Of<IMySqlHelper>(), "Server=s;Database=d;"));

            Assert.Equal("mySqlHelper", error.ParamName);
        }

        [Fact]
        public void MySqlHelper_NullConnectionString_Throws()
        {
            ArgumentNullException error = Assert.Throws<ArgumentNullException>(() =>
                new MySqlHelper(NullArgument.Of<string>()));

            Assert.Equal("connectionString", error.ParamName);
        }
    }
}
