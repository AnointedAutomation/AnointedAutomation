// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

// Edited by Takeria Thompson
// Edited by Alexander Fields https://www.alexanderfields.me 2025-07-02 11:48:25
//Stewarded by Alexander Fields

using AnointedAutomation.Objects;
using MongoDB.Driver;
using System;
using System.Collections.Generic;
using System.Linq.Expressions;
using System.Threading;
using System.Threading.Tasks;
using MongoDB.Bson;

namespace AnointedAutomation.Repository.Mongo
{
    /// <summary>
    /// Interface for MongoDB database operations.
    /// Provides methods for CRUD operations, connection management, and database interactions.
    /// Make sure you set the MongoDB Instance before using the implementation.
    /// </summary>
    public interface IMongoHelper
    {
        /// <summary>
        /// Gets or sets the MongoDB database instance.
        /// </summary>
        IMongoDatabase Database { get; set; }

        /// <summary>
        /// Gets or sets the name of the MongoDB database.
        /// </summary>
        public string? DbName { get; set; }

        /// <summary>
        /// Runs an aggregation pipeline on the collection and returns the results.
        /// </summary>
        /// <typeparam name="T">The source document type.</typeparam>
        /// <typeparam name="TResult">The pipeline result type.</typeparam>
        /// <param name="collectionName">The name of the collection.</param>
        /// <param name="pipeline">The aggregation pipeline.</param>
        /// <returns>The pipeline results.</returns>
        Task<List<TResult>> AggregateAsync<T, TResult>(string collectionName, PipelineDefinition<T, TResult> pipeline);

        /// <summary>
        /// Runs an aggregation pipeline with driver options (for example <see cref="AggregateOptions.AllowDiskUse"/>) and
        /// returns the results.
        /// </summary>
        /// <typeparam name="T">The source document type.</typeparam>
        /// <typeparam name="TResult">The pipeline result type.</typeparam>
        /// <param name="collectionName">The name of the collection.</param>
        /// <param name="pipeline">The aggregation pipeline.</param>
        /// <param name="options">The aggregate options; required.</param>
        /// <param name="cancellationToken">Cancels the call.</param>
        /// <returns>The pipeline results.</returns>
        async Task<List<TResult>> AggregateAsync<T, TResult>(string collectionName, PipelineDefinition<T, TResult> pipeline, AggregateOptions options, CancellationToken cancellationToken)
        {
            ArgumentNullException.ThrowIfNull(options);
            IAsyncCursor<TResult> cursor = await Database.GetCollection<T>(collectionName).AggregateAsync(pipeline, options, cancellationToken);
            return await cursor.ToListAsync(cancellationToken);
        }

        /// <summary><see cref="AggregateAsync{T, TResult}(string, PipelineDefinition{T, TResult})"/> observing a token.</summary>
        /// <param name="collectionName">The name of the collection.</param>
        /// <param name="pipeline">The aggregation pipeline.</param>
        /// <param name="cancellationToken">Cancels the call.</param>
        /// <returns>The pipeline results.</returns>
        async Task<List<TResult>> AggregateAsync<T, TResult>(string collectionName, PipelineDefinition<T, TResult> pipeline, CancellationToken cancellationToken)
        {
            IAsyncCursor<TResult> cursor = await Database.GetCollection<T>(collectionName).AggregateAsync(pipeline, cancellationToken: cancellationToken);
            return await cursor.ToListAsync(cancellationToken);
        }

        /// <summary>
        /// Runs many inserts, updates, replaces and deletes as bulk writes, <see cref="MongoHelper.MaxBulkWriteBatch"/> models per
        /// round trip. Unordered by default: a failing model does not stop the rest of its batch or the later batches, and
        /// after every batch ran a <see cref="BulkWriteFailedException"/> lists each failed model (index in the whole list) plus
        /// the counts that WERE applied. Ordered stops at the first failing batch with the same exception. An empty list makes
        /// no call.
        /// </summary>
        /// <param name="collectionName">The name of the collection.</param>
        /// <param name="models">The write models.</param>
        /// <param name="ordered">True to stop at the first failure.</param>
        /// <returns>The summed counts of every batch.</returns>
        Task<BulkWriteSummary> BulkWriteAsync<T>(string collectionName, IEnumerable<WriteModel<T>> models, bool ordered = false);

        /// <summary>
        /// Counts documents matching the filter WITHOUT loading them. Pass
        /// <see cref="FilterDefinition{T}.Empty"/> to count the whole collection.
        /// </summary>
        /// <typeparam name="T">The type of document.</typeparam>
        /// <param name="collectionName">The name of the collection.</param>
        /// <param name="filter">The filter to match.</param>
        /// <returns>The number of matching documents.</returns>
        Task<long> CountAsync<T>(string collectionName, FilterDefinition<T> filter);

        /// <summary>
        /// Counts documents matching the filter under the given collation WITHOUT loading them.
        /// </summary>
        /// <param name="collectionName">The name of the collection.</param>
        /// <param name="filter">The filter to match.</param>
        /// <param name="collation">The collation used to compare strings; required.</param>
        async Task<long> CountAsync<T>(string collectionName, FilterDefinition<T> filter, Collation collation)
        {
            ArgumentNullException.ThrowIfNull(collation);
            return await Database.GetCollection<T>(collectionName).CountDocumentsAsync(filter, new CountOptions { Collation = collation });
        }

        /// <summary>
        /// Counts documents matching the predicate. Convenience overload over the
        /// <see cref="FilterDefinition{T}"/> version.
        /// </summary>
        /// <typeparam name="T">The type of document.</typeparam>
        /// <param name="collectionName">The name of the collection.</param>
        /// <param name="predicate">The match predicate.</param>
        /// <returns>The number of matching documents.</returns>
        Task<long> CountAsync<T>(string collectionName, Expression<Func<T, bool>> predicate);

        /// <summary><see cref="CountAsync{T}(string, FilterDefinition{T})"/> observing a token.</summary>
        /// <param name="collectionName">The name of the collection.</param>
        /// <param name="filter">The filter to match.</param>
        /// <param name="cancellationToken">Cancels the call.</param>
        /// <returns>The number of matches.</returns>
        async Task<long> CountAsync<T>(string collectionName, FilterDefinition<T> filter, CancellationToken cancellationToken)
        {
            return await Database.GetCollection<T>(collectionName).CountDocumentsAsync(filter, cancellationToken: cancellationToken);
        }

        /// <summary>
        /// Counts documents matching the filter but stops counting at <paramref name="limit"/>, so "are there at least N"
        /// never scans the whole match set.
        /// </summary>
        /// <typeparam name="T">The type of document.</typeparam>
        /// <param name="collectionName">The name of the collection.</param>
        /// <param name="filter">The filter to match.</param>
        /// <param name="limit">The most to count (1 or more; 0 or less throws).</param>
        /// <param name="cancellationToken">Cancels the call.</param>
        /// <returns>The number of matches, at most <paramref name="limit"/>.</returns>
        async Task<long> CountUpToAsync<T>(string collectionName, FilterDefinition<T> filter, int limit, CancellationToken cancellationToken)
        {
            ArgumentOutOfRangeException.ThrowIfLessThan(limit, 1);
            return await Database.GetCollection<T>(collectionName).CountDocumentsAsync(filter, new CountOptions { Limit = limit }, cancellationToken);
        }

        /// <summary>
        /// Creates the collection with the given WiredTiger block compressor when it does not exist yet. An existing
        /// collection is left alone (its compressor is not changed); losing a creation race is not an error.
        /// </summary>
        /// <param name="collectionName">The name of the collection.</param>
        /// <param name="compressor">The block compressor; <see cref="MongoBlockCompressor.ServerDefault"/> passes no storage engine option, and <see cref="MongoBlockCompressor.None"/> (no choice made) throws <see cref="ArgumentOutOfRangeException"/>.</param>
        /// <param name="cancellationToken">Cancels the call.</param>
        /// <returns>True when this call created the collection; false when it already existed.</returns>
        async Task<bool> CreateCollectionAsync(string collectionName, MongoBlockCompressor compressor, CancellationToken cancellationToken)
        {
            return await MongoGatewayOps.CreateCollectionIfMissingAsync(Database, collectionName, compressor, cancellationToken);
        }

