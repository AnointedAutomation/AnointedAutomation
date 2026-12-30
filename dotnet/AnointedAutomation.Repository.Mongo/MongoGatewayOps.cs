// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using AnointedAutomation.Logging;
using MongoDB.Bson;
using MongoDB.Driver;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace AnointedAutomation.Repository.Mongo
{
    /// <summary>
    /// The driver-level bodies shared by the <see cref="IMongoHelper"/> default interface members and
    /// <see cref="MongoHelper"/>, so both behave identically.
    /// </summary>
    internal static class MongoGatewayOps
    {
        /// <summary>The server error code of "namespace already exists".</summary>
        internal const int NamespaceExistsCode = 48;

        /// <summary>The server error code of "namespace not found".</summary>
        internal const int NamespaceNotFoundCode = 26;

        internal static async Task<bool> CollectionExistsAsync(IMongoDatabase database, string collectionName, CancellationToken cancellationToken)
        {
            ArgumentNullException.ThrowIfNull(database);
            ArgumentException.ThrowIfNullOrWhiteSpace(collectionName);
            ListCollectionNamesOptions listOptions = new ListCollectionNamesOptions { Filter = new BsonDocument("name", collectionName) };
            using (IAsyncCursor<string> names = await database.ListCollectionNamesAsync(listOptions, cancellationToken).ConfigureAwait(false))
            {
                List<string> found = await names.ToListAsync(cancellationToken).ConfigureAwait(false);
                return found.Any();
            }
        }

        internal static async Task<bool> CreateCollectionIfMissingAsync(IMongoDatabase database, string collectionName, MongoBlockCompressor compressor, CancellationToken cancellationToken)
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(collectionName);
            BsonDocument? storageEngine = StorageEngineFor(compressor);
            if (await CollectionExistsAsync(database, collectionName, cancellationToken).ConfigureAwait(false))
            {
                return false;
            }
            CreateCollectionOptions options = new CreateCollectionOptions();
            if (storageEngine != null)
            {
                options.StorageEngine = storageEngine;
            }
            try
            {
                await database.CreateCollectionAsync(collectionName, options, cancellationToken).ConfigureAwait(false);
                return true;
            }
            catch (MongoCommandException ex) when (ex.Code == NamespaceExistsCode)
            {
                LogMessage.Warning($"CreateCollectionAsync: {database.DatabaseNamespace.DatabaseName}.{collectionName} was created concurrently by another caller", ex);
                return false;
            }
        }

        internal static async Task<bool> DropIndexIfExistsAsync(IMongoCollection<BsonDocument> collection, string indexName, CancellationToken cancellationToken)
        {
            ArgumentNullException.ThrowIfNull(collection);
            ArgumentException.ThrowIfNullOrWhiteSpace(indexName);
            bool present;
            try
            {
                present = await IndexExistsAsync(collection, indexName, cancellationToken).ConfigureAwait(false);
            }
            catch (MongoCommandException ex) when (ex.Code == NamespaceNotFoundCode)
            {
                LogMessage.Warning($"DropIndexIfExistsAsync: index {indexName} on {collection.CollectionNamespace} was not present because the collection does not exist ({ex.CodeName})", ex);
                return false;
            }
            if (!present)
            {
                LogMessage.Warning($"DropIndexIfExistsAsync: index {indexName} on {collection.CollectionNamespace} was not present");
                return false;
            }
            try
            {
                await collection.Indexes.DropOneAsync(indexName, cancellationToken).ConfigureAwait(false);
                return true;
            }
            catch (MongoCommandException ex) when (string.Equals(ex.CodeName, "IndexNotFound", StringComparison.Ordinal))
            {
                LogMessage.Warning($"DropIndexIfExistsAsync: index {indexName} on {collection.CollectionNamespace} was not present ({ex.CodeName})", ex);
                return false;
            }
        }

        internal static async Task<List<string>> EnsureIndexesRecreatingAsync<T>(IMongoCollection<T> collection, IEnumerable<CreateIndexModel<T>> models, CancellationToken cancellationToken)
        {
            ArgumentNullException.ThrowIfNull(models);
            List<CreateIndexModel<T>> list = new List<CreateIndexModel<T>>(models);
            foreach (CreateIndexModel<T> model in list)
            {
                RequireIndexName(model);
            }
            if (list.Count == 0)
            {
                return new List<string>();
            }
            try
            {
                IEnumerable<string> names = await collection.Indexes.CreateManyAsync(list, cancellationToken).ConfigureAwait(false);
                return new List<string>(names);
            }
            catch (MongoCommandException ex) when (IsIndexSpecConflict(ex))
            {
                LogMessage.Warning($"EnsureIndexesRecreatingOnConflictAsync: an index on {collection.CollectionNamespace.FullName} conflicts with the stored one ({ex.CodeName}); retrying one model at a time so only the conflicting index is dropped and recreated", ex);
                List<string> names = new List<string>(list.Count);
                foreach (CreateIndexModel<T> model in list)
                {
                    names.Add(await EnsureIndexRecreatingAsync(collection, model, cancellationToken).ConfigureAwait(false));
                }
                return names;
            }
        }

        internal static async Task<string> EnsureIndexRecreatingAsync<T>(IMongoCollection<T> collection, CreateIndexModel<T> model, CancellationToken cancellationToken)
        {
            ArgumentNullException.ThrowIfNull(model);
            string name = RequireIndexName(model);
            try
            {
                return await collection.Indexes.CreateOneAsync(model, cancellationToken: cancellationToken).ConfigureAwait(false);
            }
            catch (MongoCommandException ex) when (IsIndexSpecConflict(ex))
            {
                LogMessage.Warning($"EnsureIndexRecreatingOnConflictAsync: index {name} on {collection.CollectionNamespace.FullName} conflicts with the stored one ({ex.CodeName}); dropping it by name and recreating", ex);
                await DropByNameAsync(collection, new[] { model }, cancellationToken).ConfigureAwait(false);
                return await collection.Indexes.CreateOneAsync(model, cancellationToken: cancellationToken).ConfigureAwait(false);
            }
        }

        internal static bool IsIndexSpecConflict(MongoCommandException ex)
        {
            return string.Equals(ex.CodeName, "IndexOptionsConflict", StringComparison.Ordinal)
                || string.Equals(ex.CodeName, "IndexKeySpecsConflict", StringComparison.Ordinal);
        }

        internal static BsonDocument? StorageEngineFor(MongoBlockCompressor compressor)
        {
            string? name;
            switch (compressor)
            {
                case MongoBlockCompressor.None:
                    throw new ArgumentOutOfRangeException(nameof(compressor), compressor, "No block compressor was chosen; use ServerDefault for the server default.");
                case MongoBlockCompressor.ServerDefault:
                    return null;
                case MongoBlockCompressor.Snappy:
                    name = "snappy";
                    break;
                case MongoBlockCompressor.Zlib:
                    name = "zlib";
                    break;
                case MongoBlockCompressor.Zstd:
                    name = "zstd";
                    break;
                default:
                    throw new ArgumentOutOfRangeException(nameof(compressor), compressor, "Unknown block compressor.");
            }
            return new BsonDocument("wiredTiger", new BsonDocument("configString", "block_compressor=" + name));
        }

        internal static async Task<bool> TryInsertAsync<T>(IMongoCollection<T> collection, T document, MongoDurabilityPolicy durability, CancellationToken cancellationToken)
        {
            ArgumentNullException.ThrowIfNull(document);
            IMongoCollection<T> target = WithPolicy(collection, durability);
            try
            {
                await target.InsertOneAsync(document, cancellationToken: cancellationToken).ConfigureAwait(false);
                return true;
            }
            catch (MongoWriteException ex) when (ex.WriteError.Category == ServerErrorCategory.DuplicateKey)
            {
                LogMessage.Warning($"TryInsertAsync: a document with the same key already exists in {collection.CollectionNamespace.FullName}; nothing inserted", ex);
                return false;
            }
        }

        internal static IMongoCollection<T> WithPolicy<T>(IMongoCollection<T> collection, MongoDurabilityPolicy durability)
        {
            ArgumentNullException.ThrowIfNull(durability);
            if (durability.IsDefault)
            {
                return collection;
            }
            return collection.WithWriteConcern(durability.ApplyTo(collection.Settings.WriteConcern));
        }

        private static async Task DropByNameAsync<T>(IMongoCollection<T> collection, IEnumerable<CreateIndexModel<T>> models, CancellationToken cancellationToken)
        {
            foreach (CreateIndexModel<T> model in models)
            {
                string name = RequireIndexName(model);
                try
                {
                    await collection.Indexes.DropOneAsync(name, cancellationToken).ConfigureAwait(false);
                }
                catch (MongoCommandException ex) when (string.Equals(ex.CodeName, "IndexNotFound", StringComparison.Ordinal))
                {
                    LogMessage.Warning($"DropByNameAsync: index {name} on {collection.CollectionNamespace.FullName} was not present to drop ({ex.CodeName})", ex);
                }
            }
        }

        private static async Task<bool> IndexExistsAsync(IMongoCollection<BsonDocument> collection, string indexName, CancellationToken cancellationToken)
        {
            using (IAsyncCursor<BsonDocument> indexes = await collection.Indexes.ListAsync(new ListIndexesOptions(), cancellationToken).ConfigureAwait(false))
            {
                List<BsonDocument> documents = await indexes.ToListAsync(cancellationToken).ConfigureAwait(false);
                foreach (BsonDocument index in documents)
                {
                    bool matches = index.TryGetValue("name", out BsonValue name) && name.IsString && string.Equals(name.AsString, indexName, StringComparison.Ordinal);
                    if (matches)
                    {
                        return true;
                    }
                }
                return false;
            }
        }

        /// <summary>
        /// The name of an index model. A recreate-on-conflict call drops the stored index by name, so a model without
        /// an explicit name is rejected up front instead of failing later on the same conflict it was meant to resolve.
        /// </summary>
        /// <exception cref="ArgumentException">The model has no options or its name is empty.</exception>
        private static string RequireIndexName<T>(CreateIndexModel<T> model)
        {
            CreateIndexOptions? options = model.Options;
            if (options == null || string.IsNullOrEmpty(options.Name))
            {
                throw new ArgumentException("The index model has no name; set CreateIndexOptions.Name so a conflicting index can be dropped by name and recreated.", nameof(model));
            }
            return options.Name;
        }
    }
}
