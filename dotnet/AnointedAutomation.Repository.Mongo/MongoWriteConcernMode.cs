// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

// Edited by Takeria Thompson
using MongoDB.Driver;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using DriverWriteConcern = MongoDB.Driver.WriteConcern;

namespace AnointedAutomation.Repository.Mongo
{
    /// <summary>The write concern a <see cref="MongoHelper"/> asks for.</summary>
    public enum MongoWriteConcernMode
    {
        /// <summary>Leave the write concern alone: the driver or connection string default applies.</summary>
        Default = 0,
        /// <summary>Acknowledged by the primary only (<c>w: 1</c>).</summary>
        W1 = 1,
        /// <summary>Acknowledged by a majority of replica set members (<c>w: "majority"</c>). Needs a replica set or sharded cluster.</summary>
        Majority = 2
    }
}
