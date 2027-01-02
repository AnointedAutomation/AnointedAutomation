// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

// Edited by Takeria Thompson
// Copyright 2026 Anointed Automation Corporation. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me
// Integration tests for the standard query methods on MongoHelper, run against a real in-process MongoDB
// (EphemeralMongo). One mongod is started for the whole class; each test uses a unique collection so the
// tests stay isolated without tearing the server down between them.

using EphemeralMongo;
using MongoDB.Bson;
using MongoDB.Bson.Serialization.Attributes;
using MongoDB.Driver;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Xunit;


namespace AnointedAutomation.Repository.Mongo.Tests
{
    /// <summary>Projection shape used by GetProjectedAsync tests.</summary>
    public class NameOnly
    {
        public string? Name { get; set; }
    }
}
