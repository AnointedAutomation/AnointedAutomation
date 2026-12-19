// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

// Edited by Takeria Thompson
using AnointedAutomation.Objects;
using MongoDB.Driver;
using System;
using System.Collections.Generic;
using System.Linq.Expressions;
using System.Threading;
using System.Threading.Tasks;

namespace AnointedAutomation.Repository.Mongo
{
    /// <summary>
    /// An <see cref="IMongoHelper"/> that forwards every call to the helper returned by <see cref="Current"/> at call
    /// time (for example a per-tenant or per-request database). Derive from it instead of implementing
    /// <see cref="IMongoHelper"/> by hand, so members added to the interface later are forwarded without code changes.
    /// The database is chosen by routing, so the <c>database</c> and <c>dbName</c> setters throw by default.
    /// </summary>
    public abstract class DelegatingMongoHelper : IMongoHelper
    {

        /// <inheritdoc/>
        public virtual IMongoDatabase Database
        {
            get => Current().Database;
            set => throw new InvalidOperationException(NeverSetMessage);
        }

        /// <inheritdoc/>
        public virtual string? DbName
        {
            get => Current().DbName;
            set => throw new InvalidOperationException(NeverSetMessage);
        }

        /// <summary>The message of the <see cref="InvalidOperationException"/> thrown by the default setters.</summary>
        protected virtual string NeverSetMessage =>
            GetType().Name + " routes each call to its current helper; Database and DbName are never set on it.";
        /// <inheritdoc/>
        public virtual Task<List<TResult>> AggregateAsync<T, TResult>(string collectionName, PipelineDefinition<T, TResult> pipeline) => Current().AggregateAsync(collectionName, pipeline);
        /// <inheritdoc/>
        public virtual Task<List<TResult>> AggregateAsync<T, TResult>(string collectionName, PipelineDefinition<T, TResult> pipeline, AggregateOptions options, CancellationToken cancellationToken) => Current().AggregateAsync(collectionName, pipeline, options, cancellationToken);
        /// <inheritdoc/>
        public virtual Task<List<TResult>> AggregateAsync<T, TResult>(string collectionName, PipelineDefinition<T, TResult> pipeline, CancellationToken cancellationToken) => Current().AggregateAsync(collectionName, pipeline, cancellationToken);
        /// <inheritdoc/>
        public virtual Task<BulkWriteSummary> BulkWriteAsync<T>(string collectionName, IEnumerable<WriteModel<T>> models, bool ordered = false) => Current().BulkWriteAsync(collectionName, models, ordered);
        /// <inheritdoc/>
        public virtual Task<long> CountAsync<T>(string collectionName, FilterDefinition<T> filter) => Current().CountAsync(collectionName, filter);
        /// <inheritdoc/>
        public virtual Task<long> CountAsync<T>(string collectionName, FilterDefinition<T> filter, Collation collation) => Current().CountAsync(collectionName, filter, collation);
        /// <inheritdoc/>
        public virtual Task<long> CountAsync<T>(string collectionName, Expression<Func<T, bool>> predicate) => Current().CountAsync(collectionName, predicate);
        /// <inheritdoc/>
        public virtual Task<long> CountAsync<T>(string collectionName, FilterDefinition<T> filter, CancellationToken cancellationToken) => Current().CountAsync(collectionName, filter, cancellationToken);
        /// <inheritdoc/>
        public virtual Task<long> CountUpToAsync<T>(string collectionName, FilterDefinition<T> filter, int limit, CancellationToken cancellationToken) => Current().CountUpToAsync(collectionName, filter, limit, cancellationToken);
        /// <inheritdoc/>
        public virtual Task<bool> CreateCollectionAsync(string collectionName, MongoBlockCompressor compressor, CancellationToken cancellationToken) => Current().CreateCollectionAsync(collectionName, compressor, cancellationToken);

