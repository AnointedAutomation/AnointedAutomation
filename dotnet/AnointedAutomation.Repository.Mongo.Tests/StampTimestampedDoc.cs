// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

// Edited by Takeria Thompson
// Copyright 2026 Anointed Automation Corporation. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me
// Unit tests for the stamping repositories: every write sets the timestamps, and the historied repository records
// a capped UpdateStamp. Uses a Moq substitute for IMongoHelper and a fixed clock, no database.

using MongoDB.Bson;
using MongoDB.Bson.Serialization;
using MongoDB.Driver;
using Moq;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Linq.Expressions;
using System.Threading.Tasks;
using Xunit;


namespace AnointedAutomation.Repository.Mongo.Tests
{
    public class StampTimestampedDoc : TimestampedMongoDocument
    {
        public string? Name { get; set; }
    }
}