        /// <summary>
        /// Creates a new document in the specified collection.
        /// </summary>
        /// <typeparam name="T">The type of document to create.</typeparam>
        /// <param name="collectionName">The name of the collection.</param>
        /// <param name="document">The document to create.</param>
        /// <returns>A task representing the asynchronous operation.</returns>
        Task CreateDocumentAsync<T>(string collectionName, T document);

        /// <summary><see cref="CreateDocumentAsync{T}(string, T)"/> observing a token. A duplicate key surfaces as the driver's <see cref="MongoWriteException"/>.</summary>
        /// <param name="collectionName">The name of the collection.</param>
        /// <param name="document">The document to create.</param>
        /// <param name="cancellationToken">Cancels the call.</param>
        /// <returns>A task representing the asynchronous operation.</returns>
        async Task CreateDocumentAsync<T>(string collectionName, T document, CancellationToken cancellationToken)
        {
            await Database.GetCollection<T>(collectionName).InsertOneAsync(document, cancellationToken: cancellationToken);
        }

        // ---- Standard write queries (additive) -----------------------------

        /// <summary>
        /// Inserts many documents in a single round trip.
        /// </summary>
        /// <typeparam name="T">The type of documents to insert.</typeparam>
        /// <param name="collectionName">The name of the collection.</param>
        /// <param name="documents">The documents to insert.</param>
        /// <returns>A task representing the asynchronous operation.</returns>
        Task CreateManyAsync<T>(string collectionName, IEnumerable<T> documents);

        /// <summary>
        /// Creates a new MongoDB database instance.
        /// </summary>
        /// <param name="dbName">The name of the database.</param>
        /// <param name="connectionString">The MongoDB connection string.</param>
        /// <returns>The MongoDB database instance.</returns>
        IMongoDatabase CreateMongoDbInstance(string dbName, string connectionString);

        /// <summary>
        /// Deletes the document whose <c>_id</c> equals <paramref name="id"/>. Id matching follows
        /// <see cref="GetByIdAsync{T}"/> (ObjectId hex matched as ObjectId, otherwise matched as-is).
        /// </summary>
        /// <typeparam name="T">The type of document to delete.</typeparam>
        /// <param name="collectionName">The name of the collection.</param>
        /// <param name="id">The document's <c>_id</c> value.</param>
        /// <returns>The result of the delete operation.</returns>
        Task<DeleteResult> DeleteByIdAsync<T>(string collectionName, string id);

        /// <summary>
        /// Deletes a document from the specified collection that matches the filter.
        /// </summary>
        /// <typeparam name="T">The type of document to delete.</typeparam>
        /// <param name="collectionName">The name of the collection.</param>
        /// <param name="filter">The filter to match documents for deletion.</param>
        /// <returns>The result of the delete operation.</returns>
        Task<DeleteResult> DeleteDocumentAsync<T>(string collectionName, FilterDefinition<T> filter);

        /// <summary>
        /// Deletes a single document matching the predicate. Convenience overload over the
        /// <see cref="FilterDefinition{T}"/> version.
        /// </summary>
        /// <typeparam name="T">The type of document to delete.</typeparam>
        /// <param name="collectionName">The name of the collection.</param>
        /// <param name="predicate">The match predicate.</param>
        /// <returns>The result of the delete operation.</returns>
        Task<DeleteResult> DeleteDocumentAsync<T>(string collectionName, Expression<Func<T, bool>> predicate);

        /// <summary><see cref="DeleteDocumentAsync{T}(string, FilterDefinition{T})"/> observing a token.</summary>
        /// <param name="collectionName">The name of the collection.</param>
        /// <param name="filter">The filter to match.</param>
        /// <param name="cancellationToken">Cancels the call.</param>
        /// <returns>The delete result.</returns>
        async Task<DeleteResult> DeleteDocumentAsync<T>(string collectionName, FilterDefinition<T> filter, CancellationToken cancellationToken)
        {
            return await Database.GetCollection<T>(collectionName).DeleteOneAsync(filter, cancellationToken);
        }

        /// <summary><see cref="DeleteDocumentAsync{T}(string, FilterDefinition{T}, CancellationToken)"/> with an explicit write durability for this operation only.</summary>
        /// <typeparam name="T">The type of document.</typeparam>
        /// <param name="collectionName">The name of the collection.</param>
        /// <param name="filter">The filter to match.</param>
        /// <param name="durability">The write durability of this delete; required.</param>
        /// <param name="cancellationToken">Cancels the call.</param>
        /// <returns>The delete result.</returns>
        async Task<DeleteResult> DeleteDocumentAsync<T>(string collectionName, FilterDefinition<T> filter, MongoDurabilityPolicy durability, CancellationToken cancellationToken)
        {
            return await MongoGatewayOps.WithPolicy(Database.GetCollection<T>(collectionName), durability).DeleteOneAsync(filter, cancellationToken);
        }

        /// <summary>
        /// Deletes EVERY document matching the filter.
        /// </summary>
        /// <typeparam name="T">The type of document to delete.</typeparam>
        /// <param name="collectionName">The name of the collection.</param>
        /// <param name="filter">The filter to match documents for deletion.</param>
        /// <returns>The result of the delete operation.</returns>
        Task<DeleteResult> DeleteManyAsync<T>(string collectionName, FilterDefinition<T> filter);

        /// <summary><see cref="DeleteManyAsync{T}(string, FilterDefinition{T})"/> observing a token.</summary>
        /// <param name="collectionName">The name of the collection.</param>
        /// <param name="filter">The filter to match.</param>
        /// <param name="cancellationToken">Cancels the call.</param>
        /// <returns>The delete result.</returns>
        async Task<DeleteResult> DeleteManyAsync<T>(string collectionName, FilterDefinition<T> filter, CancellationToken cancellationToken)
        {
            return await Database.GetCollection<T>(collectionName).DeleteManyAsync(filter, cancellationToken);
        }

        /// <summary><see cref="DeleteManyAsync{T}(string, FilterDefinition{T}, CancellationToken)"/> with an explicit write durability for this operation only.</summary>
        /// <typeparam name="T">The type of document.</typeparam>
        /// <param name="collectionName">The name of the collection.</param>
        /// <param name="filter">The filter to match.</param>
        /// <param name="durability">The write durability of this delete; required.</param>
        /// <param name="cancellationToken">Cancels the call.</param>
        /// <returns>The delete result.</returns>
        async Task<DeleteResult> DeleteManyAsync<T>(string collectionName, FilterDefinition<T> filter, MongoDurabilityPolicy durability, CancellationToken cancellationToken)
        {
            return await MongoGatewayOps.WithPolicy(Database.GetCollection<T>(collectionName), durability).DeleteManyAsync(filter, cancellationToken);
        }

        /// <summary>
        /// Gets the distinct values of a field across documents matching the filter.
        /// </summary>
        /// <typeparam name="T">The source document type.</typeparam>
        /// <typeparam name="TField">The field value type.</typeparam>
        /// <param name="collectionName">The name of the collection.</param>
        /// <param name="field">The field to read distinct values from.</param>
        /// <param name="filter">The filter to match.</param>
        /// <returns>The distinct field values.</returns>
        Task<List<TField>> DistinctAsync<T, TField>(string collectionName, FieldDefinition<T, TField> field, FilterDefinition<T> filter);

        /// <summary>
        /// Drops the named index. A missing index throws <see cref="MongoCommandException"/> with code name
        /// IndexNotFound, which the caller decides how to treat.
        /// </summary>
        /// <param name="collectionName">The name of the collection.</param>
        /// <param name="indexName">The index name; required.</param>
        /// <param name="cancellationToken">Cancels the call.</param>
        /// <returns>A task representing the asynchronous operation.</returns>
        async Task DropIndexAsync(string collectionName, string indexName, CancellationToken cancellationToken)
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(indexName);
            await Database.GetCollection<BsonDocument>(collectionName).Indexes.DropOneAsync(indexName, cancellationToken);
        }

