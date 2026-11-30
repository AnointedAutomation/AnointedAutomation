// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me on 2026-11-30 00:00:00 Jesus is King ✝️
// Unit tests for the arguments that the nullable-enabled API rejects up front.

using AnointedAutomation.Repository.Mongo;
using MongoDB.Driver;
using Moq;
using System;
using Xunit;

namespace AnointedAutomation.Repository.Mongo.Tests
{
    public class NullRejectionTests
    {
        [Fact]
        public void MongoHelperConnector_NullHelper_Throws()
        {
            ArgumentNullException error = Assert.Throws<ArgumentNullException>(() =>
                MongoHelper.MongoHelperConnector(NullArgument.Of<IMongoHelper>(), "db", "user", "pass", "cluster", "region"));

            Assert.Equal("mongoHelper", error.ParamName);
        }

        [Fact]
        public void Database_NotSet_ThrowsInvalidOperation_AndAfterSetReturnsIt()
        {
            MongoHelper helper = new MongoHelper();
            Assert.Throws<InvalidOperationException>(() => helper.database);
            Mock<IMongoDatabase> database = new Mock<IMongoDatabase>();

            helper.database = database.Object;

            Assert.Same(database.Object, helper.database);
        }
    }
}
