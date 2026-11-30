// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using AnointedAutomation.Objects;
using MongoDB.Driver;
using System;
using System.Collections.Generic;
using System.Linq.Expressions;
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
        /// <summary>The helper every call goes to right now. Must not return null.</summary>
        protected abstract IMongoHelper Current();

        /// <summary>The message of the <see cref="InvalidOperationException"/> thrown by the default setters.</summary>
        protected virtual string NeverSetMessage =>
            GetType().Name + " routes each call to its current helper; database and dbName are never set on it.";

        /// <inheritdoc/>
        public virtual IMongoDatabase database
        {
            get => Current().database;
            set => throw new InvalidOperationException(NeverSetMessage);
        }

        /// <inheritdoc/>
        public virtual string? dbName
        {
            get => Current().dbName;
            set => throw new InvalidOperationException(NeverSetMessage);
        }

        /// <inheritdoc/>
        public virtual Task CreateDocumentAsync<T>(string collectionName, T document) => Current().CreateDocumentAsync(collectionName, document);
        /// <inheritdoc/>
        public virtual IMongoDatabase CreateMongoDbInstance(string dbName, string connectionString) => Current().CreateMongoDbInstance(dbName, connectionString);
        /// <inheritdoc/>
        public virtual Task<DeleteResult> DeleteDocumentAsync<T>(string collectionName, FilterDefinition<T> filter) => Current().DeleteDocumentAsync(collectionName, filter);
        /// <summary>
        /// OBSOLETE: forwards a read that loads EVERY document of the collection into application RAM at once, which
        /// breaks the "no RAM-resident data" rule. Use GetDocumentIdsPageAsync, GetPagedAsync, or
        /// GetFilteredDocumentsAsync with a filter and a limit instead.
        /// </summary>
        [Obsolete(MongoObsoleteMessages.WholeCollectionRead)]
        public virtual Task<List<T>> GetAllDocumentsAsync<T>(string collectionName) => Current().GetAllDocumentsAsync<T>(collectionName);
        /// <inheritdoc/>
        public virtual Task<List<string>> GetAllDocumentIdsAsync(string collectionName) => Current().GetAllDocumentIdsAsync(collectionName);
        /// <inheritdoc/>
        public virtual Task<List<string>> GetDocumentIdsPageAsync(string collectionName, int skip, int limit) => Current().GetDocumentIdsPageAsync(collectionName, skip, limit);
        /// <inheritdoc/>
        public virtual Task<List<T>> GetFilteredDocumentsAsync<T>(string collectionName, FilterDefinition<T> filter) => Current().GetFilteredDocumentsAsync(collectionName, filter);
        /// <inheritdoc/>
        public virtual Task<ReplaceOneResult> ReplaceDocumentAsync<T>(string collectionName, FilterDefinition<T> filter, T document) => Current().ReplaceDocumentAsync(collectionName, filter, document);
        /// <inheritdoc/>
        public virtual List<string>? TestConnection() => Current().TestConnection();
        /// <inheritdoc/>
        public virtual Task<UpdateResult> UpdateDocumentAsync<T>(string collectionName, FilterDefinition<T> filter, UpdateDefinition<T> updateDefinition) => Current().UpdateDocumentAsync(collectionName, filter, updateDefinition);
        /// <inheritdoc/>
        public virtual Task<T?> GetByIdAsync<T>(string collectionName, string id) => Current().GetByIdAsync<T>(collectionName, id);
        /// <inheritdoc/>
        public virtual Task<T?> GetSingleAsync<T>(string collectionName, FilterDefinition<T> filter) => Current().GetSingleAsync(collectionName, filter);
        /// <inheritdoc/>
        public virtual Task<long> CountAsync<T>(string collectionName, FilterDefinition<T> filter) => Current().CountAsync(collectionName, filter);
        /// <inheritdoc/>
        public virtual Task<bool> ExistsAsync<T>(string collectionName, FilterDefinition<T> filter) => Current().ExistsAsync(collectionName, filter);
        /// <inheritdoc />
        public virtual Task<PaginatedResponse<T>> GetPageAsync<T>(string collectionName, FilterDefinition<T> filter, SortDefinition<T>? sort, int page, int pageSize) => Current().GetPageAsync(collectionName, filter, sort, page, pageSize);
        /// <inheritdoc />
        public virtual Task<PaginatedResponse<string>> GetDocumentIdPageAsync(string collectionName, int page, int pageSize) => Current().GetDocumentIdPageAsync(collectionName, page, pageSize);
        /// <inheritdoc />
        public virtual Task<PaginatedResponse<T>> GetPageAsync<T>(string collectionName, FilterDefinition<T> filter, SortDefinition<T>? sort, int page, int pageSize, System.Threading.CancellationToken cancellationToken) => Current().GetPageAsync(collectionName, filter, sort, page, pageSize, cancellationToken);
        /// <inheritdoc />
        public virtual Task<PaginatedResponse<string>> GetDocumentIdPageAsync(string collectionName, int page, int pageSize, System.Threading.CancellationToken cancellationToken) => Current().GetDocumentIdPageAsync(collectionName, page, pageSize, cancellationToken);
        /// <inheritdoc/>
        public virtual Task<List<T>> GetPagedAsync<T>(string collectionName, FilterDefinition<T> filter, SortDefinition<T>? sort, int skip, int limit) => Current().GetPagedAsync(collectionName, filter, sort, skip, limit);
        /// <inheritdoc/>
        public virtual Task<List<TProjection>> GetProjectedAsync<T, TProjection>(string collectionName, FilterDefinition<T> filter, ProjectionDefinition<T, TProjection> projection) => Current().GetProjectedAsync(collectionName, filter, projection);
        /// <inheritdoc/>
        public virtual Task<List<T>> GetFilteredDocumentsAsync<T>(string collectionName, FilterDefinition<T> filter, SortDefinition<T>? sort, int limit) => Current().GetFilteredDocumentsAsync(collectionName, filter, sort, limit);
        /// <inheritdoc/>
        public virtual Task<T?> GetSingleAsync<T>(string collectionName, FilterDefinition<T> filter, Collation collation) => Current().GetSingleAsync(collectionName, filter, collation);
        /// <inheritdoc/>
        public virtual Task<List<T>> GetFilteredDocumentsAsync<T>(string collectionName, FilterDefinition<T> filter, SortDefinition<T>? sort, int limit, Collation collation) => Current().GetFilteredDocumentsAsync(collectionName, filter, sort, limit, collation);
        /// <inheritdoc/>
        public virtual Task<long> CountAsync<T>(string collectionName, FilterDefinition<T> filter, Collation collation) => Current().CountAsync(collectionName, filter, collation);
        /// <inheritdoc/>
        public virtual Task<bool> ExistsAsync<T>(string collectionName, FilterDefinition<T> filter, Collation collation) => Current().ExistsAsync(collectionName, filter, collation);
        /// <inheritdoc/>
        public virtual Task<List<TProjection>> GetProjectedAsync<T, TProjection>(string collectionName, FilterDefinition<T> filter, ProjectionDefinition<T, TProjection> projection, SortDefinition<T>? sort, int limit) => Current().GetProjectedAsync(collectionName, filter, projection, sort, limit);
        /// <inheritdoc/>
        public virtual Task<BulkWriteSummary> BulkWriteAsync<T>(string collectionName, IEnumerable<WriteModel<T>> models, bool ordered = false) => Current().BulkWriteAsync(collectionName, models, ordered);
        /// <inheritdoc/>
        public virtual Task<List<TResult>> AggregateAsync<T, TResult>(string collectionName, PipelineDefinition<T, TResult> pipeline) => Current().AggregateAsync(collectionName, pipeline);
        /// <inheritdoc/>
        public virtual Task<List<TField>> DistinctAsync<T, TField>(string collectionName, FieldDefinition<T, TField> field, FilterDefinition<T> filter) => Current().DistinctAsync(collectionName, field, filter);
        /// <inheritdoc/>
        public virtual Task CreateManyAsync<T>(string collectionName, IEnumerable<T> documents) => Current().CreateManyAsync(collectionName, documents);
        /// <inheritdoc/>
        public virtual Task<UpdateResult> UpdateManyAsync<T>(string collectionName, FilterDefinition<T> filter, UpdateDefinition<T> update) => Current().UpdateManyAsync(collectionName, filter, update);
        /// <inheritdoc/>
        public virtual Task<UpdateResult> UpsertAsync<T>(string collectionName, FilterDefinition<T> filter, UpdateDefinition<T> update) => Current().UpsertAsync(collectionName, filter, update);
        /// <inheritdoc/>
        public virtual Task<DeleteResult> DeleteManyAsync<T>(string collectionName, FilterDefinition<T> filter) => Current().DeleteManyAsync(collectionName, filter);
        /// <inheritdoc/>
        public virtual Task<T?> FindOneAndUpdateAsync<T>(string collectionName, FilterDefinition<T> filter, UpdateDefinition<T> update, bool returnUpdated = true, bool upsert = false) => Current().FindOneAndUpdateAsync(collectionName, filter, update, returnUpdated, upsert);
        /// <inheritdoc/>
        public virtual Task<T?> FindOneAndDeleteAsync<T>(string collectionName, FilterDefinition<T> filter) => Current().FindOneAndDeleteAsync(collectionName, filter);
        /// <inheritdoc/>
        public virtual Task<ReplaceOneResult> ReplaceByIdAsync<T>(string collectionName, string id, T document) => Current().ReplaceByIdAsync(collectionName, id, document);
        /// <inheritdoc/>
        public virtual Task<UpdateResult> UpdateByIdAsync<T>(string collectionName, string id, UpdateDefinition<T> update) => Current().UpdateByIdAsync(collectionName, id, update);
        /// <inheritdoc/>
        public virtual Task<DeleteResult> DeleteByIdAsync<T>(string collectionName, string id) => Current().DeleteByIdAsync<T>(collectionName, id);
        /// <inheritdoc/>
        public virtual Task<T?> GetSingleAsync<T>(string collectionName, Expression<Func<T, bool>> predicate) => Current().GetSingleAsync(collectionName, predicate);
        /// <inheritdoc/>
        public virtual Task<List<T>> GetFilteredDocumentsAsync<T>(string collectionName, Expression<Func<T, bool>> predicate) => Current().GetFilteredDocumentsAsync(collectionName, predicate);
        /// <inheritdoc/>
        public virtual Task<DeleteResult> DeleteDocumentAsync<T>(string collectionName, Expression<Func<T, bool>> predicate) => Current().DeleteDocumentAsync(collectionName, predicate);
        /// <inheritdoc/>
        public virtual Task<long> CountAsync<T>(string collectionName, Expression<Func<T, bool>> predicate) => Current().CountAsync(collectionName, predicate);
        /// <inheritdoc/>
        public virtual Task<bool> ExistsAsync<T>(string collectionName, Expression<Func<T, bool>> predicate) => Current().ExistsAsync(collectionName, predicate);
        /// <inheritdoc/>
        public virtual Task EnsureIndexAsync(string collectionName, MongoIndexSpec spec) => Current().EnsureIndexAsync(collectionName, spec);
        /// <inheritdoc/>
        public virtual Task EnsureIndexesAsync(string collectionName, IEnumerable<MongoIndexSpec> specs) => Current().EnsureIndexesAsync(collectionName, specs);
    }
}
