// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

// Edited by Takeria Thompson
// Copyright 2026 Anointed Automation Corporation. Open source, provided "as is" without warranty (see LICENSE).
// Stewarded by Alexander Fields https://www.alexanderfields.me
//
// Repositories that stamp the timestamp document bases, so no caller ever sets CreatedAt / UpdatedAt /
// UpdateHistory by hand. Each level overrides the base write methods, so a plain CreateAsync or
// UpdateByIdAsync is always stamped:
//   CreatedMongoRepository     CreateAsync sets CreatedAt
//   TimestampedMongoRepository also sets UpdatedAt on create, update, upsert and replace
//   HistoriedMongoRepository   also records an UpdateStamp (capped) on every change
// Callers should skip the write entirely when nothing changed; a write always counts as a change.

using MongoDB.Driver;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Linq.Expressions;
using System.Threading.Tasks;

namespace AnointedAutomation.Repository.Mongo
{
    /// <summary>
    /// Repository for append-only documents. <see cref="CreateAsync"/> stamps
    /// <see cref="CreatedMongoDocument.CreatedAt"/> with the current UTC time.
    /// </summary>
    /// <typeparam name="TDoc">The document type this repository manages.</typeparam>
    public abstract class CreatedMongoRepository<TDoc> : MongoRepository<TDoc>
        where TDoc : CreatedMongoDocument
    {
        /// <summary>
        /// The actor recorded when a caller does not name one.
        /// </summary>
        public const string SystemActor = "system";

        /// <summary>
        /// Initializes the repository with the helper and collection it operates on.
        /// </summary>
        /// <param name="mongo">The Mongo helper to delegate all operations to.</param>
        /// <param name="collectionName">The name of the collection this repository manages.</param>
        protected CreatedMongoRepository(IMongoHelper mongo, string collectionName)
            : base(mongo, collectionName)
        {
        }

        /// <summary>
        /// The current UTC time used for every stamp. Override in tests for a fixed clock.
        /// </summary>
        protected virtual DateTime UtcNow => DateTime.UtcNow;

        /// <summary>
        /// Stamps the document's timestamps, then inserts it.
        /// </summary>
        /// <param name="document">The document to insert.</param>
        /// <returns>A task that completes when the insert is done.</returns>
        /// <exception cref="ArgumentNullException">Thrown when <paramref name="document"/> is null.</exception>
        public override Task CreateAsync(TDoc document)
        {
            if (document == null)
            {
                throw new ArgumentNullException(nameof(document));
            }
            StampForCreate(document, UtcNow);
            return base.CreateAsync(document);
        }

        /// <summary>
        /// Sets the timestamps a new document carries.
        /// </summary>
        /// <param name="document">The document being inserted.</param>
        /// <param name="now">The current UTC time.</param>
        protected virtual void StampForCreate(TDoc document, DateTime now)
        {
            document.CreatedAt = now;
        }
    }
}