        // ---- Index management (additive) -----------------------------------

        /// <summary>
        /// Ensures the index described by the spec exists on the collection. Uses a deterministic
        /// index name (see <see cref="MongoIndexSpec.ResolveName"/>) so repeated calls with the same
        /// spec are idempotent.
        /// </summary>
        /// <param name="collectionName">The name of the collection.</param>
        /// <param name="spec">The index specification.</param>
        /// <returns>A task representing the asynchronous operation.</returns>
        Task EnsureIndexAsync(string collectionName, MongoIndexSpec spec);

        /// <summary>
        /// Creates the index described by a typed <see cref="CreateIndexModel{TDocument}"/> (sparse, partial filter,
        /// collation and every other driver option). Creating an identical index is a server-side no-op; a same-named
        /// index with a different spec makes the server throw <see cref="MongoCommandException"/> (IndexOptionsConflict or
        /// IndexKeySpecsConflict), which is NOT swallowed: reconcile it with <see cref="DropIndexAsync"/> and call again.
        /// </summary>
        /// <typeparam name="T">The type of document.</typeparam>
        /// <param name="collectionName">The name of the collection.</param>
        /// <param name="model">The index model; required.</param>
        /// <param name="cancellationToken">Cancels the call.</param>
        /// <returns>The name of the index.</returns>
        async Task<string> EnsureIndexAsync<T>(string collectionName, CreateIndexModel<T> model, CancellationToken cancellationToken)
        {
            ArgumentNullException.ThrowIfNull(model);
            return await Database.GetCollection<T>(collectionName).Indexes.CreateOneAsync(model, cancellationToken: cancellationToken);
        }

        /// <summary>
        /// Ensures every index in the sequence exists on the collection. Convenience over calling
        /// <see cref="EnsureIndexAsync"/> per spec.
        /// </summary>
        /// <param name="collectionName">The name of the collection.</param>
        /// <param name="specs">The index specifications.</param>
        /// <returns>A task representing the asynchronous operation.</returns>
        Task EnsureIndexesAsync(string collectionName, IEnumerable<MongoIndexSpec> specs);

        /// <summary>
        /// Creates every typed index model in one call (see <see cref="EnsureIndexAsync{T}(string, CreateIndexModel{T}, CancellationToken)"/>
        /// for conflict behaviour). An empty sequence makes no call.
        /// </summary>
        /// <typeparam name="T">The type of document.</typeparam>
        /// <param name="collectionName">The name of the collection.</param>
        /// <param name="models">The index models; required.</param>
        /// <param name="cancellationToken">Cancels the call.</param>
        /// <returns>The names of the indexes, in order.</returns>
        async Task<List<string>> EnsureIndexesAsync<T>(string collectionName, IEnumerable<CreateIndexModel<T>> models, CancellationToken cancellationToken)
        {
            ArgumentNullException.ThrowIfNull(models);
            List<CreateIndexModel<T>> list = new List<CreateIndexModel<T>>(models);
            if (list.Count == 0)
            {
                return new List<string>();
            }
            IEnumerable<string> names = await Database.GetCollection<T>(collectionName).Indexes.CreateManyAsync(list, cancellationToken: cancellationToken);
            return new List<string>(names);
        }

        /// <summary>
        /// Creates every index model in one call, recovering from a spec conflict the way
        /// <see cref="EnsureIndexRecreatingOnConflictAsync{T}(string, CreateIndexModel{T}, CancellationToken)"/> does.
        /// An empty sequence makes no call.
        /// </summary>
        /// <typeparam name="T">The type of document.</typeparam>
        /// <param name="collectionName">The name of the collection.</param>
        /// <param name="models">The index models; required.</param>
        /// <param name="cancellationToken">Cancels the call.</param>
        /// <returns>The names of the indexes, in order.</returns>
        async Task<List<string>> EnsureIndexesRecreatingOnConflictAsync<T>(string collectionName, IEnumerable<CreateIndexModel<T>> models, CancellationToken cancellationToken)
        {
            return await MongoGatewayOps.EnsureIndexesRecreatingAsync(Database.GetCollection<T>(collectionName), models, cancellationToken);
        }

        /// <summary>
        /// Creates an index. When the collection already holds an index of the same name with a different definition
        /// (IndexOptionsConflict or IndexKeySpecsConflict), the stored index is dropped by name and the new one created.
        /// Any other failure is thrown. Use <see cref="EnsureIndexAsync{T}(string, CreateIndexModel{T}, CancellationToken)"/>
        /// when a conflict must reach the caller instead.
        /// </summary>
        /// <typeparam name="T">The type of document.</typeparam>
        /// <param name="collectionName">The name of the collection.</param>
        /// <param name="model">The index model; required, and named when a conflict can happen.</param>
        /// <param name="cancellationToken">Cancels the call.</param>
        /// <returns>The name of the index.</returns>
        async Task<string> EnsureIndexRecreatingOnConflictAsync<T>(string collectionName, CreateIndexModel<T> model, CancellationToken cancellationToken)
        {
            return await MongoGatewayOps.EnsureIndexRecreatingAsync(Database.GetCollection<T>(collectionName), model, cancellationToken);
        }

        /// <summary>
        /// Returns true if at least one document matches the filter (stops at the first match).
        /// </summary>
        /// <typeparam name="T">The type of document.</typeparam>
        /// <param name="collectionName">The name of the collection.</param>
        /// <param name="filter">The filter to match.</param>
        /// <returns>True if any document matches; otherwise false.</returns>
        Task<bool> ExistsAsync<T>(string collectionName, FilterDefinition<T> filter);

        /// <summary>
        /// Returns true if at least one document matches the filter under the given collation (stops at the first match).
        /// </summary>
        /// <param name="collectionName">The name of the collection.</param>
        /// <param name="filter">The filter to match.</param>
        /// <param name="collation">The collation used to compare strings; required.</param>
        async Task<bool> ExistsAsync<T>(string collectionName, FilterDefinition<T> filter, Collation collation)
        {
            ArgumentNullException.ThrowIfNull(collation);
            long count = await Database.GetCollection<T>(collectionName).CountDocumentsAsync(filter, new CountOptions { Collation = collation, Limit = 1 });
            return count > 0;
        }

        /// <summary>
        /// Returns true if at least one document matches the predicate. Convenience overload over the
        /// <see cref="FilterDefinition{T}"/> version.
        /// </summary>
        /// <typeparam name="T">The type of document.</typeparam>
        /// <param name="collectionName">The name of the collection.</param>
        /// <param name="predicate">The match predicate.</param>
        /// <returns>True if any document matches; otherwise false.</returns>
        Task<bool> ExistsAsync<T>(string collectionName, Expression<Func<T, bool>> predicate);

        /// <summary><see cref="ExistsAsync{T}(string, FilterDefinition{T})"/> observing a token.</summary>
        /// <param name="collectionName">The name of the collection.</param>
        /// <param name="filter">The filter to match.</param>
        /// <param name="cancellationToken">Cancels the call.</param>
        /// <returns>True when at least one document matches.</returns>
        async Task<bool> ExistsAsync<T>(string collectionName, FilterDefinition<T> filter, CancellationToken cancellationToken)
        {
            long count = await Database.GetCollection<T>(collectionName).CountDocumentsAsync(filter, new CountOptions { Limit = 1 }, cancellationToken);
            return count > 0;
        }

        /// <summary>
        /// Atomically finds one document matching the filter and deletes it, returning the deleted
        /// document (or the type default/null if none matched).
        /// </summary>
        /// <typeparam name="T">The type of document.</typeparam>
        /// <param name="collectionName">The name of the collection.</param>
        /// <param name="filter">The filter to match the document.</param>
        /// <returns>The deleted document, or null.</returns>
        Task<T?> FindOneAndDeleteAsync<T>(string collectionName, FilterDefinition<T> filter);

