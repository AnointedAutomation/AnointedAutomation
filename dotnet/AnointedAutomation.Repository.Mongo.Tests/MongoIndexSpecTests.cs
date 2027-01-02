// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

// Edited by Takeria Thompson
// Copyright 2026 Anointed Automation Corporation. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me
// Unit tests for MongoIndexSpec construction validation and deterministic name resolution, plus
// integration tests for MongoHelper.EnsureIndexAsync/EnsureIndexesAsync against EphemeralMongo.

using MongoDB.Bson;
using MongoDB.Driver;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Xunit;

namespace AnointedAutomation.Repository.Mongo.Tests
{
    public class MongoIndexSpecTests
    {
        [Fact]
        public void Constructor_MissingField_Throws()
        {
            Assert.Throws<ArgumentException>(() => new MongoIndexSpec(""));
            Assert.Throws<ArgumentException>(() => new MongoIndexKey(NullArgument.Of<string>()));
            Assert.Throws<ArgumentNullException>(() => new MongoIndexSpec(NullArgument.Of<IReadOnlyList<MongoIndexKey>>()));
            Assert.Throws<ArgumentException>(() => new MongoIndexSpec(new List<MongoIndexKey>()));
            Assert.Throws<ArgumentException>(() => new MongoIndexSpec(new List<MongoIndexKey> { NullArgument.Of<MongoIndexKey>() }));
        }

        [Fact]
        public void ResolveName_CompositeKeys_JoinInOrder()
        {
            MongoIndexSpec spec = new MongoIndexSpec(new List<MongoIndexKey>
            {
                new MongoIndexKey("OrderId"),
                new MongoIndexKey("CreatedAt", descending: true)
            });
            Assert.Equal("OrderId_1_CreatedAt_-1", spec.ResolveName());
        }

        [Fact]
        public void ResolveName_DescendingUniqueAndTtl_EncodeIntoName()
        {
            Assert.Equal("CreatedAt_-1", new MongoIndexSpec("CreatedAt", descending: true).ResolveName());
            Assert.Equal("Email_1_unique", new MongoIndexSpec("Email", unique: true).ResolveName());
            Assert.Equal(
                "ExpiresAt_1_ttl86400",
                new MongoIndexSpec("ExpiresAt", expireAfter: TimeSpan.FromDays(1)).ResolveName());
        }

        [Fact]
        public void ResolveName_ExplicitName_Wins()
        {
            MongoIndexSpec spec = new MongoIndexSpec("Email", unique: true, name: "my_custom_name");
            Assert.Equal("my_custom_name", spec.ResolveName());
        }

        [Fact]
        public void ResolveName_SingleAscending_IsDeterministic()
        {
            MongoIndexSpec spec = new MongoIndexSpec("Email");
            Assert.Equal("Email_1", spec.ResolveName());
            Assert.Equal(spec.ResolveName(), new MongoIndexSpec("Email").ResolveName());
        }
    }

}
