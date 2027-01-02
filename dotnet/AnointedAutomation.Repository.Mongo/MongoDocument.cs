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
    /// Base class for MongoDB documents with common BSON attributes.
    /// </summary>
    [BsonIgnoreExtraElements]
    public abstract class MongoDocument
    {
        /// <summary>
        /// MongoDB ObjectId as string. An empty id is left out of the document, so Mongo generates one on insert
        /// instead of rejecting "" as an invalid ObjectId.
        /// </summary>
        [BsonId]
        [BsonRepresentation(BsonType.ObjectId)]
        [BsonDefaultValue("")]
        [BsonIgnoreIfDefault]
        public string Id { get; set; } = string.Empty;
    }
}