        /// <summary>
        /// Atomically finds one document matching the filter and deletes it with the full driver options (sort, projection).
        /// </summary>
        /// <typeparam name="T">The type of document.</typeparam>
        /// <param name="collectionName">The name of the collection.</param>
        /// <param name="filter">The filter to match the document.</param>
        /// <param name="options">The driver options; required.</param>
        /// <param name="cancellationToken">Cancels the call.</param>
        /// <returns>The deleted document, or null.</returns>
        async Task<T?> FindOneAndDeleteAsync<T>(string collectionName, FilterDefinition<T> filter, FindOneAndDeleteOptions<T, T> options, CancellationToken cancellationToken)
        {
            ArgumentNullException.ThrowIfNull(options);
            return await Database.GetCollection<T>(collectionName).FindOneAndDeleteAsync(filter, options, cancellationToken);
        }

        /// <summary>
        /// Atomically finds one document matching the filter and applies an update, optionally
        /// upserting. Returns the document after the update by default; returns the type default (null)
        /// when no document matched and <paramref name="upsert"/> is false.
        /// </summary>
        /// <typeparam name="T">The type of document.</typeparam>
        /// <param name="collectionName">The name of the collection.</param>
        /// <param name="filter">The filter to match the document.</param>
        /// <param name="update">The update definition.</param>
        /// <param name="returnUpdated">True to return the post-update document; false for the pre-update document.</param>
        /// <param name="upsert">True to insert the document when none matches.</param>
        /// <returns>The matched document (before or after the update), or null.</returns>
        Task<T?> FindOneAndUpdateAsync<T>(string collectionName, FilterDefinition<T> filter, UpdateDefinition<T> update, bool returnUpdated = true, bool upsert = false);

        // ---- Generic gateway operations (additive, default bodies, 5.1.0) --------------------------------------------
        // Every member below has a default interface body so existing implementers keep compiling. MongoHelper overrides
        // them to honour its durability policy and topology checks; DelegatingMongoHelper forwards them. An implementer
        // that routes writes elsewhere (a queue, a journal) overrides the write members too.

        /// <summary>
        /// Atomically finds one document matching the filter and applies an update with the full driver options: a
        /// <see cref="FindOneAndUpdateOptions{TDocument, TProjection}.Sort"/> (claim the oldest or highest-priority
        /// document), a <see cref="FindOneAndUpdateOptions{TDocument, TProjection}.Projection"/>, a
        /// <see cref="FindOneAndUpdateOptions{TDocument, TProjection}.ReturnDocument"/> and an upsert flag.
        /// </summary>
        /// <typeparam name="T">The type of document.</typeparam>
        /// <param name="collectionName">The name of the collection.</param>
        /// <param name="filter">The filter to match the document.</param>
        /// <param name="update">The update definition.</param>
        /// <param name="options">The driver options; required.</param>
        /// <param name="cancellationToken">Cancels the call.</param>
        /// <returns>The matched document (before or after the update, per the options), or null.</returns>
        async Task<T?> FindOneAndUpdateAsync<T>(string collectionName, FilterDefinition<T> filter, UpdateDefinition<T> update, FindOneAndUpdateOptions<T, T> options, CancellationToken cancellationToken)
        {
            ArgumentNullException.ThrowIfNull(options);
            return await Database.GetCollection<T>(collectionName).FindOneAndUpdateAsync(filter, update, options, cancellationToken);
        }

        /// <summary><see cref="FindOneAndUpdateAsync{T}(string, FilterDefinition{T}, UpdateDefinition{T}, FindOneAndUpdateOptions{T, T}, CancellationToken)"/> with an explicit write durability for this operation only.</summary>
        /// <typeparam name="T">The type of document.</typeparam>
        /// <param name="collectionName">The name of the collection.</param>
        /// <param name="filter">The filter to match the document.</param>
        /// <param name="update">The update definition.</param>
        /// <param name="options">The driver options; required.</param>
        /// <param name="durability">The write durability of this update; required.</param>
        /// <param name="cancellationToken">Cancels the call.</param>
        /// <returns>The matched document (before or after the update, per the options), or null.</returns>
        async Task<T?> FindOneAndUpdateAsync<T>(string collectionName, FilterDefinition<T> filter, UpdateDefinition<T> update, FindOneAndUpdateOptions<T, T> options, MongoDurabilityPolicy durability, CancellationToken cancellationToken)
        {
            ArgumentNullException.ThrowIfNull(options);
            return await MongoGatewayOps.WithPolicy(Database.GetCollection<T>(collectionName), durability).FindOneAndUpdateAsync(filter, update, options, cancellationToken);
        }

        /// <summary>
        /// Gets all document IDs from the specified collection WITHOUT loading full documents.
        /// This is the SAFE alternative to GetAllDocumentsAsync - use this when you need to
        /// iterate over all documents but don't need the full document data immediately.
        /// Ids are returned as strings (an ObjectId becomes its 24-char hex form). This still reads every id,
        /// so for large collections use <see cref="GetDocumentIdsPageAsync"/>.
        /// </summary>
        /// <param name="collectionName">The name of the collection.</param>
        /// <returns>A list of all document IDs in the collection.</returns>
        Task<List<string>> GetAllDocumentIdsAsync(string collectionName);

        /// <summary>
        /// OBSOLETE: loads EVERY document of the collection, with every field, into application RAM at once.
        /// That breaks the "no RAM-resident data" rule: a growing collection becomes an OutOfMemoryException.
        /// Use a bounded read instead:
        /// <see cref="GetDocumentIdsPageAsync"/> to walk ids page by page,
        /// <see cref="GetPagedAsync{T}"/> to walk documents page by page, or
        /// <see cref="GetFilteredDocumentsAsync{T}(string, FilterDefinition{T}, SortDefinition{T}, int)"/> with a filter and a limit.
        /// </summary>
        /// <typeparam name="T">The type of documents to retrieve.</typeparam>
        /// <param name="collectionName">The name of the collection.</param>
        /// <returns>A list of all documents in the collection.</returns>
        [Obsolete(MongoObsoleteMessages.WholeCollectionRead)]
        Task<List<T>> GetAllDocumentsAsync<T>(string collectionName);

        // ---- Standard read queries (additive) ------------------------------

        /// <summary>
        /// Gets a single document by its <c>_id</c>. Accepts an ObjectId hex string (matched as an
        /// ObjectId) or any other string (matched as-is), so it works for both ObjectId and string keys.
        /// </summary>
        /// <typeparam name="T">The type of document to retrieve.</typeparam>
        /// <param name="collectionName">The name of the collection.</param>
        /// <param name="id">The document's <c>_id</c> value.</param>
        /// <returns>The matching document, or the type default (null) if none matches.</returns>
        Task<T?> GetByIdAsync<T>(string collectionName, string id);

        /// <summary>
        /// Gets one 1-based page of document ids ordered by _id (projected to _id only), together with the collection's
        /// total and the page count. The total comes from EstimatedDocumentCountAsync (metadata, O(1) per page), so
        /// totalItems and totalPages are an estimate; use <see cref="CountAsync{T}(string, FilterDefinition{T})"/> for an exact count. Named differently from the skip/limit <see cref="GetDocumentIdsPageAsync"/>,
        /// which has the same parameter types.
        /// </summary>
        /// <param name="collectionName">The name of the collection.</param>
        /// <param name="page">The 1-based page number (1 or more; less throws).</param>
        /// <param name="pageSize">The number of ids per page (1 to <see cref="MongoPaging.MaxPageSize"/>; outside throws).</param>
        /// <returns>The page of ids with currentPage, pageSize, totalItems and totalPages.</returns>
        Task<PaginatedResponse<string>> GetDocumentIdPageAsync(string collectionName, int page, int pageSize)
        {
            return MongoPaging.GetDocumentIdPageAsync(Database.GetCollection<MongoDB.Bson.BsonDocument>(collectionName), page, pageSize);
        }

