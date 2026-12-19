// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

// Edited by Takeria Thompson
// Edited by Alexander Fields https://www.alexanderfields.me 2025-07-02 11:48:25
using AnointedAutomation.Optimization.Logging;

//Stewarded by Alexander Fields
using MongoDB.Bson;
using AnointedAutomation.Objects;
using MongoDB.Driver;
using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Linq.Expressions;
using System.Reflection;
using System.Threading;
using System.Threading.Tasks;

namespace AnointedAutomation.Repository.Mongo
{
    /// <summary>
    /// Make sure you set the MongoDB Instance before calling the classes in this
    /// </summary>
    /// <summary>
    /// Helper class for MongoDB operations. Set the MongoDB Instance before using this class.
    /// </summary>
    public class MongoHelper : IMongoHelper
    {
        /// <summary>The most log messages kept in the in-memory buffer; older ones are dropped first.</summary>
        public const int MaxBufferedLogs = 1000;

        /// <summary>The most write models sent in one bulk write round trip by <see cref="BulkWriteAsync{T}"/>.</summary>
        public const int MaxBulkWriteBatch = 1000;

        private static readonly ConcurrentQueue<LogMessage> mongoLogs = new ConcurrentQueue<LogMessage>();

        private static readonly ConcurrentDictionary<string, MongoClient> sharedClients = new ConcurrentDictionary<string, MongoClient>(StringComparer.Ordinal);

        /// <summary>
        /// Gets the one shared <see cref="MongoClient"/> for a connection string, creating it on first use.
        /// Each client owns a connection pool and monitor threads, so helpers created per request must reuse it.
        /// </summary>
        /// <param name="connectionString">The MongoDB connection string.</param>
        /// <returns>The shared client for that connection string.</returns>
        /// <exception cref="ArgumentException"><paramref name="connectionString"/> is null or empty.</exception>
        public static MongoClient GetSharedClient(string connectionString)
        {
            if (string.IsNullOrEmpty(connectionString))
            {
                throw new ArgumentException("connectionString must be set", nameof(connectionString));
            }
            return sharedClients.GetOrAdd(connectionString, key => new MongoClient(key));
        }

        /// <summary>
        /// default Constrcutor
        /// </summary>
        public MongoHelper()
        { }

        /// <summary>
        /// Constructor that will get Database
        /// </summary>
        /// <param name="dbName"></param>
        /// <param name="connectionString"></param>
        public MongoHelper(string dbName, string connectionString)
        {
            MongoClient client = GetSharedClient(connectionString);
            IMongoDatabase db = client.GetDatabase(dbName);
            Database = db;
        }

        /// <summary>
        /// Creates a helper with durability options (set <see cref="Database"/> afterwards, as with the default constructor).
        /// </summary>
        /// <param name="durability">The durability options; <see cref="MongoDurabilityOptions.Default"/> changes nothing.</param>
        /// <exception cref="ArgumentNullException"><paramref name="durability"/> is null.</exception>
        public MongoHelper(MongoDurabilityOptions durability)
        {
            if (durability == null)
            {
                throw new ArgumentNullException(nameof(durability));
            }
            Durability = durability;
        }

        /// <summary>
        /// Creates a helper with durability and read options (set <see cref="Database"/> afterwards).
        /// </summary>
        /// <param name="durability">The durability options.</param>
        /// <param name="readOptions">The read options (a read preference applied to every collection handle).</param>
        /// <exception cref="ArgumentNullException">An argument is null.</exception>
        public MongoHelper(MongoDurabilityOptions durability, MongoReadOptions readOptions)
            : this(durability)
        {
            if (readOptions == null)
            {
                throw new ArgumentNullException(nameof(readOptions));
            }
            ReadOptions = readOptions;
        }

        private readonly SemaphoreSlim _topologyLock = new SemaphoreSlim(1, 1);

        /// <summary>The durability options. <see cref="MongoDurabilityOptions.Default"/> unless a constructor set them.</summary>
        public MongoDurabilityOptions Durability { get; } = MongoDurabilityOptions.Default;

        /// <summary>The read options, or null when no read preference override is set (the driver default applies).</summary>
        public MongoReadOptions? ReadOptions { get; }

        /// <summary>The topology found by <see cref="ValidateAsync"/>; <see cref="MongoTopologyKind.Unknown"/> before it runs.</summary>
        public MongoTopologyKind DetectedTopology { get; private set; }

        // NOTE: no finalizer. `mongoLogs` is a STATIC shared buffer, so a per-instance
        // finalizer calling ClearLogs() would wipe the global log buffer whenever the GC
        // collected ANY MongoHelper instance (and there are no unmanaged resources to free).
        // Call ClearLogs() explicitly when you actually want to reset the buffer.

        /// <summary>
        /// Event triggered when a log message is added.
        /// </summary>
        public static event System.EventHandler<LogMessageEventArgs>? LogAdded;

        /// <summary>
        /// Event triggered when logs are cleared.
        /// </summary>
        public static event System.EventHandler? LogCleared;

        private IMongoDatabase? _database;

        /// <summary>
        /// Gets or sets the MongoDB database instance.
        /// </summary>
        /// <exception cref="InvalidOperationException">Reading it before a constructor or the caller set it.</exception>
        /// <exception cref="ArgumentNullException">Setting it to null.</exception>
        public IMongoDatabase Database
        {
            get => _database ?? throw new InvalidOperationException("MongoHelper.Database has not been set. Use the MongoHelper(dbName, connectionString) constructor or assign Database before using the helper.");
            set => _database = value ?? throw new ArgumentNullException(nameof(value));
        }

        /// <summary>
        /// Gets or sets the name of the database (null until a factory or connector sets it; used for log messages).
        /// </summary>
        public string? DbName { get; set; }

        /// <summary>
        /// Clears all MongoDB operation logs and triggers the LogCleared event.
        /// </summary>
        public static void ClearLogs()
        {
            mongoLogs.Clear();
            LogCleared?.Invoke(null, System.EventArgs.Empty);
        }

        /// <summary>
        /// Connection string builder
        /// </summary>
        /// <param name="username"></param>
        /// <param name="password"></param>
        /// <param name="cluster"></param>
        /// <param name="region">I have no idea if it's actually the region its just an assumption but its different on like all my databases</param>
        /// <returns></returns>
        public static string ConnectionStringBuilder(
            string username,
            string password,
            string cluster,
            string region
        )
        {
            // Uri.EscapeDataString percent-encodes everything a Mongo URI reserves (space -> %20, '@', ':', '/').
            string encodedUsername = System.Uri.EscapeDataString(username);
            string encodedPassword = System.Uri.EscapeDataString(password);

            string connectionString =
                $"mongodb+srv://{encodedUsername}:{encodedPassword}@{cluster}.{region}.mongodb.net/?retryWrites=true&w=majority";
            return connectionString;
        }

        /// <summary>
        /// Get the id for when you don't have an object class
        /// </summary>
        /// <typeparam name="T"></typeparam>
        /// <param name="obj"></param>
        /// <returns>The id value, or null when the type has no <c>_id</c> property or the value is null.</returns>
        public static object? GetIdFromObj<T>(T obj)
        {
            System.Type typeInfo = typeof(T);
            PropertyInfo? idProperty = typeInfo.GetProperty("_id");

            if (idProperty != null)
            {
                return idProperty.GetValue(obj, null);
            }

            return null;
        }

        /// <summary>
        /// Get the id for when you don't have an object class
        /// </summary>
        /// <typeparam name="T"></typeparam>
        /// <param name="obj"></param>
        /// <returns>The id as a string, or null when the type has no <c>_id</c> property or the value is null.</returns>
        public static string? GetIdFromObjAsString<T>(T obj)
        {
            System.Type typeInfo = typeof(T);
            PropertyInfo? idProperty = typeInfo.GetProperty("_id");

            if (idProperty != null)
            {
                string? idValue = (string?)idProperty.GetValue(obj, null);
                return idValue;
            }

            return null;
        }

        /// <summary>
        /// Gets all MongoDB operation logs.
        /// </summary>
        /// <returns>A list of all log messages.</returns>
        public static IList<LogMessage> GetLogs()
        {
            return mongoLogs.ToArray();
        }

