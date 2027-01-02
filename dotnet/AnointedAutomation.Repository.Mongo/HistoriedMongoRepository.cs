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
    /// Repository for documents that keep a capped change history. Every write also appends an
    /// <see cref="UpdateStamp"/> to <see cref="HistoriedMongoDocument.UpdateHistory"/>, keeping only the newest
    /// <see cref="UpdateHistoryLimit"/> entries. Use the overloads that take <c>by</c> and <c>fields</c> to record
    /// who changed what; the plain overloads record <see cref="CreatedMongoRepository{TDoc}.SystemActor"/>.
    /// </summary>
    /// <typeparam name="TDoc">The document type this repository manages.</typeparam>
    public abstract class HistoriedMongoRepository<TDoc> : TimestampedMongoRepository<TDoc>
        where TDoc : HistoriedMongoDocument
    {
        /// <summary>
        /// Initializes the repository with the helper and collection it operates on.
        /// </summary>
        /// <param name="mongo">The Mongo helper to delegate all operations to.</param>
        /// <param name="collectionName">The name of the collection this repository manages.</param>
        protected HistoriedMongoRepository(IMongoHelper mongo, string collectionName)
            : base(mongo, collectionName)
        {
        }

        /// <summary>
        /// How many history entries a document keeps. Older entries are dropped. Default 50.
        /// </summary>
        protected virtual int UpdateHistoryLimit => 50;

        /// <summary>
        /// Replaces the document, stamping UpdatedAt and recording who changed which fields.
        /// </summary>
        /// <param name="id">The document's <c>_id</c> value.</param>
        /// <param name="document">The new document.</param>
        /// <param name="by">Who made the change.</param>
        /// <param name="fields">The property names that changed.</param>
        /// <returns>The result of the replace operation.</returns>
        /// <exception cref="ArgumentNullException">Thrown when <paramref name="document"/> is null.</exception>
        public Task<ReplaceOneResult> ReplaceByIdAsync(string id, TDoc document, string? by, params string[]? fields)
        {
            if (document == null)
            {
                throw new ArgumentNullException(nameof(document));
            }
            StampForReplace(document, UtcNow, by, fields);
            return Mongo.ReplaceByIdAsync(CollectionName, id, document);
        }

        /// <summary>
        /// Applies the update, stamping UpdatedAt and recording who changed which fields.
        /// </summary>
        /// <param name="id">The document's <c>_id</c> value.</param>
        /// <param name="update">The caller's update definition.</param>
        /// <param name="by">Who made the change: a user id, "system", or a job name.</param>
        /// <param name="fields">The property names that changed.</param>
        /// <returns>The result of the update operation.</returns>
        public Task<UpdateResult> UpdateByIdAsync(string id, UpdateDefinition<TDoc> update, string? by, params string[]? fields)
        {
            return Mongo.UpdateByIdAsync(CollectionName, id, StampUpdate(update, UtcNow, by, fields));
        }

        /// <summary>
        /// Upserts, stamping UpdatedAt (and CreatedAt on insert) and recording who changed which fields.
        /// </summary>
        /// <param name="filter">The match predicate.</param>
        /// <param name="update">The caller's update definition.</param>
        /// <param name="by">Who made the change.</param>
        /// <param name="fields">The property names that changed.</param>
        /// <returns>The result of the upsert operation.</returns>
        public Task<UpdateResult> UpsertAsync(
            Expression<Func<TDoc, bool>> filter, UpdateDefinition<TDoc> update, string? by, params string[]? fields)
        {
            return Mongo.UpsertAsync(CollectionName, Builders<TDoc>.Filter.Where(filter), StampUpsert(update, UtcNow, by, fields));
        }

        /// <inheritdoc />
        protected override void StampForReplace(TDoc document, DateTime now, string? by, IReadOnlyList<string>? fields)
        {
            base.StampForReplace(document, now, by, fields);
            // A document with null history has never been stamped (it is new, or it was stored before history
            // existed). The first stamp starts its history; null is that stated absence, not a lost list.
            List<UpdateStamp> history;
            if (document.UpdateHistory == null)
            {
                history = new List<UpdateStamp>();
            }
            else
            {
                history = document.UpdateHistory;
            }
            history.Add(NewStamp(now, by, fields));
            if (history.Count > UpdateHistoryLimit)
            {
                history.RemoveRange(0, history.Count - UpdateHistoryLimit);
            }
            document.UpdateHistory = history;
        }

        /// <inheritdoc />
        protected override UpdateDefinition<TDoc> StampUpdate(
            UpdateDefinition<TDoc> update, DateTime now, string? by, IReadOnlyList<string>? fields)
        {
            UpdateStamp stamp = NewStamp(now, by, fields);
            return Builders<TDoc>.Update.Combine(
                base.StampUpdate(update, now, by, fields),
                Builders<TDoc>.Update.PushEach(d => d.UpdateHistory, new[] { stamp }, slice: -UpdateHistoryLimit));
        }

        private static UpdateStamp NewStamp(DateTime now, string? by, IReadOnlyList<string>? fields)
        {
            // No field list is a legitimate call: the update itself names the change, so the stamp records no field
            // names. Empty is what that means for a List<string>, not an invented field.
            List<string> stampFields;
            if (fields == null)
            {
                stampFields = new List<string>();
            }
            else
            {
                stampFields = fields.ToList();
            }

            return new UpdateStamp
            {
                At = now,
                By = string.IsNullOrWhiteSpace(by) ? SystemActor : by,
                Fields = stampFields,
            };
        }
    }
}