        /// <summary>
        /// <see cref="GetDocumentIdPageAsync(string, int, int)"/> observing a token: a cancelled token throws
        /// <see cref="System.OperationCanceledException"/> before any read, and the token reaches the Find and
        /// EstimatedDocumentCountAsync.
        /// </summary>
        /// <param name="collectionName">The name of the collection.</param>
        /// <param name="page">The 1-based page number (1 or more; less throws).</param>
        /// <param name="pageSize">The number of ids per page (1 to <see cref="MongoPaging.MaxPageSize"/>; outside throws).</param>
        /// <param name="cancellationToken">Cancels the id read and the count.</param>
        /// <returns>The page of ids with currentPage, pageSize, totalItems and totalPages.</returns>
        Task<PaginatedResponse<string>> GetDocumentIdPageAsync(string collectionName, int page, int pageSize, System.Threading.CancellationToken cancellationToken)
        {
            return MongoPaging.GetDocumentIdPageAsync(Database.GetCollection<MongoDB.Bson.BsonDocument>(collectionName), page, pageSize, cancellationToken);
        }

        /// <summary>
        /// Gets one page of document IDs ordered by _id, without loading full documents.
        /// Ids are returned as strings (an ObjectId becomes its 24-char hex form).
        /// </summary>
        /// <param name="collectionName">The name of the collection.</param>
        /// <param name="skip">The number of ids to skip (0 or more).</param>
        /// <param name="limit">The maximum number of ids to return (1 or more).</param>
        /// <returns>The page of document IDs.</returns>
        Task<List<string>> GetDocumentIdsPageAsync(string collectionName, int skip, int limit);

        /// <summary>
        /// Gets documents from the specified collection that match the filter.
        /// </summary>
        /// <typeparam name="T">The type of documents to retrieve.</typeparam>
        /// <param name="collectionName">The name of the collection.</param>
        /// <param name="filter">The filter to match documents.</param>
        /// <returns>A list of matching documents.</returns>
        Task<List<T>> GetFilteredDocumentsAsync<T>(string collectionName, FilterDefinition<T> filter);

        /// <summary>
        /// Gets at most <paramref name="limit"/> documents matching the filter, in the optional sort order. Use this instead of
        /// the unbounded <see cref="GetFilteredDocumentsAsync{T}(string, FilterDefinition{T})"/> on collections that can grow.
        /// </summary>
        /// <param name="collectionName">The name of the collection.</param>
        /// <param name="filter">The filter to match.</param>
        /// <param name="sort">The sort definition, or null for natural order.</param>
        /// <param name="limit">The maximum number of documents to return (1 or more; 0 or less throws).</param>
        Task<List<T>> GetFilteredDocumentsAsync<T>(string collectionName, FilterDefinition<T> filter, SortDefinition<T>? sort, int limit);

        /// <summary>
        /// Gets at most <paramref name="limit"/> documents matching the filter under the given collation, in the optional
        /// sort order (the collation also orders strings in the sort).
        /// </summary>
        /// <param name="collectionName">The name of the collection.</param>
        /// <param name="filter">The filter to match.</param>
        /// <param name="sort">The sort definition, or null for natural order.</param>
        /// <param name="limit">The maximum number of documents to return (1 or more; 0 or less throws).</param>
        /// <param name="collation">The collation used to compare strings; required.</param>
        async Task<List<T>> GetFilteredDocumentsAsync<T>(string collectionName, FilterDefinition<T> filter, SortDefinition<T>? sort, int limit, Collation collation)
        {
            ArgumentNullException.ThrowIfNull(collation);
            ArgumentOutOfRangeException.ThrowIfLessThan(limit, 1);
            IFindFluent<T, T> find = Database.GetCollection<T>(collectionName).Find(filter, new FindOptions { Collation = collation });
            if (sort != null)
            {
                find = find.Sort(sort);
            }
            return await find.Limit(limit).ToListAsync();
        }

        /// <summary>
        /// Gets documents matching the predicate. Convenience overload over the
        /// <see cref="FilterDefinition{T}"/> version.
        /// </summary>
        /// <typeparam name="T">The type of documents to retrieve.</typeparam>
        /// <param name="collectionName">The name of the collection.</param>
        /// <param name="predicate">The match predicate.</param>
        /// <returns>A list of matching documents.</returns>
        Task<List<T>> GetFilteredDocumentsAsync<T>(string collectionName, Expression<Func<T, bool>> predicate);

        /// <summary><see cref="GetFilteredDocumentsAsync{T}(string, FilterDefinition{T}, SortDefinition{T}, int)"/> observing a token.</summary>
        /// <param name="collectionName">The name of the collection.</param>
        /// <param name="filter">The filter to match.</param>
        /// <param name="sort">The sort definition, or null for natural order.</param>
        /// <param name="limit">The maximum number of documents to return (1 or more; 0 or less throws).</param>
        /// <param name="cancellationToken">Cancels the call.</param>
        /// <returns>The matching documents.</returns>
        async Task<List<T>> GetFilteredDocumentsAsync<T>(string collectionName, FilterDefinition<T> filter, SortDefinition<T>? sort, int limit, CancellationToken cancellationToken)
        {
            ArgumentOutOfRangeException.ThrowIfLessThan(limit, 1);
            IFindFluent<T, T> find = Database.GetCollection<T>(collectionName).Find(filter);
            if (sort != null)
            {
                find = find.Sort(sort);
            }
            return await find.Limit(limit).ToListAsync(cancellationToken);
        }

        /// <summary>
        /// Gets one 1-based page of documents matching the filter, in the optional sort order, together with the total
        /// count of the filter (counted on the server, concurrently with the page read) and the page count.
        /// </summary>
        /// <typeparam name="T">The type of documents to retrieve.</typeparam>
        /// <param name="collectionName">The name of the collection.</param>
        /// <param name="filter">The filter to match; required.</param>
        /// <param name="sort">The sort definition, or null for natural order.</param>
        /// <param name="page">The 1-based page number (1 or more; less throws).</param>
        /// <param name="pageSize">The number of items per page (1 to <see cref="MongoPaging.MaxPageSize"/>; outside throws).</param>
        /// <returns>The page of documents with currentPage, pageSize, totalItems and totalPages.</returns>
        Task<PaginatedResponse<T>> GetPageAsync<T>(string collectionName, FilterDefinition<T> filter, SortDefinition<T>? sort, int page, int pageSize)
        {
            return MongoPaging.GetPageAsync(Database.GetCollection<T>(collectionName), filter, sort, page, pageSize);
        }

        /// <summary>
        /// <see cref="GetPageAsync{T}(string, FilterDefinition{T}, SortDefinition{T}, int, int)"/> observing a token: a
        /// cancelled token throws <see cref="System.OperationCanceledException"/> before any read, and the token reaches
        /// the page Find and the count. An overload (not an optional parameter) so existing callers and implementers keep
        /// binary and source compatibility.
        /// </summary>
        /// <typeparam name="T">The type of documents to retrieve.</typeparam>
        /// <param name="collectionName">The name of the collection.</param>
        /// <param name="filter">The filter to match; required.</param>
        /// <param name="sort">The sort definition, or null for natural order.</param>
        /// <param name="page">The 1-based page number (1 or more; less throws).</param>
        /// <param name="pageSize">The number of items per page (1 to <see cref="MongoPaging.MaxPageSize"/>; outside throws).</param>
        /// <param name="cancellationToken">Cancels the page read and the count.</param>
        /// <returns>The page of documents with currentPage, pageSize, totalItems and totalPages.</returns>
        Task<PaginatedResponse<T>> GetPageAsync<T>(string collectionName, FilterDefinition<T> filter, SortDefinition<T>? sort, int page, int pageSize, System.Threading.CancellationToken cancellationToken)
        {
            return MongoPaging.GetPageAsync(Database.GetCollection<T>(collectionName), filter, sort, page, pageSize, cancellationToken);
        }