        /// <summary>
        /// Helper for connecting to database
        /// </summary>
        /// <param name="mongoHelper">instance of the mongo helper that will connect</param>
        /// <param name="dbName"></param>
        /// <param name="username"></param>
        /// <param name="password"></param>
        /// <param name="cluster"></param>
        /// <param name="region">I have no idea if it's actually the region its just an assumption but its different on like all my databases</param>
        /// <returns>mongo helper</returns>
        /// <exception cref="System.InvalidOperationException">The connection test failed (bad credentials, unreachable cluster).</exception>
        /// <exception cref="System.ArgumentNullException"><paramref name="mongoHelper"/> is null.</exception>
        public static IMongoHelper MongoHelperConnector(
            IMongoHelper mongoHelper,
            string dbName,
            string username,
            string password,
            string cluster,
            string region
        )
        {
            ArgumentNullException.ThrowIfNull(mongoHelper);
            string connectionString = ConnectionStringBuilder(username, password, cluster, region);

            mongoHelper.Database = mongoHelper.CreateMongoDbInstance(dbName, connectionString);
            List<string>? collections;
            try
            {
                collections = mongoHelper.TestConnection();
            }
            catch (System.Exception theseHands)
            {
                AddLog(LogMessage.Error($"MongoHelperConnector: connection test to db '{dbName}' on cluster '{cluster}' failed", theseHands));
                throw new System.InvalidOperationException($"MongoHelperConnector: connection test to db '{dbName}' on cluster '{cluster}' failed", theseHands);
            }

            if (collections == null)
            {
                // TestConnection already logged the full exception.
                AddLog(LogMessage.Error($"MongoHelperConnector: connection test to db '{dbName}' on cluster '{cluster}' returned no result"));
                throw new System.InvalidOperationException($"MongoHelperConnector: could not connect to db '{dbName}' on cluster '{cluster}'; see MongoHelper.GetLogs() for the cause");
            }

            mongoHelper.DbName = dbName;

            return mongoHelper;
        }

        /// <summary>
        /// Creates a new document in the specified collection.
        /// </summary>
        /// <typeparam name="T">The type of document to create.</typeparam>
        /// <param name="collectionName">The name of the collection.</param>
        /// <param name="document">The document to create.</param>
        /// <returns>A task representing the asynchronous operation.</returns>
        public Task CreateDocumentAsync<T>(string collectionName, T document)
        {
            return CreateDocumentAsync(collectionName, document, CancellationToken.None);
        }

        /// <summary>
        /// For if already constructed to get Database
        /// </summary>
        /// <param name="dbName"></param>
        /// <param name="connectionString"></param>
        /// <returns></returns>
        public IMongoDatabase CreateMongoDbInstance(string dbName, string connectionString)
        {
            MongoClient client = GetSharedClient(connectionString);
            IMongoDatabase db = client.GetDatabase(dbName);
            return db;
        }

        /// <summary>
        /// Deletes a document from the specified collection that matches the filter.
        /// </summary>
        /// <typeparam name="T">The type of document to delete.</typeparam>
        /// <param name="collectionName">The name of the collection.</param>
        /// <param name="filter">The filter to match documents for deletion.</param>
        /// <returns>The result of the delete operation.</returns>
        public Task<DeleteResult> DeleteDocumentAsync<T>(string collectionName, FilterDefinition<T> filter)
        {
            return DeleteDocumentAsync(collectionName, filter, CancellationToken.None);
        }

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
        public async Task<List<T>> GetAllDocumentsAsync<T>(string collectionName)
        {
            IMongoCollection<T> collection = (await CollectionAsync<T>(collectionName));
            return await collection.Find(x => true).ToListAsync();
        }

        /// <summary>
        /// Gets all document IDs from the specified collection WITHOUT loading full documents.
        /// This is the SAFE alternative to GetAllDocumentsAsync - use this when you need to
        /// iterate over all documents but don't need the full document data immediately.
        /// Uses projection to only fetch the _id field, preventing memory issues.
        /// </summary>
        /// <param name="collectionName">The name of the collection.</param>
        /// <returns>A list of all document IDs in the collection.</returns>
        public async Task<List<string>> GetAllDocumentIdsAsync(string collectionName)
        {
            IMongoCollection<MongoDB.Bson.BsonDocument> collection = await CollectionAsync<MongoDB.Bson.BsonDocument>(collectionName);
            ProjectionDefinition<MongoDB.Bson.BsonDocument> projection = Builders<MongoDB.Bson.BsonDocument>.Projection.Include("_id");
            List<MongoDB.Bson.BsonDocument> documents = await collection.Find(FilterDefinition<MongoDB.Bson.BsonDocument>.Empty)
                .Project(projection)
                .ToListAsync();
            return documents.ConvertAll(MongoPaging.IdAsString);
        }

        /// <summary>
        /// Gets one page of document IDs ordered by _id, without loading full documents.
        /// </summary>
        /// <param name="collectionName">The name of the collection.</param>
        /// <param name="skip">The number of ids to skip (0 or more).</param>
        /// <param name="limit">The maximum number of ids to return (1 or more).</param>
        /// <returns>The page of document IDs as strings.</returns>
        public async Task<List<string>> GetDocumentIdsPageAsync(string collectionName, int skip, int limit)
        {
            ValidatePage(skip, limit);
            IMongoCollection<MongoDB.Bson.BsonDocument> collection = await CollectionAsync<MongoDB.Bson.BsonDocument>(collectionName);
            ProjectionDefinition<MongoDB.Bson.BsonDocument> projection = Builders<MongoDB.Bson.BsonDocument>.Projection.Include("_id");
            SortDefinition<MongoDB.Bson.BsonDocument> sort = Builders<MongoDB.Bson.BsonDocument>.Sort.Ascending("_id");
            List<MongoDB.Bson.BsonDocument> documents = await collection.Find(FilterDefinition<MongoDB.Bson.BsonDocument>.Empty)
                .Sort(sort)
                .Skip(skip)
                .Limit(limit)
                .Project(projection)
                .ToListAsync();
            return documents.ConvertAll(MongoPaging.IdAsString);
        }

        /// <inheritdoc />
        public Task<PaginatedResponse<T>> GetPageAsync<T>(string collectionName, FilterDefinition<T> filter, SortDefinition<T>? sort, int page, int pageSize)
        {
            return GetPageAsync(collectionName, filter, sort, page, pageSize, System.Threading.CancellationToken.None);
        }

        /// <inheritdoc />
        public async Task<PaginatedResponse<T>> GetPageAsync<T>(string collectionName, FilterDefinition<T> filter, SortDefinition<T>? sort, int page, int pageSize, System.Threading.CancellationToken cancellationToken)
        {
            MongoPaging.ValidateAndGetSkip(page, pageSize);
            cancellationToken.ThrowIfCancellationRequested();
            return await MongoPaging.GetPageAsync(await CollectionAsync<T>(collectionName), filter, sort, page, pageSize, cancellationToken);
        }

        /// <inheritdoc />
        public Task<PaginatedResponse<string>> GetDocumentIdPageAsync(string collectionName, int page, int pageSize)
        {
            return GetDocumentIdPageAsync(collectionName, page, pageSize, System.Threading.CancellationToken.None);
        }

        /// <inheritdoc />
        public async Task<PaginatedResponse<string>> GetDocumentIdPageAsync(string collectionName, int page, int pageSize, System.Threading.CancellationToken cancellationToken)
        {
            MongoPaging.ValidateAndGetSkip(page, pageSize);
            cancellationToken.ThrowIfCancellationRequested();
            return await MongoPaging.GetDocumentIdPageAsync(await CollectionAsync<MongoDB.Bson.BsonDocument>(collectionName), page, pageSize, cancellationToken);
        }

        private static void ValidatePage(int skip, int limit)
        {
            if (skip < 0)
            {
                throw new System.ArgumentOutOfRangeException(nameof(skip), skip, "skip must be 0 or more");
            }
            if (limit <= 0)
            {
                throw new System.ArgumentOutOfRangeException(nameof(limit), limit, "limit must be 1 or more; a limit of 0 would read the whole collection");
            }
        }

