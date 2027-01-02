// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

// Edited by Takeria Thompson
using MongoDB.Driver;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using DriverWriteConcern = MongoDB.Driver.WriteConcern;

namespace AnointedAutomation.Repository.Mongo
{

    /// <summary>How <see cref="MongoHelper.RunInTransactionAsync(System.Func{IClientSessionHandle, System.Threading.Tasks.Task}, System.Threading.CancellationToken)"/> uses transactions.</summary>
    public enum MongoTransactionMode
    {
        /// <summary>Never start a session or transaction; the callback runs with a null session.</summary>
        Off = 0,
        /// <summary>Use a transaction only when a replica set or sharded cluster is detected; on a standalone run without one.</summary>
        Auto = 1,
        /// <summary>Always use a transaction; a standalone server makes validation throw.</summary>
        Required = 2
    }
}