        /// <summary>
        /// Gets a page of documents matching the filter, applying an optional sort then skip/limit.
        /// </summary>
        /// <typeparam name="T">The type of documents to retrieve.</typeparam>
        /// <param name="collectionName">The name of the collection.</param>
        /// <param name="filter">The filter to match.</param>
        /// <param name="sort">The sort definition, or null for natural order.</param>
        /// <param name="skip">The number of documents to skip (offset).</param>
        /// <param name="limit">The maximum number of documents to return (1 or more; 0 or less throws).</param>
        /// <returns>The page of matching documents.</returns>
        Task<List<T>> GetPagedAsync<T>(string collectionName, FilterDefinition<T> filter, SortDefinition<T>? sort, int skip, int limit);

        /// <summary>
        /// Gets documents matching the filter, projected to a smaller shape (fetch only needed fields).
        /// </summary>
        /// <typeparam name="T">The source document type.</typeparam>
        /// <typeparam name="TProjection">The projected result type.</typeparam>
        /// <param name="collectionName">The name of the collection.</param>
        /// <param name="filter">The filter to match.</param>
        /// <param name="projection">The projection definition.</param>
        /// <returns>The projected results.</returns>
        Task<List<TProjection>> GetProjectedAsync<T, TProjection>(string collectionName, FilterDefinition<T> filter, ProjectionDefinition<T, TProjection> projection);

        /// <summary>
        /// Gets at most <paramref name="limit"/> documents matching the filter, projected to a smaller shape so only the
        /// needed fields leave the server.
        /// </summary>
        /// <param name="collectionName">The name of the collection.</param>
        /// <param name="filter">The filter to match.</param>
        /// <param name="projection">The projection definition.</param>
        /// <param name="sort">The sort definition, or null for natural order.</param>
        /// <param name="limit">The maximum number of documents to return (1 or more; 0 or less throws).</param>
        Task<List<TProjection>> GetProjectedAsync<T, TProjection>(string collectionName, FilterDefinition<T> filter, ProjectionDefinition<T, TProjection> projection, SortDefinition<T>? sort, int limit);

        /// <summary><see cref="GetProjectedAsync{T, TProjection}(string, FilterDefinition{T}, ProjectionDefinition{T, TProjection}, SortDefinition{T}, int)"/> observing a token.</summary>
        /// <param name="collectionName">The name of the collection.</param>
        /// <param name="filter">The filter to match.</param>
        /// <param name="projection">The projection definition.</param>
        /// <param name="sort">The sort definition, or null for natural order.</param>
        /// <param name="limit">The maximum number of documents to return (1 or more; 0 or less throws).</param>
        /// <param name="cancellationToken">Cancels the call.</param>
        /// <returns>The projected documents.</returns>
        async Task<List<TProjection>> GetProjectedAsync<T, TProjection>(string collectionName, FilterDefinition<T> filter, ProjectionDefinition<T, TProjection> projection, SortDefinition<T>? sort, int limit, CancellationToken cancellationToken)
        {
            ArgumentNullException.ThrowIfNull(projection);
            ArgumentOutOfRangeException.ThrowIfLessThan(limit, 1);
            IFindFluent<T, T> find = Database.GetCollection<T>(collectionName).Find(filter);
            if (sort != null)
            {
                find = find.Sort(sort);
            }
            return await find.Limit(limit).Project(projection).ToListAsync(cancellationToken);
        }

        /// <summary>
        /// Gets one skip/limit window of documents matching the filter, projected to a smaller shape, in the optional sort
        /// order, so only the needed fields of one window leave the server.
        /// </summary>
        /// <typeparam name="T">The type of document.</typeparam>
        /// <typeparam name="TProjection">The projected shape.</typeparam>
        /// <param name="collectionName">The name of the collection.</param>
        /// <param name="filter">The filter to match.</param>
        /// <param name="projection">The projection definition.</param>
        /// <param name="sort">The sort definition, or null for natural order.</param>
        /// <param name="skip">The number of matches to skip (0 or more).</param>
        /// <param name="limit">The most documents to return (1 or more).</param>
        /// <param name="cancellationToken">Cancels the call.</param>
        /// <returns>The projected window.</returns>
        async Task<List<TProjection>> GetProjectedPagedAsync<T, TProjection>(string collectionName, FilterDefinition<T> filter, ProjectionDefinition<T, TProjection> projection, SortDefinition<T>? sort, int skip, int limit, CancellationToken cancellationToken)
        {
            ArgumentNullException.ThrowIfNull(projection);
            ArgumentOutOfRangeException.ThrowIfNegative(skip);
            ArgumentOutOfRangeException.ThrowIfLessThan(limit, 1);
            IFindFluent<T, T> find = Database.GetCollection<T>(collectionName).Find(filter);
            if (sort != null)
            {
                find = find.Sort(sort);
            }
            return await find.Skip(skip).Limit(limit).Project(projection).ToListAsync(cancellationToken);
        }

        /// <summary>
        /// Gets the first document matching the filter, or the type default (null) if none matches.
        /// </summary>
        /// <typeparam name="T">The type of document to retrieve.</typeparam>
        /// <param name="collectionName">The name of the collection.</param>
        /// <param name="filter">The filter to match.</param>
        /// <returns>The first matching document, or null.</returns>
        Task<T?> GetSingleAsync<T>(string collectionName, FilterDefinition<T> filter);

        /// <summary>
        /// Gets the first document matching the filter under the given collation (for example case-insensitive
        /// matching), or the type default (null) if none matches.
        /// </summary>
        /// <param name="collectionName">The name of the collection.</param>
        /// <param name="filter">The filter to match.</param>
        /// <param name="collation">The collation used to compare strings; required.</param>
        async Task<T?> GetSingleAsync<T>(string collectionName, FilterDefinition<T> filter, Collation collation)
        {
            ArgumentNullException.ThrowIfNull(collation);
            return await Database.GetCollection<T>(collectionName).Find(filter, new FindOptions { Collation = collation }).FirstOrDefaultAsync();
        }

        // ---- Convenience: expression-predicate overloads (additive) --------

        /// <summary>
        /// Gets the first document matching the predicate, or the type default (null) if none matches.
        /// Convenience overload so callers can pass <c>x =&gt; x.Field == value</c> instead of building a
        /// <see cref="FilterDefinition{T}"/>.
        /// </summary>
        /// <typeparam name="T">The type of document to retrieve.</typeparam>
        /// <param name="collectionName">The name of the collection.</param>
        /// <param name="predicate">The match predicate.</param>
        /// <returns>The first matching document, or null.</returns>
        Task<T?> GetSingleAsync<T>(string collectionName, Expression<Func<T, bool>> predicate);

        // ---- Cancellation overloads (additive, default bodies, 5.1.0) ------------------------------------------------
        // Same operations as the token-less members above, with the token reaching the driver call. Overloads, not
        // optional parameters, so existing callers and implementers keep binary and source compatibility.

        /// <summary><see cref="GetSingleAsync{T}(string, FilterDefinition{T})"/> observing a token.</summary>
        /// <param name="collectionName">The name of the collection.</param>
        /// <param name="filter">The filter to match.</param>
        /// <param name="cancellationToken">Cancels the call.</param>
        /// <returns>The first match, or null.</returns>
        async Task<T?> GetSingleAsync<T>(string collectionName, FilterDefinition<T> filter, CancellationToken cancellationToken)
        {
            return await Database.GetCollection<T>(collectionName).Find(filter).FirstOrDefaultAsync(cancellationToken);
        }

        // ---- Convenience: write-by-id (additive) ---------------------------

        /// <summary>
        /// Replaces the document whose <c>_id</c> equals <paramref name="id"/>. An ObjectId hex string is
        /// matched as an ObjectId; any other string is matched as-is, so this works for both ObjectId and
        /// string keys (mirrors <see cref="GetByIdAsync{T}"/>).
        /// </summary>
        /// <typeparam name="T">The type of document to replace.</typeparam>
        /// <param name="collectionName">The name of the collection.</param>
        /// <param name="id">The document's <c>_id</c> value.</param>
        /// <param name="document">The new document.</param>
        /// <returns>The result of the replace operation.</returns>
        Task<ReplaceOneResult> ReplaceByIdAsync<T>(string collectionName, string id, T document);