        /// <summary>
        /// Gets documents from the specified collection that match the filter.
        /// </summary>
        /// <typeparam name="T">The type of documents to retrieve.</typeparam>
        /// <param name="collectionName">The name of the collection.</param>
        /// <param name="filter">The filter to match documents.</param>
        /// <returns>A list of matching documents.</returns>
        public async Task<List<T>> GetFilteredDocumentsAsync<T>(
                    string collectionName,
                    FilterDefinition<T> filter
                )
        {
            return await (await CollectionAsync<T>(collectionName)).Find(filter).ToListAsync();
        }

        /// <summary>
        /// Replaces a document in the specified collection that matches the filter.
        /// </summary>
        /// <typeparam name="T">The type of document to replace.</typeparam>
        /// <param name="collectionName">The name of the collection.</param>
        /// <param name="filter">The filter to match the document to replace.</param>
        /// <param name="document">The new document.</param>
        /// <returns>The result of the replace operation.</returns>
        public Task<ReplaceOneResult> ReplaceDocumentAsync<T>(
                    string collectionName,
                    FilterDefinition<T> filter,
                    T document
                )
        {
            return ReplaceDocumentAsync(collectionName, filter, document, CancellationToken.None);
        }

        /// <summary>
        /// Tests the connection to the database
        /// </summary>
        /// <returns>Will return a List of Collection Names if it worked otherwise returns null</returns>
        public List<string>? TestConnection()
        {
            try
            {
                List<string> collectionNames = Database.ListCollectionNames().ToList();
                return collectionNames;
            }
            catch (System.Exception e)
            {
                AddLog(LogMessage.Error($"TestConnection: was unable to connect to database '{DbName}'", e));
                return null;
            }
        }

        /// <summary>
        /// Updates a document in the specified collection that matches the filter.
        /// </summary>
        /// <typeparam name="T">The type of document to update.</typeparam>
        /// <param name="collectionName">The name of the collection.</param>
        /// <param name="filter">The filter to match the document to update.</param>
        /// <param name="document">The update definition.</param>
        /// <returns>The result of the update operation.</returns>
        public Task<UpdateResult> UpdateDocumentAsync<T>(
            string collectionName,
            FilterDefinition<T> filter,
            UpdateDefinition<T> document
        )
        {
            return UpdateDocumentAsync(collectionName, filter, document, CancellationToken.None);
        }

        // ---- Standard read queries (additive) ------------------------------

        /// <summary>
        /// Gets a single document by its <c>_id</c>. An ObjectId hex string is matched as an ObjectId;
        /// any other string is matched as-is, so this works for both ObjectId and string keys.
        /// </summary>
        /// <typeparam name="T">The type of document to retrieve.</typeparam>
        /// <param name="collectionName">The name of the collection.</param>
        /// <param name="id">The document's <c>_id</c> value.</param>
        /// <returns>The matching document, or the type default (null) if none matches.</returns>
        public async Task<T?> GetByIdAsync<T>(string collectionName, string id)
        {
            FilterDefinition<T> filter = ObjectId.TryParse(id, out ObjectId objectId)
                ? Builders<T>.Filter.Eq("_id", objectId)
                : Builders<T>.Filter.Eq("_id", id);
            return await (await CollectionAsync<T>(collectionName)).Find(filter).FirstOrDefaultAsync();
        }

        /// <summary>
        /// Gets the first document matching the filter, or the type default (null) if none matches.
        /// </summary>
        /// <typeparam name="T">The type of document to retrieve.</typeparam>
        /// <param name="collectionName">The name of the collection.</param>
        /// <param name="filter">The filter to match.</param>
        /// <returns>The first matching document, or null.</returns>
        public Task<T?> GetSingleAsync<T>(string collectionName, FilterDefinition<T> filter)
        {
            return GetSingleAsync(collectionName, filter, CancellationToken.None);
        }

        /// <summary>
        /// Counts documents matching the filter WITHOUT loading them. Pass
        /// <see cref="FilterDefinition{T}.Empty"/> to count the whole collection.
        /// </summary>
        /// <typeparam name="T">The type of document.</typeparam>
        /// <param name="collectionName">The name of the collection.</param>
        /// <param name="filter">The filter to match.</param>
        /// <returns>The number of matching documents.</returns>
        public Task<long> CountAsync<T>(string collectionName, FilterDefinition<T> filter)
        {
            return CountAsync(collectionName, filter, CancellationToken.None);
        }

        /// <summary>
        /// Returns true if at least one document matches the filter (stops at the first match).
        /// </summary>
        /// <typeparam name="T">The type of document.</typeparam>
        /// <param name="collectionName">The name of the collection.</param>
        /// <param name="filter">The filter to match.</param>
        /// <returns>True if any document matches; otherwise false.</returns>
        public Task<bool> ExistsAsync<T>(string collectionName, FilterDefinition<T> filter)
        {
            return ExistsAsync(collectionName, filter, CancellationToken.None);
        }

        /// <summary>
        /// Gets a page of documents matching the filter, applying an optional sort then skip/limit.
        /// </summary>
        /// <typeparam name="T">The type of documents to retrieve.</typeparam>
        /// <param name="collectionName">The name of the collection.</param>
        /// <param name="filter">The filter to match.</param>
        /// <param name="sort">The sort definition, or null for natural order.</param>
        /// <param name="skip">The number of documents to skip (offset).</param>
        /// <param name="limit">The maximum number of documents to return.</param>
        /// <returns>The page of matching documents.</returns>
        public async Task<List<T>> GetPagedAsync<T>(string collectionName, FilterDefinition<T> filter, SortDefinition<T>? sort, int skip, int limit)
        {
            ValidatePage(skip, limit);
            IFindFluent<T, T> find = (await CollectionAsync<T>(collectionName)).Find(filter);
            if (sort != null)
            {
                find = find.Sort(sort);
            }
            return await find.Skip(skip).Limit(limit).ToListAsync();
        }

        /// <summary>
        /// Gets documents matching the filter, projected to a smaller shape (fetch only needed fields).
        /// </summary>
        /// <typeparam name="T">The source document type.</typeparam>
        /// <typeparam name="TProjection">The projected result type.</typeparam>
        /// <param name="collectionName">The name of the collection.</param>
        /// <param name="filter">The filter to match.</param>
        /// <param name="projection">The projection definition.</param>
        /// <returns>The projected results.</returns>
        public async Task<List<TProjection>> GetProjectedAsync<T, TProjection>(string collectionName, FilterDefinition<T> filter, ProjectionDefinition<T, TProjection> projection)
        {
            return await (await CollectionAsync<T>(collectionName)).Find(filter).Project(projection).ToListAsync();
        }

        /// <inheritdoc />
        public Task<List<T>> GetFilteredDocumentsAsync<T>(string collectionName, FilterDefinition<T> filter, SortDefinition<T>? sort, int limit)
        {
            return GetFilteredDocumentsAsync(collectionName, filter, sort, limit, CancellationToken.None);
        }

        /// <inheritdoc />
        public async Task<T?> GetSingleAsync<T>(string collectionName, FilterDefinition<T> filter, Collation collation)
        {
            ArgumentNullException.ThrowIfNull(collation);
            return await (await CollectionAsync<T>(collectionName)).Find(filter, new FindOptions { Collation = collation }).FirstOrDefaultAsync();
        }

        /// <inheritdoc />
        public async Task<List<T>> GetFilteredDocumentsAsync<T>(string collectionName, FilterDefinition<T> filter, SortDefinition<T>? sort, int limit, Collation collation)
        {
            ArgumentNullException.ThrowIfNull(collation);
            ValidatePage(0, limit);
            IFindFluent<T, T> find = (await CollectionAsync<T>(collectionName)).Find(filter, new FindOptions { Collation = collation });
            if (sort != null)
            {
                find = find.Sort(sort);
            }
            return await find.Limit(limit).ToListAsync();
        }

        /// <inheritdoc />
        public async Task<long> CountAsync<T>(string collectionName, FilterDefinition<T> filter, Collation collation)
        {
            ArgumentNullException.ThrowIfNull(collation);
            return await (await CollectionAsync<T>(collectionName)).CountDocumentsAsync(filter, new CountOptions { Collation = collation });
        }

        /// <inheritdoc />
        public async Task<bool> ExistsAsync<T>(string collectionName, FilterDefinition<T> filter, Collation collation)
        {
            ArgumentNullException.ThrowIfNull(collation);
            long count = await (await CollectionAsync<T>(collectionName))
                .CountDocumentsAsync(filter, new CountOptions { Collation = collation, Limit = 1 });
            return count > 0;
        }

