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
    /// Base class for mutable documents that keep a capped history of their changes. The newest entry always
    /// matches <see cref="TimestampedMongoDocument.UpdatedAt"/>. For a complete, permanent audit trail use a
    /// separate append-only collection; this list is capped to keep the document small.
    /// </summary>
    [BsonIgnoreExtraElements]
    public abstract class HistoriedMongoDocument : TimestampedMongoDocument
    {
        /// <summary>
        /// The most recent changes, oldest first, capped by the repository.
        /// </summary>
        public List<UpdateStamp> UpdateHistory { get; set; } = new List<UpdateStamp>();
    }
}