        /// <summary>
        /// Replaces a document in the specified collection that matches the filter.
        /// </summary>
        /// <typeparam name="T">The type of document to replace.</typeparam>
        /// <param name="collectionName">The name of the collection.</param>
        /// <param name="filter">The filter to match the document to replace.</param>
        /// <param name="document">The new document.</param>
        /// <returns>The result of the replace operation.</returns>
        Task<ReplaceOneResult> ReplaceDocumentAsync<T>(string collectionName, FilterDefinition<T> filter, T document);

        /// <summary><see cref="ReplaceDocumentAsync{T}(string, FilterDefinition{T}, T)"/> observing a token.</summary>
        /// <param name="collectionName">The name of the collection.</param>
        /// <param name="filter">The filter to match.</param>
        /// <param name="document">The replacement document.</param>
        /// <param name="cancellationToken">Cancels the call.</param>
        /// <returns>The replace result.</returns>
        async Task<ReplaceOneResult> ReplaceDocumentAsync<T>(string collectionName, FilterDefinition<T> filter, T document, CancellationToken cancellationToken)
        {
            return await Database.GetCollection<T>(collectionName).ReplaceOneAsync(filter, document, cancellationToken: cancellationToken);
        }

        /// <summary>
        /// Streams the documents matching the filter one at a time (server cursor, <paramref name="batchSize"/> per round
        /// trip) instead of loading them all into a list. The caller decides when to stop.
        /// </summary>
        /// <typeparam name="T">The type of document.</typeparam>
        /// <param name="collectionName">The name of the collection.</param>
        /// <param name="filter">The filter to match.</param>
        /// <param name="sort">The sort definition, or null for natural order.</param>
        /// <param name="batchSize">The cursor batch size (1 or more).</param>
        /// <param name="cancellationToken">Cancels the stream.</param>
        /// <returns>The matching documents, lazily.</returns>
        IAsyncEnumerable<T> StreamAsync<T>(string collectionName, FilterDefinition<T> filter, SortDefinition<T>? sort, int batchSize, CancellationToken cancellationToken)
        {
            return MongoStreaming.StreamAsync(Database.GetCollection<T>(collectionName), filter, sort, batchSize, cancellationToken);
        }

        /// <summary>
        /// Streams the documents matching the filter one at a time, projected to a smaller shape.
        /// </summary>
        /// <typeparam name="T">The type of document.</typeparam>
        /// <typeparam name="TProjection">The projected shape.</typeparam>
        /// <param name="collectionName">The name of the collection.</param>
        /// <param name="filter">The filter to match.</param>
        /// <param name="projection">The projection definition.</param>
        /// <param name="sort">The sort definition, or null for natural order.</param>
        /// <param name="batchSize">The cursor batch size (1 or more).</param>
        /// <param name="cancellationToken">Cancels the stream.</param>
        /// <returns>The projected documents, lazily.</returns>
        IAsyncEnumerable<TProjection> StreamProjectedAsync<T, TProjection>(string collectionName, FilterDefinition<T> filter, ProjectionDefinition<T, TProjection> projection, SortDefinition<T>? sort, int batchSize, CancellationToken cancellationToken)
        {
            return MongoStreaming.StreamProjectedAsync(Database.GetCollection<T>(collectionName), filter, projection, sort, batchSize, cancellationToken);
        }

        /// <summary>
        /// Tests the connection to the database
        /// </summary>
        /// <returns>Will return a List of Collection Names if it worked otherwise returns null</returns>
        List<string>? TestConnection();

        // ---- Gateway operations (additive, default bodies, 5.2.0) ----------------------------------------------------
        // Generic operations a database gateway needs and the helper lacked. Default bodies keep other implementers
        // compiling; MongoHelper runs them through its durability policy and topology check and DelegatingMongoHelper
        // forwards them.

        /// <summary>
        /// Inserts one document with an explicit write durability for this operation only. The operation policy is applied
        /// on top of the collection's own policy, so <c>w: 1</c> plus <c>j: true</c> can be asked for one insert without
        /// changing the helper. A duplicate key is an expected outcome: it is logged as a warning and reported as false.
        /// </summary>
        /// <typeparam name="T">The type of document.</typeparam>
        /// <param name="collectionName">The name of the collection.</param>
        /// <param name="document">The document to insert; required.</param>
        /// <param name="durability">The write durability of this insert; <see cref="MongoDurabilityPolicy.Default"/> leaves it unchanged.</param>
        /// <param name="cancellationToken">Cancels the call.</param>
        /// <returns>True when inserted; false when a document with the same key already exists.</returns>
        async Task<bool> TryInsertAsync<T>(string collectionName, T document, MongoDurabilityPolicy durability, CancellationToken cancellationToken)
        {
            return await MongoGatewayOps.TryInsertAsync(Database.GetCollection<T>(collectionName), document, durability, cancellationToken);
        }

        /// <summary>
        /// Updates the document whose <c>_id</c> equals <paramref name="id"/>. Id matching follows
        /// <see cref="GetByIdAsync{T}"/> (ObjectId hex matched as ObjectId, otherwise matched as-is).
        /// </summary>
        /// <typeparam name="T">The type of document to update.</typeparam>
        /// <param name="collectionName">The name of the collection.</param>
        /// <param name="id">The document's <c>_id</c> value.</param>
        /// <param name="update">The update definition.</param>
        /// <returns>The result of the update operation.</returns>
        Task<UpdateResult> UpdateByIdAsync<T>(string collectionName, string id, UpdateDefinition<T> update);

        /// <summary>
        /// Updates a document in the specified collection that matches the filter.
        /// </summary>
        /// <typeparam name="T">The type of document to update.</typeparam>
        /// <param name="collectionName">The name of the collection.</param>
        /// <param name="filter">The filter to match the document to update.</param>
        /// <param name="updateDefinition">The update definition.</param>
        /// <returns>The result of the update operation.</returns>
        Task<UpdateResult> UpdateDocumentAsync<T>(string collectionName, FilterDefinition<T> filter, UpdateDefinition<T> updateDefinition);

        /// <summary><see cref="UpdateDocumentAsync{T}(string, FilterDefinition{T}, UpdateDefinition{T})"/> observing a token.</summary>
        /// <param name="collectionName">The name of the collection.</param>
        /// <param name="filter">The filter to match.</param>
        /// <param name="updateDefinition">The update definition.</param>
        /// <param name="cancellationToken">Cancels the call.</param>
        /// <returns>The update result.</returns>
        async Task<UpdateResult> UpdateDocumentAsync<T>(string collectionName, FilterDefinition<T> filter, UpdateDefinition<T> updateDefinition, CancellationToken cancellationToken)
        {
            return await Database.GetCollection<T>(collectionName).UpdateOneAsync(filter, updateDefinition, cancellationToken: cancellationToken);
        }

        // ---- More gateway operations (additive, default bodies, 5.4.0) ----------------------------------------------

        /// <summary>
        /// Drops the named index when it exists. A missing index is the goal state: it is logged at Warning and reported as false.
        /// </summary>
        /// <param name="collectionName">The name of the collection.</param>
        /// <param name="indexName">The name of the index; required.</param>
        /// <param name="cancellationToken">Cancels the call.</param>
        /// <returns>True when this call dropped the index; false when it was not present.</returns>
        async Task<bool> DropIndexIfExistsAsync(string collectionName, string indexName, CancellationToken cancellationToken)
        {
            return await MongoGatewayOps.DropIndexIfExistsAsync(Database.GetCollection<BsonDocument>(collectionName), indexName, cancellationToken);
        }

        /// <summary>Whether a collection of this name exists in the database.</summary>
        /// <param name="collectionName">The name of the collection; required.</param>
        /// <param name="cancellationToken">Cancels the call.</param>
        /// <returns>True when the collection exists.</returns>
        async Task<bool> CollectionExistsAsync(string collectionName, CancellationToken cancellationToken)
        {
            return await MongoGatewayOps.CollectionExistsAsync(Database, collectionName, cancellationToken);
        }