        /// <inheritdoc/>
        public virtual Task CreateDocumentAsync<T>(string collectionName, T document) => Current().CreateDocumentAsync(collectionName, document);
        /// <inheritdoc/>
        public virtual Task CreateDocumentAsync<T>(string collectionName, T document, CancellationToken cancellationToken) => Current().CreateDocumentAsync(collectionName, document, cancellationToken);
        /// <inheritdoc/>
        public virtual Task CreateManyAsync<T>(string collectionName, IEnumerable<T> documents) => Current().CreateManyAsync(collectionName, documents);
        /// <inheritdoc/>
        public virtual IMongoDatabase CreateMongoDbInstance(string dbName, string connectionString) => Current().CreateMongoDbInstance(dbName, connectionString);
        /// <inheritdoc/>
        public virtual Task<DeleteResult> DeleteByIdAsync<T>(string collectionName, string id) => Current().DeleteByIdAsync<T>(collectionName, id);
        /// <inheritdoc/>
        public virtual Task<DeleteResult> DeleteDocumentAsync<T>(string collectionName, FilterDefinition<T> filter) => Current().DeleteDocumentAsync(collectionName, filter);
        /// <inheritdoc/>
        public virtual Task<DeleteResult> DeleteDocumentAsync<T>(string collectionName, Expression<Func<T, bool>> predicate) => Current().DeleteDocumentAsync(collectionName, predicate);
        /// <inheritdoc/>
        public virtual Task<DeleteResult> DeleteDocumentAsync<T>(string collectionName, FilterDefinition<T> filter, CancellationToken cancellationToken) => Current().DeleteDocumentAsync(collectionName, filter, cancellationToken);
        /// <inheritdoc/>
        public virtual Task<DeleteResult> DeleteDocumentAsync<T>(string collectionName, FilterDefinition<T> filter, MongoDurabilityPolicy durability, CancellationToken cancellationToken) => Current().DeleteDocumentAsync(collectionName, filter, durability, cancellationToken);
        /// <inheritdoc/>
        public virtual Task<DeleteResult> DeleteManyAsync<T>(string collectionName, FilterDefinition<T> filter) => Current().DeleteManyAsync(collectionName, filter);
        /// <inheritdoc/>
        public virtual Task<DeleteResult> DeleteManyAsync<T>(string collectionName, FilterDefinition<T> filter, CancellationToken cancellationToken) => Current().DeleteManyAsync(collectionName, filter, cancellationToken);
        /// <inheritdoc/>
        public virtual Task<DeleteResult> DeleteManyAsync<T>(string collectionName, FilterDefinition<T> filter, MongoDurabilityPolicy durability, CancellationToken cancellationToken) => Current().DeleteManyAsync(collectionName, filter, durability, cancellationToken);
        /// <inheritdoc/>
        public virtual Task<List<TField>> DistinctAsync<T, TField>(string collectionName, FieldDefinition<T, TField> field, FilterDefinition<T> filter) => Current().DistinctAsync(collectionName, field, filter);
        /// <inheritdoc/>
        public virtual Task DropIndexAsync(string collectionName, string indexName, CancellationToken cancellationToken) => Current().DropIndexAsync(collectionName, indexName, cancellationToken);
        /// <inheritdoc/>
        public virtual Task EnsureIndexAsync(string collectionName, MongoIndexSpec spec) => Current().EnsureIndexAsync(collectionName, spec);
        /// <inheritdoc/>
        public virtual Task<string> EnsureIndexAsync<T>(string collectionName, CreateIndexModel<T> model, CancellationToken cancellationToken) => Current().EnsureIndexAsync(collectionName, model, cancellationToken);
        /// <inheritdoc/>
        public virtual Task EnsureIndexesAsync(string collectionName, IEnumerable<MongoIndexSpec> specs) => Current().EnsureIndexesAsync(collectionName, specs);
        /// <inheritdoc/>
        public virtual Task<List<string>> EnsureIndexesAsync<T>(string collectionName, IEnumerable<CreateIndexModel<T>> models, CancellationToken cancellationToken) => Current().EnsureIndexesAsync(collectionName, models, cancellationToken);
        /// <inheritdoc/>
        public virtual Task<List<string>> EnsureIndexesRecreatingOnConflictAsync<T>(string collectionName, IEnumerable<CreateIndexModel<T>> models, CancellationToken cancellationToken) => Current().EnsureIndexesRecreatingOnConflictAsync(collectionName, models, cancellationToken);
        /// <inheritdoc/>
        public virtual Task<string> EnsureIndexRecreatingOnConflictAsync<T>(string collectionName, CreateIndexModel<T> model, CancellationToken cancellationToken) => Current().EnsureIndexRecreatingOnConflictAsync(collectionName, model, cancellationToken);
        /// <inheritdoc/>
        public virtual Task<bool> ExistsAsync<T>(string collectionName, FilterDefinition<T> filter) => Current().ExistsAsync(collectionName, filter);
        /// <inheritdoc/>
        public virtual Task<bool> ExistsAsync<T>(string collectionName, FilterDefinition<T> filter, Collation collation) => Current().ExistsAsync(collectionName, filter, collation);
        /// <inheritdoc/>
        public virtual Task<bool> ExistsAsync<T>(string collectionName, Expression<Func<T, bool>> predicate) => Current().ExistsAsync(collectionName, predicate);
        /// <inheritdoc/>
        public virtual Task<bool> ExistsAsync<T>(string collectionName, FilterDefinition<T> filter, CancellationToken cancellationToken) => Current().ExistsAsync(collectionName, filter, cancellationToken);
        /// <inheritdoc/>
        public virtual Task<T?> FindOneAndDeleteAsync<T>(string collectionName, FilterDefinition<T> filter) => Current().FindOneAndDeleteAsync(collectionName, filter);
        /// <inheritdoc/>
        public virtual Task<T?> FindOneAndDeleteAsync<T>(string collectionName, FilterDefinition<T> filter, FindOneAndDeleteOptions<T, T> options, CancellationToken cancellationToken) => Current().FindOneAndDeleteAsync(collectionName, filter, options, cancellationToken);
        /// <inheritdoc/>
        public virtual Task<T?> FindOneAndUpdateAsync<T>(string collectionName, FilterDefinition<T> filter, UpdateDefinition<T> update, bool returnUpdated = true, bool upsert = false) => Current().FindOneAndUpdateAsync(collectionName, filter, update, returnUpdated, upsert);
        /// <inheritdoc/>
        public virtual Task<T?> FindOneAndUpdateAsync<T>(string collectionName, FilterDefinition<T> filter, UpdateDefinition<T> update, FindOneAndUpdateOptions<T, T> options, CancellationToken cancellationToken) => Current().FindOneAndUpdateAsync(collectionName, filter, update, options, cancellationToken);
        /// <inheritdoc/>
        public virtual Task<T?> FindOneAndUpdateAsync<T>(string collectionName, FilterDefinition<T> filter, UpdateDefinition<T> update, FindOneAndUpdateOptions<T, T> options, MongoDurabilityPolicy durability, CancellationToken cancellationToken) => Current().FindOneAndUpdateAsync(collectionName, filter, update, options, durability, cancellationToken);
        /// <inheritdoc/>
        public virtual Task<List<string>> GetAllDocumentIdsAsync(string collectionName) => Current().GetAllDocumentIdsAsync(collectionName);
        /// <summary>
        /// OBSOLETE: forwards a read that loads EVERY document of the collection into application RAM at once, which
        /// breaks the "no RAM-resident data" rule. Use GetDocumentIdsPageAsync, GetPagedAsync, or
        /// GetFilteredDocumentsAsync with a filter and a limit instead.
        /// </summary>
        [Obsolete(MongoObsoleteMessages.WholeCollectionRead)]
        public virtual Task<List<T>> GetAllDocumentsAsync<T>(string collectionName) => Current().GetAllDocumentsAsync<T>(collectionName);
        /// <inheritdoc/>
        public virtual Task<T?> GetByIdAsync<T>(string collectionName, string id) => Current().GetByIdAsync<T>(collectionName, id);
        /// <inheritdoc />
        public virtual Task<PaginatedResponse<string>> GetDocumentIdPageAsync(string collectionName, int page, int pageSize) => Current().GetDocumentIdPageAsync(collectionName, page, pageSize);
        /// <inheritdoc />
        public virtual Task<PaginatedResponse<string>> GetDocumentIdPageAsync(string collectionName, int page, int pageSize, System.Threading.CancellationToken cancellationToken) => Current().GetDocumentIdPageAsync(collectionName, page, pageSize, cancellationToken);
        /// <inheritdoc/>
        public virtual Task<List<string>> GetDocumentIdsPageAsync(string collectionName, int skip, int limit) => Current().GetDocumentIdsPageAsync(collectionName, skip, limit);
        /// <inheritdoc/>
        public virtual Task<List<T>> GetFilteredDocumentsAsync<T>(string collectionName, FilterDefinition<T> filter) => Current().GetFilteredDocumentsAsync(collectionName, filter);
        /// <inheritdoc/>
        public virtual Task<List<T>> GetFilteredDocumentsAsync<T>(string collectionName, FilterDefinition<T> filter, SortDefinition<T>? sort, int limit) => Current().GetFilteredDocumentsAsync(collectionName, filter, sort, limit);
        /// <inheritdoc/>
        public virtual Task<List<T>> GetFilteredDocumentsAsync<T>(string collectionName, FilterDefinition<T> filter, SortDefinition<T>? sort, int limit, Collation collation) => Current().GetFilteredDocumentsAsync(collectionName, filter, sort, limit, collation);
        /// <inheritdoc/>
        public virtual Task<List<T>> GetFilteredDocumentsAsync<T>(string collectionName, Expression<Func<T, bool>> predicate) => Current().GetFilteredDocumentsAsync(collectionName, predicate);
        /// <inheritdoc/>
        public virtual Task<List<T>> GetFilteredDocumentsAsync<T>(string collectionName, FilterDefinition<T> filter, SortDefinition<T>? sort, int limit, CancellationToken cancellationToken) => Current().GetFilteredDocumentsAsync(collectionName, filter, sort, limit, cancellationToken);
        /// <inheritdoc />
        public virtual Task<PaginatedResponse<T>> GetPageAsync<T>(string collectionName, FilterDefinition<T> filter, SortDefinition<T>? sort, int page, int pageSize) => Current().GetPageAsync(collectionName, filter, sort, page, pageSize);
        /// <inheritdoc />
        public virtual Task<PaginatedResponse<T>> GetPageAsync<T>(string collectionName, FilterDefinition<T> filter, SortDefinition<T>? sort, int page, int pageSize, System.Threading.CancellationToken cancellationToken) => Current().GetPageAsync(collectionName, filter, sort, page, pageSize, cancellationToken);
        /// <inheritdoc/>
        public virtual Task<List<T>> GetPagedAsync<T>(string collectionName, FilterDefinition<T> filter, SortDefinition<T>? sort, int skip, int limit) => Current().GetPagedAsync(collectionName, filter, sort, skip, limit);
        /// <inheritdoc/>
        public virtual Task<List<TProjection>> GetProjectedAsync<T, TProjection>(string collectionName, FilterDefinition<T> filter, ProjectionDefinition<T, TProjection> projection) => Current().GetProjectedAsync(collectionName, filter, projection);
        /// <inheritdoc/>
        public virtual Task<List<TProjection>> GetProjectedAsync<T, TProjection>(string collectionName, FilterDefinition<T> filter, ProjectionDefinition<T, TProjection> projection, SortDefinition<T>? sort, int limit) => Current().GetProjectedAsync(collectionName, filter, projection, sort, limit);
        /// <inheritdoc/>
        public virtual Task<List<TProjection>> GetProjectedAsync<T, TProjection>(string collectionName, FilterDefinition<T> filter, ProjectionDefinition<T, TProjection> projection, SortDefinition<T>? sort, int limit, CancellationToken cancellationToken) => Current().GetProjectedAsync(collectionName, filter, projection, sort, limit, cancellationToken);
        /// <inheritdoc/>
        public virtual Task<List<TProjection>> GetProjectedPagedAsync<T, TProjection>(string collectionName, FilterDefinition<T> filter, ProjectionDefinition<T, TProjection> projection, SortDefinition<T>? sort, int skip, int limit, CancellationToken cancellationToken) => Current().GetProjectedPagedAsync(collectionName, filter, projection, sort, skip, limit, cancellationToken);
        /// <inheritdoc/>
        public virtual Task<T?> GetSingleAsync<T>(string collectionName, FilterDefinition<T> filter) => Current().GetSingleAsync(collectionName, filter);
        /// <inheritdoc/>
        public virtual Task<T?> GetSingleAsync<T>(string collectionName, FilterDefinition<T> filter, Collation collation) => Current().GetSingleAsync(collectionName, filter, collation);
        /// <inheritdoc/>
        public virtual Task<T?> GetSingleAsync<T>(string collectionName, Expression<Func<T, bool>> predicate) => Current().GetSingleAsync(collectionName, predicate);
        /// <inheritdoc/>
        public virtual Task<T?> GetSingleAsync<T>(string collectionName, FilterDefinition<T> filter, CancellationToken cancellationToken) => Current().GetSingleAsync(collectionName, filter, cancellationToken);
        /// <inheritdoc/>
        public virtual Task<ReplaceOneResult> ReplaceByIdAsync<T>(string collectionName, string id, T document) => Current().ReplaceByIdAsync(collectionName, id, document);
        /// <inheritdoc/>
        public virtual Task<ReplaceOneResult> ReplaceDocumentAsync<T>(string collectionName, FilterDefinition<T> filter, T document) => Current().ReplaceDocumentAsync(collectionName, filter, document);
        /// <inheritdoc/>
        public virtual Task<ReplaceOneResult> ReplaceDocumentAsync<T>(string collectionName, FilterDefinition<T> filter, T document, CancellationToken cancellationToken) => Current().ReplaceDocumentAsync(collectionName, filter, document, cancellationToken);
        /// <inheritdoc/>
        public virtual IAsyncEnumerable<T> StreamAsync<T>(string collectionName, FilterDefinition<T> filter, SortDefinition<T>? sort, int batchSize, CancellationToken cancellationToken) => Current().StreamAsync(collectionName, filter, sort, batchSize, cancellationToken);
        /// <inheritdoc/>
        public virtual IAsyncEnumerable<TProjection> StreamProjectedAsync<T, TProjection>(string collectionName, FilterDefinition<T> filter, ProjectionDefinition<T, TProjection> projection, SortDefinition<T>? sort, int batchSize, CancellationToken cancellationToken) => Current().StreamProjectedAsync(collectionName, filter, projection, sort, batchSize, cancellationToken);
        /// <inheritdoc/>
        public virtual List<string>? TestConnection() => Current().TestConnection();
        /// <inheritdoc/>
        public virtual Task<bool> TryInsertAsync<T>(string collectionName, T document, MongoDurabilityPolicy durability, CancellationToken cancellationToken) => Current().TryInsertAsync(collectionName, document, durability, cancellationToken);
        /// <inheritdoc/>
        public virtual Task<UpdateResult> UpdateByIdAsync<T>(string collectionName, string id, UpdateDefinition<T> update) => Current().UpdateByIdAsync(collectionName, id, update);
        /// <inheritdoc/>
        public virtual Task<UpdateResult> UpdateDocumentAsync<T>(string collectionName, FilterDefinition<T> filter, UpdateDefinition<T> updateDefinition) => Current().UpdateDocumentAsync(collectionName, filter, updateDefinition);
        /// <inheritdoc/>
        public virtual Task<UpdateResult> UpdateDocumentAsync<T>(string collectionName, FilterDefinition<T> filter, UpdateDefinition<T> updateDefinition, CancellationToken cancellationToken) => Current().UpdateDocumentAsync(collectionName, filter, updateDefinition, cancellationToken);
        /// <inheritdoc/>
        public virtual Task<bool> DropIndexIfExistsAsync(string collectionName, string indexName, CancellationToken cancellationToken) => Current().DropIndexIfExistsAsync(collectionName, indexName, cancellationToken);
        /// <inheritdoc/>
        public virtual Task<bool> CollectionExistsAsync(string collectionName, CancellationToken cancellationToken) => Current().CollectionExistsAsync(collectionName, cancellationToken);
        /// <inheritdoc/>
        public virtual Task<ReplaceOneResult> ReplaceDocumentAsync<T>(string collectionName, FilterDefinition<T> filter, T document, bool isUpsert, CancellationToken cancellationToken) => Current().ReplaceDocumentAsync(collectionName, filter, document, isUpsert, cancellationToken);
        /// <inheritdoc/>
        public virtual Task<List<TField>> DistinctAsync<T, TField>(string collectionName, FieldDefinition<T, TField> field, FilterDefinition<T> filter, CancellationToken cancellationToken) => Current().DistinctAsync(collectionName, field, filter, cancellationToken);
        /// <inheritdoc/>
        public virtual Task<UpdateResult> UpdateDocumentAsync<T>(string collectionName, FilterDefinition<T> filter, UpdateDefinition<T> updateDefinition, MongoDurabilityPolicy durability, CancellationToken cancellationToken) => Current().UpdateDocumentAsync(collectionName, filter, updateDefinition, durability, cancellationToken);
        /// <inheritdoc/>
        public virtual Task<UpdateResult> UpdateManyAsync<T>(string collectionName, FilterDefinition<T> filter, UpdateDefinition<T> update) => Current().UpdateManyAsync(collectionName, filter, update);
        /// <inheritdoc/>
        public virtual Task<UpdateResult> UpdateManyAsync<T>(string collectionName, FilterDefinition<T> filter, UpdateDefinition<T> update, CancellationToken cancellationToken) => Current().UpdateManyAsync(collectionName, filter, update, cancellationToken);
        /// <inheritdoc/>
        public virtual Task<UpdateResult> UpdateManyAsync<T>(string collectionName, FilterDefinition<T> filter, UpdateDefinition<T> update, MongoDurabilityPolicy durability, CancellationToken cancellationToken) => Current().UpdateManyAsync(collectionName, filter, update, durability, cancellationToken);
        /// <inheritdoc/>
        public virtual Task<UpdateResult> UpsertAsync<T>(string collectionName, FilterDefinition<T> filter, UpdateDefinition<T> update) => Current().UpsertAsync(collectionName, filter, update);
        /// <inheritdoc/>
        public virtual Task<UpdateResult> UpsertAsync<T>(string collectionName, FilterDefinition<T> filter, UpdateDefinition<T> update, CancellationToken cancellationToken) => Current().UpsertAsync(collectionName, filter, update, cancellationToken);
        /// <inheritdoc/>
        public virtual Task<UpdateResult> UpsertAsync<T>(string collectionName, FilterDefinition<T> filter, UpdateDefinition<T> update, MongoDurabilityPolicy durability, CancellationToken cancellationToken) => Current().UpsertAsync(collectionName, filter, update, durability, cancellationToken);
        /// <summary>The helper every call goes to right now. Must not return null.</summary>
        protected abstract IMongoHelper Current();
    }
}