        /// <inheritdoc />
        public Task<List<TProjection>> GetProjectedAsync<T, TProjection>(string collectionName, FilterDefinition<T> filter, ProjectionDefinition<T, TProjection> projection, SortDefinition<T>? sort, int limit)
        {
            return GetProjectedAsync(collectionName, filter, projection, sort, limit, CancellationToken.None);
        }

        /// <inheritdoc />
        public async Task<BulkWriteSummary> BulkWriteAsync<T>(string collectionName, IEnumerable<WriteModel<T>> models, bool ordered = false)
        {
            if (models == null)
            {
                throw new ArgumentNullException(nameof(models));
            }
            IMongoCollection<T> collection = (await CollectionAsync<T>(collectionName));
            BulkWriteOptions options = new BulkWriteOptions { IsOrdered = ordered };
            BulkWriteSummary summary = BulkWriteSummary.Empty;
            List<BulkWriteFailure> failures = new List<BulkWriteFailure>();
            List<WriteModel<T>> unprocessed = new List<WriteModel<T>>();
            List<WriteModel<T>> batch = new List<WriteModel<T>>(MaxBulkWriteBatch);
            int offset = 0;
            int notAttempted = 0;
            bool stopped = false;
            foreach (WriteModel<T> model in models)
            {
                if (stopped)
                {
                    // Ordered and a batch failed: the rest are never sent, only counted.
                    notAttempted++;
                    continue;
                }
                if (model == null)
                {
                    throw new ArgumentException("models must not contain null", nameof(models));
                }
                batch.Add(model);
                if (batch.Count == MaxBulkWriteBatch)
                {
                    summary = await SendBatchAsync(collection, collectionName, batch, options, offset, summary, failures, unprocessed);
                    offset += batch.Count;
                    batch = new List<WriteModel<T>>(MaxBulkWriteBatch);
                    if (ordered && failures.Count > 0)
                    {
                        stopped = true;
                    }
                }
            }
            if (!stopped && batch.Count > 0)
            {
                summary = await SendBatchAsync(collection, collectionName, batch, options, offset, summary, failures, unprocessed);
            }
            if (failures.Count > 0)
            {
                throw new BulkWriteFailedException(collectionName, summary, failures, unprocessed.Count + notAttempted);
            }
            return summary;
        }

        /// <summary>Sends one batch. A bulk write error is logged and recorded (with its index in the whole list) and the
        /// applied part of the batch is still counted, so later batches can run.</summary>
        private static async Task<BulkWriteSummary> SendBatchAsync<T>(IMongoCollection<T> collection, string collectionName,
            List<WriteModel<T>> batch, BulkWriteOptions options, int offset, BulkWriteSummary summary, List<BulkWriteFailure> failures,
            List<WriteModel<T>> unprocessed)
        {
            try
            {
                return summary.Add(await collection.BulkWriteAsync(batch, options));
            }
            catch (MongoBulkWriteException<T> e)
            {
                AddLog(LogMessage.Warning($"BulkWriteAsync: {e.WriteErrors.Count} of {batch.Count} models failed in collection '{collectionName}' (batch starting at {offset})", e));
                foreach (BulkWriteError error in e.WriteErrors)
                {
                    failures.Add(new BulkWriteFailure(offset + error.Index, error.Code, error.Message));
                }
                if (e.WriteConcernError != null)
                {
                    failures.Add(new BulkWriteFailure(-1, e.WriteConcernError.Code, "write concern: " + e.WriteConcernError.Message));
                }
                // Ordered: the driver stops at the failing model; the rest of this batch is reported back as unprocessed.
                unprocessed.AddRange(e.UnprocessedRequests);
                return summary.Add(e.Result);
            }
        }