        /// <summary>
        /// <see cref="ReplaceDocumentAsync{T}(string, FilterDefinition{T}, T, CancellationToken)"/> that can insert the document when nothing matches.
        /// </summary>
        /// <typeparam name="T">The type of document.</typeparam>
        /// <param name="collectionName">The name of the collection.</param>
        /// <param name="filter">The filter to match.</param>
        /// <param name="document">The replacement document.</param>
        /// <param name="isUpsert">True inserts the document when the filter matches nothing; false leaves the collection unchanged then.</param>
        /// <param name="cancellationToken">Cancels the call.</param>
        /// <returns>The replace result; <c>UpsertedId</c> is set when an upsert inserted the document.</returns>
        async Task<ReplaceOneResult> ReplaceDocumentAsync<T>(string collectionName, FilterDefinition<T> filter, T document, bool isUpsert, CancellationToken cancellationToken)
        {
            return await Database.GetCollection<T>(collectionName).ReplaceOneAsync(filter, document, new ReplaceOptions { IsUpsert = isUpsert }, cancellationToken);
        }

        /// <summary><see cref="DistinctAsync{T, TField}(string, FieldDefinition{T, TField}, FilterDefinition{T})"/> observing a token.</summary>
        /// <typeparam name="T">The source document type.</typeparam>
        /// <typeparam name="TField">The field value type.</typeparam>
        /// <param name="collectionName">The name of the collection.</param>
        /// <param name="field">The field to read distinct values from.</param>
        /// <param name="filter">The filter to match.</param>
        /// <param name="cancellationToken">Cancels the call.</param>
        /// <returns>The distinct field values.</returns>
        async Task<List<TField>> DistinctAsync<T, TField>(string collectionName, FieldDefinition<T, TField> field, FilterDefinition<T> filter, CancellationToken cancellationToken)
        {
            IAsyncCursor<TField> cursor = await Database.GetCollection<T>(collectionName).DistinctAsync(field, filter, cancellationToken: cancellationToken);
            return await cursor.ToListAsync(cancellationToken);
        }

        // ---- Per-operation write durability (additive, default bodies, 5.2.0) ---------------------------------------
        // The same writes as above, each with the write concern and journal flag of that one operation, applied on top of
        // the collection's own policy. MongoDurabilityPolicy.Default leaves the collection's write concern unchanged.

        /// <summary><see cref="UpdateDocumentAsync{T}(string, FilterDefinition{T}, UpdateDefinition{T}, CancellationToken)"/> with an explicit write durability for this operation only.</summary>
        /// <typeparam name="T">The type of document.</typeparam>
        /// <param name="collectionName">The name of the collection.</param>
        /// <param name="filter">The filter to match.</param>
        /// <param name="updateDefinition">The update definition.</param>
        /// <param name="durability">The write durability of this update; required.</param>
        /// <param name="cancellationToken">Cancels the call.</param>
        /// <returns>The update result.</returns>
        async Task<UpdateResult> UpdateDocumentAsync<T>(string collectionName, FilterDefinition<T> filter, UpdateDefinition<T> updateDefinition, MongoDurabilityPolicy durability, CancellationToken cancellationToken)
        {
            return await MongoGatewayOps.WithPolicy(Database.GetCollection<T>(collectionName), durability).UpdateOneAsync(filter, updateDefinition, cancellationToken: cancellationToken);
        }

        /// <summary>
        /// Applies an update to EVERY document matching the filter.
        /// </summary>
        /// <typeparam name="T">The type of document to update.</typeparam>
        /// <param name="collectionName">The name of the collection.</param>
        /// <param name="filter">The filter to match documents to update.</param>
        /// <param name="update">The update definition.</param>
        /// <returns>The result of the update operation.</returns>
        Task<UpdateResult> UpdateManyAsync<T>(string collectionName, FilterDefinition<T> filter, UpdateDefinition<T> update);

        /// <summary><see cref="UpdateManyAsync{T}(string, FilterDefinition{T}, UpdateDefinition{T})"/> observing a token.</summary>
        /// <param name="collectionName">The name of the collection.</param>
        /// <param name="filter">The filter to match.</param>
        /// <param name="update">The update definition.</param>
        /// <param name="cancellationToken">Cancels the call.</param>
        /// <returns>The update result.</returns>
        async Task<UpdateResult> UpdateManyAsync<T>(string collectionName, FilterDefinition<T> filter, UpdateDefinition<T> update, CancellationToken cancellationToken)
        {
            return await Database.GetCollection<T>(collectionName).UpdateManyAsync(filter, update, cancellationToken: cancellationToken);
        }

        /// <summary><see cref="UpdateManyAsync{T}(string, FilterDefinition{T}, UpdateDefinition{T}, CancellationToken)"/> with an explicit write durability for this operation only.</summary>
        /// <typeparam name="T">The type of document.</typeparam>
        /// <param name="collectionName">The name of the collection.</param>
        /// <param name="filter">The filter to match.</param>
        /// <param name="update">The update definition.</param>
        /// <param name="durability">The write durability of this update; required.</param>
        /// <param name="cancellationToken">Cancels the call.</param>
        /// <returns>The update result.</returns>
        async Task<UpdateResult> UpdateManyAsync<T>(string collectionName, FilterDefinition<T> filter, UpdateDefinition<T> update, MongoDurabilityPolicy durability, CancellationToken cancellationToken)
        {
            return await MongoGatewayOps.WithPolicy(Database.GetCollection<T>(collectionName), durability).UpdateManyAsync(filter, update, cancellationToken: cancellationToken);
        }

        /// <summary>
        /// Updates the single document matching the filter, inserting it if none exists (upsert).
        /// </summary>
        /// <typeparam name="T">The type of document.</typeparam>
        /// <param name="collectionName">The name of the collection.</param>
        /// <param name="filter">The filter to match the document.</param>
        /// <param name="update">The update definition (applied on both update and insert).</param>
        /// <returns>The result of the upsert operation.</returns>
        Task<UpdateResult> UpsertAsync<T>(string collectionName, FilterDefinition<T> filter, UpdateDefinition<T> update);

        /// <summary><see cref="UpsertAsync{T}(string, FilterDefinition{T}, UpdateDefinition{T})"/> observing a token.</summary>
        /// <param name="collectionName">The name of the collection.</param>
        /// <param name="filter">The filter to match.</param>
        /// <param name="update">The update definition.</param>
        /// <param name="cancellationToken">Cancels the call.</param>
        /// <returns>The update result.</returns>
        async Task<UpdateResult> UpsertAsync<T>(string collectionName, FilterDefinition<T> filter, UpdateDefinition<T> update, CancellationToken cancellationToken)
        {
            return await Database.GetCollection<T>(collectionName).UpdateOneAsync(filter, update, new UpdateOptions { IsUpsert = true }, cancellationToken);
        }

        /// <summary><see cref="UpsertAsync{T}(string, FilterDefinition{T}, UpdateDefinition{T}, CancellationToken)"/> with an explicit write durability for this operation only.</summary>
        /// <typeparam name="T">The type of document.</typeparam>
        /// <param name="collectionName">The name of the collection.</param>
        /// <param name="filter">The filter to match.</param>
        /// <param name="update">The update definition.</param>
        /// <param name="durability">The write durability of this upsert; required.</param>
        /// <param name="cancellationToken">Cancels the call.</param>
        /// <returns>The update result.</returns>
        async Task<UpdateResult> UpsertAsync<T>(string collectionName, FilterDefinition<T> filter, UpdateDefinition<T> update, MongoDurabilityPolicy durability, CancellationToken cancellationToken)
        {
            return await MongoGatewayOps.WithPolicy(Database.GetCollection<T>(collectionName), durability).UpdateOneAsync(filter, update, new UpdateOptions { IsUpsert = true }, cancellationToken);
        }
    }
}
