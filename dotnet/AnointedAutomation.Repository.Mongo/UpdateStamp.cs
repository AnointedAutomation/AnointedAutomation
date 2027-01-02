// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

// Edited by Takeria Thompson
// Copyright 2026 Anointed Automation Corporation. Open source, provided "as is" without warranty (see LICENSE).
// Stewarded by Alexander Fields https://www.alexanderfields.me
//
// Document bases, one level per need:
//   MongoDocument            Id
//   CreatedMongoDocument     + CreatedAt      (append-only records: ledgers, audit rows, webhook events)
//   TimestampedMongoDocument + UpdatedAt      (mutable records, latest change only)
//   HistoriedMongoDocument   + UpdateHistory  (mutable records that keep a capped list of changes)
// Every DateTime is UTC. Property names are PascalCase with no [BsonElement] overrides, so element names come
// from the naming convention (HybridElementNameConvention: createdAt, updatedAt, UpdateHistory).
// The matching repositories (CreatedMongoRepository, TimestampedMongoRepository, HistoriedMongoRepository)
// stamp these fields so callers never set them by hand.

using System;
using System.Collections.Generic;
using MongoDB.Bson;
using MongoDB.Bson.Serialization.Attributes;

namespace AnointedAutomation.Repository.Mongo
{

    /// <summary>
    /// One recorded change on a <see cref="HistoriedMongoDocument"/>.
    /// </summary>
    [BsonIgnoreExtraElements]
    public sealed class UpdateStamp
    {
        /// <summary>
        /// When the change happened (UTC).
        /// </summary>
        public DateTime At { get; set; }

        /// <summary>
        /// Who made the change: a user id, "system", or a job name.
        /// </summary>
        public string By { get; set; } = string.Empty;

        /// <summary>
        /// The C# property names that changed.
        /// </summary>
        public List<string> Fields { get; set; } = new List<string>();
    }
}