        /// <summary>
        /// Runs an aggregation pipeline on the collection and returns the results.
        /// </summary>
        /// <typeparam name="T">The source document type.</typeparam>
        /// <typeparam name="TResult">The pipeline result type.</typeparam>
        /// <param name="collectionName">The name of the collection.</param>
        /// <param name="pipeline">The aggregation pipeline.</param>
        /// <returns>The pipeline results.</returns>
        public Task<List<TResult>> AggregateAsync<T, TResult>(string collectionName, PipelineDefinition<T, TResult> pipeline)
        {
            return AggregateAsync(collectionName, pipeline, CancellationToken.None);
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
        public async Task<List<TField>> DistinctAsync<T, TField>(string collectionName, FieldDefinition<T, TField> field, FilterDefinition<T> filter)
        {
            return await (await (await CollectionAsync<T>(collectionName)).DistinctAsync(field, filter)).ToListAsync();
        }

        // ---- Standard write queries (additive) -----------------------------

        /// <summary>
        /// Inserts many documents in a single round trip.
        /// </summary>
        /// <typeparam name="T">The type of documents to insert.</typeparam>
        /// <param name="collectionName">The name of the collection.</param>
        /// <param name="documents">The documents to insert.</param>
        /// <returns>A task representing the asynchronous operation.</returns>
        public async Task CreateManyAsync<T>(string collectionName, IEnumerable<T> documents)
        {
            await (await CollectionAsync<T>(collectionName)).InsertManyAsync(documents);
        }

        /// <summary>
        /// Applies an update to EVERY document matching the filter.
        /// </summary>
        /// <typeparam name="T">The type of document to update.</typeparam>
        /// <param name="collectionName">The name of the collection.</param>
        /// <param name="filter">The filter to match documents to update.</param>
        /// <param name="update">The update definition.</param>
        /// <returns>The result of the update operation.</returns>
        public Task<UpdateResult> UpdateManyAsync<T>(string collectionName, FilterDefinition<T> filter, UpdateDefinition<T> update)
        {
            return UpdateManyAsync(collectionName, filter, update, CancellationToken.None);
        }

        /// <summary>
        /// Updates the single document matching the filter, inserting it if none exists (upsert).
        /// </summary>
        /// <typeparam name="T">The type of document.</typeparam>
        /// <param name="collectionName">The name of the collection.</param>
        /// <param name="filter">The filter to match the document.</param>
        /// <param name="update">The update definition (applied on both update and insert).</param>
        /// <returns>The result of the upsert operation.</returns>
        public Task<UpdateResult> UpsertAsync<T>(string collectionName, FilterDefinition<T> filter, UpdateDefinition<T> update)
        {
            return UpsertAsync(collectionName, filter, update, CancellationToken.None);
        }

        /// <summary>
        /// Deletes EVERY document matching the filter.
        /// </summary>
        /// <typeparam name="T">The type of document to delete.</typeparam>
        /// <param name="collectionName">The name of the collection.</param>
        /// <param name="filter">The filter to match documents for deletion.</param>
        /// <returns>The result of the delete operation.</returns>
        public Task<DeleteResult> DeleteManyAsync<T>(string collectionName, FilterDefinition<T> filter)
        {
            return DeleteManyAsync(collectionName, filter, CancellationToken.None);
        }

        /// <summary>
        /// Atomically finds one document matching the filter and applies an update, optionally
        /// upserting. Returns the document after the update by default.
        /// </summary>
        /// <typeparam name="T">The type of document.</typeparam>
        /// <param name="collectionName">The name of the collection.</param>
        /// <param name="filter">The filter to match the document.</param>
        /// <param name="update">The update definition.</param>
        /// <param name="returnUpdated">True to return the post-update document; false for the pre-update document.</param>
        /// <param name="upsert">True to insert the document when none matches.</param>
        /// <returns>The matched document (before or after the update), or null.</returns>
        public async Task<T?> FindOneAndUpdateAsync<T>(string collectionName, FilterDefinition<T> filter, UpdateDefinition<T> update, bool returnUpdated = true, bool upsert = false)
        {
            FindOneAndUpdateOptions<T> options = new FindOneAndUpdateOptions<T>
            {
                ReturnDocument = returnUpdated ? ReturnDocument.After : ReturnDocument.Before,
                IsUpsert = upsert
            };
            return await (await CollectionAsync<T>(collectionName)).FindOneAndUpdateAsync(filter, update, options);
        }

        /// <summary>
        /// Atomically finds one document matching the filter and deletes it, returning the deleted
        /// document (or the type default/null if none matched).
        /// </summary>
        /// <typeparam name="T">The type of document.</typeparam>
        /// <param name="collectionName">The name of the collection.</param>
        /// <param name="filter">The filter to match the document.</param>
        /// <returns>The deleted document, or null.</returns>
        public async Task<T?> FindOneAndDeleteAsync<T>(string collectionName, FilterDefinition<T> filter)
        {
            return await (await CollectionAsync<T>(collectionName)).FindOneAndDeleteAsync(filter);
        }

        // ---- Convenience: write-by-id (additive) ---------------------------

        /// <summary>
        /// Builds an <c>_id</c> equality filter using the same rule as <see cref="GetByIdAsync{T}"/>:
        /// an ObjectId hex string is matched as an ObjectId, any other string is matched as-is.
        /// </summary>
        private static FilterDefinition<T> IdFilter<T>(string id)
        {
            return ObjectId.TryParse(id, out ObjectId objectId)
                ? Builders<T>.Filter.Eq("_id", objectId)
                : Builders<T>.Filter.Eq("_id", id);
        }

        /// <summary>
        /// Replaces the document whose <c>_id</c> equals <paramref name="id"/> (ObjectId- or string-key safe).
        /// </summary>
        public async Task<ReplaceOneResult> ReplaceByIdAsync<T>(string collectionName, string id, T document)
        {
            return await (await CollectionAsync<T>(collectionName)).ReplaceOneAsync(IdFilter<T>(id), document);
        }

        /// <summary>
        /// Updates the document whose <c>_id</c> equals <paramref name="id"/> (ObjectId- or string-key safe).
        /// </summary>
        public async Task<UpdateResult> UpdateByIdAsync<T>(string collectionName, string id, UpdateDefinition<T> update)
        {
            return await (await CollectionAsync<T>(collectionName)).UpdateOneAsync(IdFilter<T>(id), update);
        }

        /// <summary>
        /// Deletes the document whose <c>_id</c> equals <paramref name="id"/> (ObjectId- or string-key safe).
        /// </summary>
        public async Task<DeleteResult> DeleteByIdAsync<T>(string collectionName, string id)
        {
            return await (await CollectionAsync<T>(collectionName)).DeleteOneAsync(IdFilter<T>(id));
        }

        // ---- Convenience: expression-predicate overloads (additive) --------

        /// <summary>
        /// Gets the first document matching the predicate, or the type default (null) if none matches.
        /// </summary>
        public async Task<T?> GetSingleAsync<T>(string collectionName, Expression<Func<T, bool>> predicate)
        {
            return await (await CollectionAsync<T>(collectionName)).Find(predicate).FirstOrDefaultAsync();
        }

        /// <summary>
        /// Gets documents matching the predicate.
        /// </summary>
        public async Task<List<T>> GetFilteredDocumentsAsync<T>(string collectionName, Expression<Func<T, bool>> predicate)
        {
            return await (await CollectionAsync<T>(collectionName)).Find(predicate).ToListAsync();
        }

        /// <summary>
        /// Deletes a single document matching the predicate.
        /// </summary>
        public async Task<DeleteResult> DeleteDocumentAsync<T>(string collectionName, Expression<Func<T, bool>> predicate)
        {
            return await (await CollectionAsync<T>(collectionName)).DeleteOneAsync(predicate);
        }

        /// <summary>
        /// Counts documents matching the predicate.
        /// </summary>
        public async Task<long> CountAsync<T>(string collectionName, Expression<Func<T, bool>> predicate)
        {
            return await (await CollectionAsync<T>(collectionName)).CountDocumentsAsync(predicate);
        }

        /// <summary>
        /// Returns true if at least one document matches the predicate (stops at the first match).
        /// </summary>
        public async Task<bool> ExistsAsync<T>(string collectionName, Expression<Func<T, bool>> predicate)
        {
            long count = await (await CollectionAsync<T>(collectionName))
                .CountDocumentsAsync(predicate, new CountOptions { Limit = 1 });
            return count > 0;
        }

        // ---- Index management (additive) -----------------------------------

        /// <summary>
        /// Ensures the index described by the spec exists on the collection. The index is created
        /// with the deterministic name from <see cref="MongoIndexSpec.ResolveName"/>, so calling this
        /// repeatedly with the same spec is idempotent (MongoDB treats creating an identical index
        /// as a no-op).
        /// </summary>
        /// <param name="collectionName">The name of the collection.</param>
        /// <param name="spec">The index specification.</param>
        /// <returns>A task representing the asynchronous operation.</returns>
        /// <exception cref="ArgumentException">Thrown when <paramref name="collectionName"/> is null or whitespace.</exception>
        /// <exception cref="ArgumentNullException">Thrown when <paramref name="spec"/> is null.</exception>
        public async Task EnsureIndexAsync(string collectionName, MongoIndexSpec spec)
        {
            if (string.IsNullOrWhiteSpace(collectionName))
            {
                throw new ArgumentException("Collection name is required.", nameof(collectionName));
            }
            if (spec == null)
            {
                throw new ArgumentNullException(nameof(spec));
            }

            IndexKeysDefinitionBuilder<BsonDocument> keysBuilder = Builders<BsonDocument>.IndexKeys;
            IndexKeysDefinition<BsonDocument>? keys = null;
            foreach (MongoIndexKey key in spec.Keys)
            {
                IndexKeysDefinition<BsonDocument> next = key.Descending
                    ? keysBuilder.Descending(key.Field)
                    : keysBuilder.Ascending(key.Field);
                keys = keys == null ? next : keysBuilder.Combine(keys, next);
            }

            CreateIndexOptions options = new CreateIndexOptions
            {
                Name = spec.ResolveName(),
                Unique = spec.Unique,
                ExpireAfter = spec.ExpireAfter
            };
            CreateIndexModel<BsonDocument> model = new CreateIndexModel<BsonDocument>(keys, options);
            IMongoCollection<BsonDocument> collection = await CollectionAsync<BsonDocument>(collectionName);
            await collection.Indexes.CreateOneAsync(model);
        }

        /// <summary>
        /// Ensures every index in the sequence exists on the collection.
        /// </summary>
        /// <param name="collectionName">The name of the collection.</param>
        /// <param name="specs">The index specifications.</param>
        /// <returns>A task representing the asynchronous operation.</returns>
        /// <exception cref="ArgumentNullException">Thrown when <paramref name="specs"/> is null.</exception>
        public async Task EnsureIndexesAsync(string collectionName, IEnumerable<MongoIndexSpec> specs)
        {
            if (specs == null)
            {
                throw new ArgumentNullException(nameof(specs));
            }
            foreach (MongoIndexSpec spec in specs)
            {
                await EnsureIndexAsync(collectionName, spec);
            }
        }

        // ---- Generic gateway operations (5.1.0): same bodies as the IMongoHelper defaults, but through CollectionAsync so
        // the durability policy (write concern) and the topology check apply to every one of them. ----------------------

        /// <inheritdoc/>
        public async Task<T?> FindOneAndUpdateAsync<T>(string collectionName, FilterDefinition<T> filter, UpdateDefinition<T> update, FindOneAndUpdateOptions<T, T> options, CancellationToken cancellationToken)
        {
            ArgumentNullException.ThrowIfNull(options);
            return await (await CollectionAsync<T>(collectionName, cancellationToken)).FindOneAndUpdateAsync(filter, update, options, cancellationToken);
        }

        /// <inheritdoc/>
        public async Task<T?> FindOneAndDeleteAsync<T>(string collectionName, FilterDefinition<T> filter, FindOneAndDeleteOptions<T, T> options, CancellationToken cancellationToken)
        {
            ArgumentNullException.ThrowIfNull(options);
            return await (await CollectionAsync<T>(collectionName, cancellationToken)).FindOneAndDeleteAsync(filter, options, cancellationToken);
        }

        /// <inheritdoc/>
        public async Task<long> CountUpToAsync<T>(string collectionName, FilterDefinition<T> filter, int limit, CancellationToken cancellationToken)
        {
            ArgumentOutOfRangeException.ThrowIfLessThan(limit, 1);
            return await (await CollectionAsync<T>(collectionName, cancellationToken)).CountDocumentsAsync(filter, new CountOptions { Limit = limit }, cancellationToken);
        }

        /// <inheritdoc/>
        public async Task<List<TResult>> AggregateAsync<T, TResult>(string collectionName, PipelineDefinition<T, TResult> pipeline, AggregateOptions options, CancellationToken cancellationToken)
        {
            ArgumentNullException.ThrowIfNull(options);
            IAsyncCursor<TResult> cursor = await (await CollectionAsync<T>(collectionName, cancellationToken)).AggregateAsync(pipeline, options, cancellationToken);
            return await cursor.ToListAsync(cancellationToken);
        }

        /// <inheritdoc/>
        public async Task<List<TProjection>> GetProjectedPagedAsync<T, TProjection>(string collectionName, FilterDefinition<T> filter, ProjectionDefinition<T, TProjection> projection, SortDefinition<T>? sort, int skip, int limit, CancellationToken cancellationToken)
        {
            ArgumentNullException.ThrowIfNull(projection);
            ValidatePage(skip, limit);
            IFindFluent<T, T> find = (await CollectionAsync<T>(collectionName, cancellationToken)).Find(filter);
            if (sort != null)
            {
                find = find.Sort(sort);
            }
            return await find.Skip(skip).Limit(limit).Project(projection).ToListAsync(cancellationToken);
        }

        /// <inheritdoc/>
        public async IAsyncEnumerable<T> StreamAsync<T>(string collectionName, FilterDefinition<T> filter, SortDefinition<T>? sort, int batchSize, [System.Runtime.CompilerServices.EnumeratorCancellation] CancellationToken cancellationToken)
        {
            IMongoCollection<T> collection = await CollectionAsync<T>(collectionName, cancellationToken);
            await foreach (T document in MongoStreaming.StreamAsync(collection, filter, sort, batchSize, cancellationToken))
            {
                yield return document;
            }
        }

        /// <inheritdoc/>
        public async IAsyncEnumerable<TProjection> StreamProjectedAsync<T, TProjection>(string collectionName, FilterDefinition<T> filter, ProjectionDefinition<T, TProjection> projection, SortDefinition<T>? sort, int batchSize, [System.Runtime.CompilerServices.EnumeratorCancellation] CancellationToken cancellationToken)
        {
            IMongoCollection<T> collection = await CollectionAsync<T>(collectionName, cancellationToken);
            await foreach (TProjection document in MongoStreaming.StreamProjectedAsync(collection, filter, projection, sort, batchSize, cancellationToken))
            {
                yield return document;
            }
        }

        /// <inheritdoc/>
        public async Task<bool> TryInsertAsync<T>(string collectionName, T document, MongoDurabilityPolicy durability, CancellationToken cancellationToken)
        {
            return await MongoGatewayOps.TryInsertAsync(await CollectionAsync<T>(collectionName, cancellationToken), document, durability, cancellationToken);
        }

        /// <inheritdoc/>
        public async Task<string> EnsureIndexRecreatingOnConflictAsync<T>(string collectionName, CreateIndexModel<T> model, CancellationToken cancellationToken)
        {
            return await MongoGatewayOps.EnsureIndexRecreatingAsync(await CollectionAsync<T>(collectionName, cancellationToken), model, cancellationToken);
        }

        /// <inheritdoc/>
        public async Task<List<string>> EnsureIndexesRecreatingOnConflictAsync<T>(string collectionName, IEnumerable<CreateIndexModel<T>> models, CancellationToken cancellationToken)
        {
            return await MongoGatewayOps.EnsureIndexesRecreatingAsync(await CollectionAsync<T>(collectionName, cancellationToken), models, cancellationToken);
        }

        /// <inheritdoc/>
        public async Task<UpdateResult> UpdateDocumentAsync<T>(string collectionName, FilterDefinition<T> filter, UpdateDefinition<T> updateDefinition, MongoDurabilityPolicy durability, CancellationToken cancellationToken)
        {
            return await MongoGatewayOps.WithPolicy(await CollectionAsync<T>(collectionName, cancellationToken), durability).UpdateOneAsync(filter, updateDefinition, cancellationToken: cancellationToken);
        }

        /// <inheritdoc/>
        public async Task<UpdateResult> UpdateManyAsync<T>(string collectionName, FilterDefinition<T> filter, UpdateDefinition<T> update, MongoDurabilityPolicy durability, CancellationToken cancellationToken)
        {
            return await MongoGatewayOps.WithPolicy(await CollectionAsync<T>(collectionName, cancellationToken), durability).UpdateManyAsync(filter, update, cancellationToken: cancellationToken);
        }

        /// <inheritdoc/>
        public async Task<UpdateResult> UpsertAsync<T>(string collectionName, FilterDefinition<T> filter, UpdateDefinition<T> update, MongoDurabilityPolicy durability, CancellationToken cancellationToken)
        {
            return await MongoGatewayOps.WithPolicy(await CollectionAsync<T>(collectionName, cancellationToken), durability).UpdateOneAsync(filter, update, new UpdateOptions { IsUpsert = true }, cancellationToken);
        }

        /// <inheritdoc/>
        public async Task<T?> FindOneAndUpdateAsync<T>(string collectionName, FilterDefinition<T> filter, UpdateDefinition<T> update, FindOneAndUpdateOptions<T, T> options, MongoDurabilityPolicy durability, CancellationToken cancellationToken)
        {
            ArgumentNullException.ThrowIfNull(options);
            return await MongoGatewayOps.WithPolicy(await CollectionAsync<T>(collectionName, cancellationToken), durability).FindOneAndUpdateAsync(filter, update, options, cancellationToken);
        }

        /// <inheritdoc/>
        public async Task<DeleteResult> DeleteDocumentAsync<T>(string collectionName, FilterDefinition<T> filter, MongoDurabilityPolicy durability, CancellationToken cancellationToken)
        {
            return await MongoGatewayOps.WithPolicy(await CollectionAsync<T>(collectionName, cancellationToken), durability).DeleteOneAsync(filter, cancellationToken);
        }

        /// <inheritdoc/>
        public async Task<DeleteResult> DeleteManyAsync<T>(string collectionName, FilterDefinition<T> filter, MongoDurabilityPolicy durability, CancellationToken cancellationToken)
        {
            return await MongoGatewayOps.WithPolicy(await CollectionAsync<T>(collectionName, cancellationToken), durability).DeleteManyAsync(filter, cancellationToken);
        }

        /// <inheritdoc/>
        public async Task<bool> CreateCollectionAsync(string collectionName, MongoBlockCompressor compressor, CancellationToken cancellationToken)
        {
            if (Durability.NeedsTopology)
            {
                await ValidateAsync(cancellationToken);
            }
            return await MongoGatewayOps.CreateCollectionIfMissingAsync(Database, collectionName, compressor, cancellationToken);
        }

        /// <inheritdoc/>
        public async Task<string> EnsureIndexAsync<T>(string collectionName, CreateIndexModel<T> model, CancellationToken cancellationToken)
        {
            ArgumentNullException.ThrowIfNull(model);
            return await (await CollectionAsync<T>(collectionName, cancellationToken)).Indexes.CreateOneAsync(model, cancellationToken: cancellationToken);
        }

        /// <inheritdoc/>
        public async Task<List<string>> EnsureIndexesAsync<T>(string collectionName, IEnumerable<CreateIndexModel<T>> models, CancellationToken cancellationToken)
        {
            ArgumentNullException.ThrowIfNull(models);
            List<CreateIndexModel<T>> list = new List<CreateIndexModel<T>>(models);
            if (list.Count == 0)
            {
                return new List<string>();
            }
            IEnumerable<string> names = await (await CollectionAsync<T>(collectionName, cancellationToken)).Indexes.CreateManyAsync(list, cancellationToken: cancellationToken);
            return new List<string>(names);
        }

        /// <inheritdoc/>
        public async Task DropIndexAsync(string collectionName, string indexName, CancellationToken cancellationToken)
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(indexName);
            await (await CollectionAsync<BsonDocument>(collectionName, cancellationToken)).Indexes.DropOneAsync(indexName, cancellationToken);
        }

