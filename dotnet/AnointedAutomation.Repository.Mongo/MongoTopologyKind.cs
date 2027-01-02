// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

// Edited by Takeria Thompson
using MongoDB.Driver;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using DriverWriteConcern = MongoDB.Driver.WriteConcern;

namespace AnointedAutomation.Repository.Mongo
{

    /// <summary>The server topology detected by the <c>hello</c> command.</summary>
    public enum MongoTopologyKind
    {
        /// <summary>Not detected yet.</summary>
        Unknown = 0,
        /// <summary>A single mongod with no replica set name. No transactions, no majority guarantee.</summary>
        Standalone = 1,
        /// <summary>A replica set member (the reply carries <c>setName</c>).</summary>
        ReplicaSet = 2,
        /// <summary>A mongos router (the reply carries <c>msg: "isdbgrid"</c>).</summary>
        Sharded = 3
    }
}
