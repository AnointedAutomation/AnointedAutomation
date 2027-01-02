// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

// Edited by Takeria Thompson
// Copyright 2026 Anointed Automation Corporation. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me
// Unit tests for the MongoRepository base class: constructor validation and verification that every
// method delegates to IMongoHelper with the repository's collection name (Moq substitute, no database).

using MongoDB.Driver;
using Moq;
using System;
using System.Collections.Generic;
using System.Linq.Expressions;
using System.Threading.Tasks;
using Xunit;


namespace AnointedAutomation.Repository.Mongo.Tests
{
    /// <summary>Concrete subclass so the abstract base can be instantiated in tests.</summary>
    public class TestDocRepository : MongoRepository<TestDoc>
    {
        public TestDocRepository(IMongoHelper mongo, string collectionName)
            : base(mongo, collectionName)
        {
        }
    }
}