        /// <inheritdoc/>
        public async Task<bool> DropIndexIfExistsAsync(string collectionName, string indexName, CancellationToken cancellationToken)
        {
            return await MongoGatewayOps.DropIndexIfExistsAsync(await CollectionAsync<BsonDocument>(collectionName, cancellationToken), indexName, cancellationToken);
        }

        /// <inheritdoc/>
        public async Task<bool> CollectionExistsAsync(string collectionName, CancellationToken cancellationToken)
        {
            if (Durability.NeedsTopology)
            {
                await ValidateAsync(cancellationToken);
            }
            return await MongoGatewayOps.CollectionExistsAsync(Database, collectionName, cancellationToken);
        }

        /// <inheritdoc/>
        public async Task<ReplaceOneResult> ReplaceDocumentAsync<T>(string collectionName, FilterDefinition<T> filter, T document, bool isUpsert, CancellationToken cancellationToken)
        {
            return await (await CollectionAsync<T>(collectionName, cancellationToken)).ReplaceOneAsync(filter, document, new ReplaceOptions { IsUpsert = isUpsert }, cancellationToken);
        }

        /// <inheritdoc/>
        public async Task<List<TField>> DistinctAsync<T, TField>(string collectionName, FieldDefinition<T, TField> field, FilterDefinition<T> filter, CancellationToken cancellationToken)
        {
            IAsyncCursor<TField> cursor = await (await CollectionAsync<T>(collectionName, cancellationToken)).DistinctAsync(field, filter, cancellationToken: cancellationToken);
            return await cursor.ToListAsync(cancellationToken);
        }

        /// <inheritdoc/>
        public async Task<T?> GetSingleAsync<T>(string collectionName, FilterDefinition<T> filter, CancellationToken cancellationToken)
        {
            return await (await CollectionAsync<T>(collectionName, cancellationToken)).Find(filter).FirstOrDefaultAsync(cancellationToken);
        }

        /// <inheritdoc/>
        public async Task<List<T>> GetFilteredDocumentsAsync<T>(string collectionName, FilterDefinition<T> filter, SortDefinition<T>? sort, int limit, CancellationToken cancellationToken)
        {
            ValidatePage(0, limit);
            IFindFluent<T, T> find = (await CollectionAsync<T>(collectionName, cancellationToken)).Find(filter);
            if (sort != null)
            {
                find = find.Sort(sort);
            }
            return await find.Limit(limit).ToListAsync(cancellationToken);
        }

        /// <inheritdoc/>
        public async Task<List<TProjection>> GetProjectedAsync<T, TProjection>(string collectionName, FilterDefinition<T> filter, ProjectionDefinition<T, TProjection> projection, SortDefinition<T>? sort, int limit, CancellationToken cancellationToken)
        {
            ArgumentNullException.ThrowIfNull(projection);
            ValidatePage(0, limit);
            IFindFluent<T, T> find = (await CollectionAsync<T>(collectionName, cancellationToken)).Find(filter);
            if (sort != null)
            {
                find = find.Sort(sort);
            }
            return await find.Limit(limit).Project(projection).ToListAsync(cancellationToken);
        }

        /// <inheritdoc/>
        public async Task<long> CountAsync<T>(string collectionName, FilterDefinition<T> filter, CancellationToken cancellationToken)
        {
            return await (await CollectionAsync<T>(collectionName, cancellationToken)).CountDocumentsAsync(filter, cancellationToken: cancellationToken);
        }

        /// <inheritdoc/>
        public async Task<bool> ExistsAsync<T>(string collectionName, FilterDefinition<T> filter, CancellationToken cancellationToken)
        {
            long count = await (await CollectionAsync<T>(collectionName, cancellationToken)).CountDocumentsAsync(filter, new CountOptions { Limit = 1 }, cancellationToken);
            return count > 0;
        }

        /// <inheritdoc/>
        public async Task<List<TResult>> AggregateAsync<T, TResult>(string collectionName, PipelineDefinition<T, TResult> pipeline, CancellationToken cancellationToken)
        {
            IAsyncCursor<TResult> cursor = await (await CollectionAsync<T>(collectionName, cancellationToken)).AggregateAsync(pipeline, cancellationToken: cancellationToken);
            return await cursor.ToListAsync(cancellationToken);
        }

        /// <inheritdoc/>
        public async Task CreateDocumentAsync<T>(string collectionName, T document, CancellationToken cancellationToken)
        {
            await (await CollectionAsync<T>(collectionName, cancellationToken)).InsertOneAsync(document, cancellationToken: cancellationToken);
        }

        /// <inheritdoc/>
        public async Task<UpdateResult> UpdateDocumentAsync<T>(string collectionName, FilterDefinition<T> filter, UpdateDefinition<T> updateDefinition, CancellationToken cancellationToken)
        {
            return await (await CollectionAsync<T>(collectionName, cancellationToken)).UpdateOneAsync(filter, updateDefinition, cancellationToken: cancellationToken);
        }

        /// <inheritdoc/>
        public async Task<UpdateResult> UpdateManyAsync<T>(string collectionName, FilterDefinition<T> filter, UpdateDefinition<T> update, CancellationToken cancellationToken)
        {
            return await (await CollectionAsync<T>(collectionName, cancellationToken)).UpdateManyAsync(filter, update, cancellationToken: cancellationToken);
        }

        /// <inheritdoc/>
        public async Task<UpdateResult> UpsertAsync<T>(string collectionName, FilterDefinition<T> filter, UpdateDefinition<T> update, CancellationToken cancellationToken)
        {
            return await (await CollectionAsync<T>(collectionName, cancellationToken)).UpdateOneAsync(filter, update, new UpdateOptions { IsUpsert = true }, cancellationToken);
        }

        /// <inheritdoc/>
        public async Task<ReplaceOneResult> ReplaceDocumentAsync<T>(string collectionName, FilterDefinition<T> filter, T document, CancellationToken cancellationToken)
        {
            return await (await CollectionAsync<T>(collectionName, cancellationToken)).ReplaceOneAsync(filter, document, cancellationToken: cancellationToken);
        }

        /// <inheritdoc/>
        public async Task<DeleteResult> DeleteDocumentAsync<T>(string collectionName, FilterDefinition<T> filter, CancellationToken cancellationToken)
        {
            return await (await CollectionAsync<T>(collectionName, cancellationToken)).DeleteOneAsync(filter, cancellationToken);
        }

        /// <inheritdoc/>
        public async Task<DeleteResult> DeleteManyAsync<T>(string collectionName, FilterDefinition<T> filter, CancellationToken cancellationToken)
        {
            return await (await CollectionAsync<T>(collectionName, cancellationToken)).DeleteManyAsync(filter, cancellationToken);
        }

        /// <summary>
        /// Adds a log message to the MongoDB operation logs. The buffer keeps at most <see cref="MaxBufferedLogs"/>
        /// messages (oldest dropped first); every message also reaches <see cref="LogMessage.LogAdded"/> when created.
        /// </summary>
        /// <param name="logMessage">The log message to add.</param>
        protected static void AddLog(LogMessage logMessage)
        {
            mongoLogs.Enqueue(logMessage);
            while (mongoLogs.Count > MaxBufferedLogs && mongoLogs.TryDequeue(out _))
            {
            }
            LogAdded?.Invoke(null, new LogMessageEventArgs(logMessage));
        }

        /// <summary>
        /// Gets a typed collection handle with this helper's durability and read options applied: the collection's
        /// policy (see <see cref="MongoDurabilityOptions.PolicyFor"/>) through <c>WithWriteConcern</c> and the read
        /// preference through <c>WithReadPreference</c>. With no options the plain driver handle is returned.
        /// Use it with the session passed to <see cref="RunInTransactionAsync{TResult}"/>. It does not run topology
        /// validation; call <see cref="ValidateAsync"/> first when the options need it.
        /// </summary>
        /// <typeparam name="T">The type of documents in the collection.</typeparam>
        /// <param name="collectionName">The name of the collection.</param>
        /// <returns>The MongoDB collection.</returns>
        public IMongoCollection<T> GetCollection<T>(string collectionName)
        {
            IMongoCollection<T> collection = Database.GetCollection<T>(collectionName);
            MongoDurabilityPolicy policy = Durability.PolicyFor(collectionName);
            if (!policy.IsDefault)
            {
                collection = collection.WithWriteConcern(policy.ApplyTo(collection.Settings.WriteConcern));
            }
            if (ReadOptions != null)
            {
                collection = collection.WithReadPreference(ReadOptions.ReadPreference);
            }
            return collection;
        }

        /// <summary>Validates the topology first when the options need it, then returns <see cref="GetCollection{T}"/>.</summary>
        private async Task<IMongoCollection<T>> CollectionAsync<T>(string collectionName, CancellationToken cancellationToken = default)
        {
            if (Durability.NeedsTopology)
            {
                await ValidateAsync(cancellationToken);
            }
            return GetCollection<T>(collectionName);
        }

        /// <summary>
        /// Runs <c>hello</c> once (cached) to detect the topology, then enforces the options: a standalone server with
        /// <see cref="MongoTransactionMode.Required"/> or any <see cref="MongoWriteConcernMode.Majority"/> policy throws.
        /// Settings are never silently downgraded. Called automatically on first use when the options need it.
        /// </summary>
        /// <param name="cancellationToken">Cancels the <c>hello</c> call.</param>
        /// <returns>The detected topology.</returns>
        /// <exception cref="InvalidOperationException">The options need a replica set or sharded cluster and the server is standalone.</exception>
        public async Task<MongoTopologyKind> ValidateAsync(CancellationToken cancellationToken = default)
        {
            if (DetectedTopology == MongoTopologyKind.Unknown)
            {
                await _topologyLock.WaitAsync(cancellationToken);
                try
                {
                    if (DetectedTopology == MongoTopologyKind.Unknown)
                    {
                        DetectedTopology = await DetectTopologyAsync(cancellationToken);
                    }
                }
                finally
                {
                    _topologyLock.Release();
                }
            }
            EnforceTopology(DetectedTopology);
            return DetectedTopology;
        }

        private async Task<MongoTopologyKind> DetectTopologyAsync(CancellationToken cancellationToken)
        {
            BsonDocument reply;
            try
            {
                Command<BsonDocument> hello = new BsonDocumentCommand<BsonDocument>(new BsonDocument("hello", 1));
                reply = await Database.RunCommandAsync(hello, null, cancellationToken);
            }
            catch (OperationCanceledException)
            {
                throw;
            }
            catch (Exception theseHands)
            {
                AddLog(LogMessage.Error($"MongoHelper.ValidateAsync: hello on db '{DbName}' failed", theseHands));
                throw;
            }
            if (reply.Contains("setName"))
            {
                return MongoTopologyKind.ReplicaSet;
            }
            if (reply.Contains("msg") && reply["msg"].IsString && string.Equals(reply["msg"].AsString, "isdbgrid", StringComparison.Ordinal))
            {
                return MongoTopologyKind.Sharded;
            }
            return MongoTopologyKind.Standalone;
        }

        private void EnforceTopology(MongoTopologyKind kind)
        {
            if (kind != MongoTopologyKind.Standalone)
            {
                return;
            }
            if (Durability.Transactions == MongoTransactionMode.Required)
            {
                string message = $"MongoHelper: Transactions=Required but db '{DbName}' is on a standalone server (hello has no setName). "
                    + "Transactions need a replica set or sharded cluster; run a replica set (a single-node one works) or use Auto/Off.";
                AddLog(LogMessage.Error(message));
                throw new InvalidOperationException(message);
            }
            if (Durability.UsesMajority)
            {
                string message = $"MongoHelper: WriteConcern=Majority but db '{DbName}' is on a standalone server (hello has no setName). "
                    + "Majority acknowledgement needs a replica set or sharded cluster; run a replica set or use W1/Default.";
                AddLog(LogMessage.Error(message));
                throw new InvalidOperationException(message);
            }
        }

        /// <summary>
        /// The transaction mode actually used: <see cref="MongoTransactionMode.Off"/> or <see cref="MongoTransactionMode.Required"/>.
        /// Auto resolves after <see cref="ValidateAsync"/> (Off on a standalone, Required on a replica set or sharded
        /// cluster); before that it reads <see cref="MongoTransactionMode.Auto"/>.
        /// </summary>
        public MongoTransactionMode EffectiveTransactionMode
        {
            get
            {
                if (Durability.Transactions != MongoTransactionMode.Auto)
                {
                    return Durability.Transactions;
                }
                if (DetectedTopology == MongoTopologyKind.Unknown)
                {
                    return MongoTransactionMode.Auto;
                }
                return DetectedTopology == MongoTopologyKind.Standalone ? MongoTransactionMode.Off : MongoTransactionMode.Required;
            }
        }

        /// <summary>Runs <paramref name="callback"/> under the transaction mode; see <see cref="RunInTransactionAsync{TResult}"/>.</summary>
        /// <param name="callback">The work; the session is null when no transaction is used.</param>
        /// <param name="cancellationToken">Cancels validation, session start and the transaction.</param>
        /// <returns>A task that completes when the work (and commit) is done.</returns>
        public async Task RunInTransactionAsync(Func<IClientSessionHandle?, Task> callback, CancellationToken cancellationToken = default)
        {
            if (callback == null)
            {
                throw new ArgumentNullException(nameof(callback));
            }
            await RunInTransactionAsync<bool>(async session =>
            {
                await callback(session);
                return true;
            }, cancellationToken);
        }

        /// <summary>
        /// Runs <paramref name="callback"/> under the transaction mode. Off: no session, the callback gets null.
        /// Auto on a standalone: same as Off (there are no transactions to use). Required, or Auto on a replica set
        /// or sharded cluster: a session is started and the callback runs inside <c>WithTransactionAsync</c> (the
        /// driver retries transient errors and commits). Pass the session to every operation that must be in the
        /// transaction; the session is null when no transaction is used, so branch on it:
        /// <code>
        /// IMongoCollection&lt;T&gt; c = helper.GetCollection&lt;T&gt;(name);
        /// if (session == null) { await c.InsertOneAsync(doc); }
        /// else { await c.InsertOneAsync(session, doc); }
        /// </code>
        /// Inside a transaction the driver ignores per-collection write concerns and commits with the transaction's
        /// write concern, so the transaction is started with the strictest policy configured anywhere (global or any
        /// <see cref="MongoDurabilityOptions.ForCollections"/> override, for example
        /// <see cref="MongoDurabilityPolicy.MoneyWrites"/>), with read concern majority when that policy is majority,
        /// and read preference primary. With no policy configured the driver's default transaction options apply.
        /// A majority policy on a standalone server throws during validation, never weakens.
        /// </summary>
        /// <typeparam name="TResult">The callback result.</typeparam>
        /// <param name="callback">The work; the session is null when no transaction is used.</param>
        /// <param name="cancellationToken">Cancels validation, session start and the transaction.</param>
        /// <returns>The callback result.</returns>
        /// <exception cref="InvalidOperationException">Required (or majority) on a standalone server.</exception>
        public async Task<TResult> RunInTransactionAsync<TResult>(Func<IClientSessionHandle?, Task<TResult>> callback, CancellationToken cancellationToken = default)
        {
            if (callback == null)
            {
                throw new ArgumentNullException(nameof(callback));
            }
            if (Durability.Transactions == MongoTransactionMode.Off)
            {
                return await callback(null);
            }
            MongoTopologyKind kind = await ValidateAsync(cancellationToken);
            if (Durability.Transactions == MongoTransactionMode.Auto && kind == MongoTopologyKind.Standalone)
            {
                return await callback(null);
            }
            using (IClientSessionHandle session = await Database.Client.StartSessionAsync(null, cancellationToken))
            {
                return await session.WithTransactionAsync((s, token) => callback(s), BuildTransactionOptions(), cancellationToken);
            }
        }

        /// <summary>
        /// The transaction options for <see cref="RunInTransactionAsync{TResult}"/>: null when no policy is configured
        /// (driver defaults), otherwise the strictest configured policy's write concern, read concern majority for a
        /// majority policy, and read preference primary. The policy layers on the database's configured write concern, so a
        /// connection-string wtimeout is kept. Public so code that starts its own session can use the same options.
        /// </summary>
        /// <returns>The options, or null for driver defaults.</returns>
        public TransactionOptions? BuildTransactionOptions()
        {
            MongoDurabilityPolicy policy = Durability.StrictestPolicy;
            if (policy.IsDefault)
            {
                return null;
            }
            ReadConcern? readConcern = policy.WriteConcern == MongoWriteConcernMode.Majority ? ReadConcern.Majority : null;
            return new TransactionOptions(
                readConcern: readConcern,
                readPreference: ReadPreference.Primary,
                writeConcern: policy.ApplyTo(Database.Settings.WriteConcern));
        }
    }
}
