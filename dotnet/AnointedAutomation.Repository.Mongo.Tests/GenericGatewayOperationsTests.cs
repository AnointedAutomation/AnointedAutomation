// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

// Integration tests (EphemeralMongo) for the generic gateway operations added to IMongoHelper in 5.1.0: sorted and
// projected find-and-modify, count with a limit, aggregate options, projected skip windows, streaming, typed indexes and
// the cancellation overloads. Each test uses its own collection so the shared server stays isolated.

using MongoDB.Bson;
using MongoDB.Driver;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Xunit;

namespace AnointedAutomation.Repository.Mongo.Tests
{
    public class GenericGatewayOperationsTests : IClassFixture<MongoServerFixture>
    {
        private readonly IMongoHelper _helper;

        public GenericGatewayOperationsTests(MongoServerFixture fixture)
        {
            _helper = fixture.Helper;
        }

        [Fact]
        public async Task Aggregate_NullOptions_Throws()
        {
            PipelineDefinition<TestDoc, TestDoc> pipeline = new EmptyPipelineDefinition<TestDoc>().Match(Builders<TestDoc>.Filter.Empty);

            await Assert.ThrowsAsync<ArgumentNullException>(() => _helper.AggregateAsync(NewCollection(), pipeline, NullArgument.Of<AggregateOptions>(), CancellationToken.None));
        }

        [Fact]
        public async Task Aggregate_WithAllowDiskUseOptions_ReturnsResults()
        {
            string coll = await SeedAsync(Doc("a", 1), Doc("b", 2), Doc("c", 3));
            PipelineDefinition<TestDoc, TestDoc> pipeline = new EmptyPipelineDefinition<TestDoc>().Match(Builders<TestDoc>.Filter.Gte(d => d.Value, 2));

            List<TestDoc> result = await _helper.AggregateAsync(coll, pipeline, new AggregateOptions { AllowDiskUse = true }, CancellationToken.None);

            Assert.Equal(2, result.Count);
        }

        [Fact]
        public async Task CountUpTo_LimitBelowOne_Throws()
        {
            await Assert.ThrowsAsync<ArgumentOutOfRangeException>(() => _helper.CountUpToAsync(NewCollection(), Builders<TestDoc>.Filter.Empty, 0, CancellationToken.None));
        }

        // ---- Count with a limit, aggregate options, projected window ----

        [Fact]
        public async Task CountUpTo_StopsAtTheLimit()
        {
            string coll = await SeedAsync(Doc("a", 1), Doc("b", 2), Doc("c", 3), Doc("d", 4));

            long capped = await _helper.CountUpToAsync(coll, Builders<TestDoc>.Filter.Empty, 2, CancellationToken.None);
            long all = await _helper.CountUpToAsync(coll, Builders<TestDoc>.Filter.Empty, 10, CancellationToken.None);

            Assert.Equal(2, capped);
            Assert.Equal(4, all);
        }

        [Fact]
        public async Task CreateDocument_DuplicateKey_SurfacesTheDriverWriteException()
        {
            string coll = NewCollection();
            TestDoc doc = Doc("a", 1);
            await _helper.CreateDocumentAsync(coll, doc, CancellationToken.None);

            MongoWriteException error = await Assert.ThrowsAsync<MongoWriteException>(() => _helper.CreateDocumentAsync(coll, doc, CancellationToken.None));

            Assert.Equal(ServerErrorCategory.DuplicateKey, error.WriteError.Category);
        }

        [Fact]
        public async Task EnsureIndexes_EmptySequence_MakesNoCallAndReturnsEmpty()
        {
            string coll = NewCollection();

            List<string> names = await _helper.EnsureIndexesAsync(coll, Array.Empty<CreateIndexModel<TestDoc>>(), CancellationToken.None);

            Assert.Empty(names);
        }

        [Fact]
        public async Task EnsureIndex_NullModelOrBlankDropName_Throws()
        {
            await Assert.ThrowsAsync<ArgumentNullException>(() => _helper.EnsureIndexAsync(NewCollection(), NullArgument.Of<CreateIndexModel<TestDoc>>(), CancellationToken.None));
            await Assert.ThrowsAsync<ArgumentNullException>(() => _helper.EnsureIndexesAsync(NewCollection(), NullArgument.Of<IEnumerable<CreateIndexModel<TestDoc>>>(), CancellationToken.None));
            await Assert.ThrowsAnyAsync<ArgumentException>(() => _helper.DropIndexAsync(NewCollection(), " ", CancellationToken.None));
        }

        [Fact]
        public async Task EnsureIndex_SameNameDifferentSpec_ThrowsConflict_ThenDropAndRecreateWorks()
        {
            string coll = NewCollection();
            CreateIndexModel<TestDoc> original = new CreateIndexModel<TestDoc>(Builders<TestDoc>.IndexKeys.Ascending(d => d.Name), new CreateIndexOptions { Name = "by_name" });
            CreateIndexModel<TestDoc> changed = new CreateIndexModel<TestDoc>(Builders<TestDoc>.IndexKeys.Ascending(d => d.Name), new CreateIndexOptions { Name = "by_name", Unique = true });
            await _helper.EnsureIndexAsync(coll, original, CancellationToken.None);

            MongoCommandException conflict = await Assert.ThrowsAsync<MongoCommandException>(() => _helper.EnsureIndexAsync(coll, changed, CancellationToken.None));
            await _helper.DropIndexAsync(coll, "by_name", CancellationToken.None);
            await _helper.EnsureIndexAsync(coll, changed, CancellationToken.None);

            Assert.Contains("Conflict", conflict.CodeName);
            Assert.True((await IndexesAsync(coll)).Single(i => string.Equals(i["name"].AsString, "by_name", StringComparison.Ordinal))["unique"].AsBoolean);
        }

        [Fact]
        public async Task EnsureIndex_SameSpecTwice_IsIdempotent()
        {
            string coll = NewCollection();
            CreateIndexModel<TestDoc> model = new CreateIndexModel<TestDoc>(Builders<TestDoc>.IndexKeys.Ascending(d => d.Name), new CreateIndexOptions { Name = "name_1" });

            await _helper.EnsureIndexAsync(coll, model, CancellationToken.None);
            await _helper.EnsureIndexAsync(coll, model, CancellationToken.None);

            Assert.Single(await IndexesAsync(coll), i => string.Equals(i["name"].AsString, "name_1", StringComparison.Ordinal));
        }

        [Fact]
        public async Task EnsureIndex_TypedSparseAndPartial_AreCreatedWithTheirOptions()
        {
            string coll = NewCollection();
            CreateIndexModel<TestDoc> sparse = new CreateIndexModel<TestDoc>(Builders<TestDoc>.IndexKeys.Ascending(d => d.Name), new CreateIndexOptions { Name = "name_sparse", Sparse = true });
            CreateIndexModel<TestDoc> partial = new CreateIndexModel<TestDoc>(Builders<TestDoc>.IndexKeys.Ascending(d => d.Value),
                new CreateIndexOptions<TestDoc> { Name = "value_partial", PartialFilterExpression = Builders<TestDoc>.Filter.Gt(d => d.Value, 0) });

            string first = await _helper.EnsureIndexAsync(coll, sparse, CancellationToken.None);
            List<string> rest = await _helper.EnsureIndexesAsync(coll, new[] { partial }, CancellationToken.None);

            Assert.Equal("name_sparse", first);
            Assert.Equal(new List<string> { "value_partial" }, rest);
            List<BsonDocument> indexes = await IndexesAsync(coll);
            Assert.True(indexes.Single(i => string.Equals(i["name"].AsString, "name_sparse", StringComparison.Ordinal))["sparse"].AsBoolean);
            Assert.True(indexes.Single(i => string.Equals(i["name"].AsString, "value_partial", StringComparison.Ordinal)).Contains("partialFilterExpression"));
        }

        [Fact]
        public async Task FindOneAndDelete_NullOptions_Throws()
        {
            await Assert.ThrowsAsync<ArgumentNullException>(() => _helper.FindOneAndDeleteAsync(NewCollection(), Builders<TestDoc>.Filter.Empty,
                NullArgument.Of<FindOneAndDeleteOptions<TestDoc, TestDoc>>(), CancellationToken.None));
        }

        [Fact]
        public async Task FindOneAndDelete_WithSort_DeletesTheHighestSortKey()
        {
            string coll = await SeedAsync(Doc("a", 1), Doc("b", 2), Doc("c", 3));
            FindOneAndDeleteOptions<TestDoc, TestDoc> options = new FindOneAndDeleteOptions<TestDoc, TestDoc>
            {
                Sort = Builders<TestDoc>.Sort.Descending(d => d.Value)
            };

            TestDoc? deleted = await _helper.FindOneAndDeleteAsync(coll, Builders<TestDoc>.Filter.Empty, options, CancellationToken.None);

            Assert.NotNull(deleted);
            Assert.Equal(3, deleted.Value);
            Assert.Equal(2, await _helper.CountAsync(coll, Builders<TestDoc>.Filter.Empty));
        }

        [Fact]
        public async Task FindOneAndUpdate_CancelledToken_ThrowsOperationCanceled()
        {
            string coll = await SeedAsync(Doc("a", 1));

            await Assert.ThrowsAnyAsync<OperationCanceledException>(() => _helper.FindOneAndUpdateAsync(coll, Builders<TestDoc>.Filter.Empty,
                Builders<TestDoc>.Update.Set(d => d.Value, 2), new FindOneAndUpdateOptions<TestDoc, TestDoc>(), Cancelled()));
        }

        [Fact]
        public async Task FindOneAndUpdate_NothingMatches_ReturnsNullAndUpsertCreates()
        {
            string coll = NewCollection();
            FindOneAndUpdateOptions<TestDoc, TestDoc> plain = new FindOneAndUpdateOptions<TestDoc, TestDoc>();
            FindOneAndUpdateOptions<TestDoc, TestDoc> upsert = new FindOneAndUpdateOptions<TestDoc, TestDoc> { IsUpsert = true, ReturnDocument = ReturnDocument.After };
            FilterDefinition<TestDoc> filter = Builders<TestDoc>.Filter.Eq(d => d.Name, "missing");
            UpdateDefinition<TestDoc> update = Builders<TestDoc>.Update.Set(d => d.Value, 5);

            TestDoc? none = await _helper.FindOneAndUpdateAsync(coll, filter, update, plain, CancellationToken.None);
            TestDoc? created = await _helper.FindOneAndUpdateAsync(coll, filter, update, upsert, CancellationToken.None);

            Assert.Null(none);
            Assert.NotNull(created);
            Assert.Equal(5, created.Value);
        }

        [Fact]
        public async Task FindOneAndUpdate_NullOptions_Throws()
        {
            string coll = NewCollection();

            await Assert.ThrowsAsync<ArgumentNullException>(() => _helper.FindOneAndUpdateAsync(coll, Builders<TestDoc>.Filter.Empty,
                Builders<TestDoc>.Update.Set(d => d.Value, 1), NullArgument.Of<FindOneAndUpdateOptions<TestDoc, TestDoc>>(), CancellationToken.None));
        }

        [Fact]
        public async Task FindOneAndUpdate_ReturnBeforeWithProjection_ReturnsOldProjectedDocument()
        {
            TestDoc seeded = Doc("old", 7);
            string coll = await SeedAsync(seeded);
            FindOneAndUpdateOptions<TestDoc, TestDoc> options = new FindOneAndUpdateOptions<TestDoc, TestDoc>
            {
                ReturnDocument = ReturnDocument.Before,
                Projection = Builders<TestDoc>.Projection.Include(d => d.Name)
            };

            TestDoc? before = await _helper.FindOneAndUpdateAsync(coll, Builders<TestDoc>.Filter.Eq(d => d.Id, seeded.Id),
                Builders<TestDoc>.Update.Set(d => d.Name, "new").Set(d => d.Value, 8), options, CancellationToken.None);

            Assert.NotNull(before);
            Assert.Equal("old", before.Name);
            Assert.Equal(0, before.Value);
            TestDoc? stored = await _helper.GetByIdAsync<TestDoc>(coll, seeded.Id!);
            Assert.NotNull(stored);
            Assert.Equal("new", stored.Name);
            Assert.Equal(8, stored.Value);
        }

        // ---- FindOneAndUpdate / FindOneAndDelete with options ----

        [Fact]
        public async Task FindOneAndUpdate_WithSort_ClaimsTheLowestSortKeyFirst()
        {
            string coll = await SeedAsync(Doc("c", 3), Doc("a", 1), Doc("b", 2));
            FindOneAndUpdateOptions<TestDoc, TestDoc> options = new FindOneAndUpdateOptions<TestDoc, TestDoc>
            {
                Sort = Builders<TestDoc>.Sort.Ascending(d => d.Value),
                ReturnDocument = ReturnDocument.After
            };

            TestDoc? claimed = await _helper.FindOneAndUpdateAsync(coll, Builders<TestDoc>.Filter.Empty,
                Builders<TestDoc>.Update.Set(d => d.Name, "claimed"), options, CancellationToken.None);

            Assert.NotNull(claimed);
            Assert.Equal(1, claimed.Value);
            Assert.Equal("claimed", claimed.Name);
            Assert.Equal(1, await _helper.CountAsync(coll, Builders<TestDoc>.Filter.Eq(d => d.Name, "claimed")));
        }

        [Fact]
        public async Task GetProjectedPaged_NegativeSkipOrZeroLimit_Throws()
        {
            ProjectionDefinition<TestDoc, NameOnly> projection = Builders<TestDoc>.Projection.Expression(d => new NameOnly { Name = d.Name });

            await Assert.ThrowsAsync<ArgumentOutOfRangeException>(() => _helper.GetProjectedPagedAsync(NewCollection(), Builders<TestDoc>.Filter.Empty, projection, null, -1, 1, CancellationToken.None));
            await Assert.ThrowsAsync<ArgumentOutOfRangeException>(() => _helper.GetProjectedPagedAsync(NewCollection(), Builders<TestDoc>.Filter.Empty, projection, null, 0, 0, CancellationToken.None));
        }

        [Fact]
        public async Task GetProjectedPaged_SkipsAndLimitsInSortOrder()
        {
            string coll = await SeedAsync(Doc("d", 4), Doc("a", 1), Doc("c", 3), Doc("b", 2));

            List<NameOnly> window = await _helper.GetProjectedPagedAsync(coll, Builders<TestDoc>.Filter.Empty,
                Builders<TestDoc>.Projection.Expression(d => new NameOnly { Name = d.Name }),
                Builders<TestDoc>.Sort.Ascending(d => d.Value), 1, 2, CancellationToken.None);

            Assert.Equal(new[] { "b", "c" }, window.Select(w => w.Name).ToArray());
        }

        [Fact]
        public async Task StreamProjected_YieldsOnlyTheProjectedShape()
        {
            string coll = await SeedAsync(Doc("a", 1), Doc("b", 2));
            List<string?> names = new List<string?>();

            await foreach (NameOnly item in _helper.StreamProjectedAsync(coll, Builders<TestDoc>.Filter.Empty,
                Builders<TestDoc>.Projection.Expression(d => new NameOnly { Name = d.Name }), Builders<TestDoc>.Sort.Ascending(d => d.Value), 1, CancellationToken.None))
            {
                names.Add(item.Name);
            }

            Assert.Equal(new List<string?> { "a", "b" }, names);
        }

        [Fact]
        public async Task Stream_BatchSizeBelowOne_Throws()
        {
            await Assert.ThrowsAsync<ArgumentOutOfRangeException>(async () =>
            {
                await foreach (TestDoc doc in _helper.StreamAsync(NewCollection(), Builders<TestDoc>.Filter.Empty, null, 0, CancellationToken.None))
                {
                    Assert.NotNull(doc);
                }
            });
        }

        [Fact]
        public async Task Stream_CancelledToken_ThrowsOperationCanceled()
        {
            string coll = await SeedAsync(Doc("a", 1));

            await Assert.ThrowsAnyAsync<OperationCanceledException>(async () =>
            {
                await foreach (TestDoc doc in _helper.StreamAsync(coll, Builders<TestDoc>.Filter.Empty, null, 10, Cancelled()))
                {
                    Assert.NotNull(doc);
                }
            });
        }

        // ---- Streaming ----

        [Fact]
        public async Task Stream_YieldsEveryDocumentInSortOrderAcrossBatches()
        {
            TestDoc[] docs = Enumerable.Range(1, 25).Select(i => Doc("n" + i, i)).ToArray();
            string coll = await SeedAsync(docs);
            List<int> seen = new List<int>();

            await foreach (TestDoc doc in _helper.StreamAsync(coll, Builders<TestDoc>.Filter.Empty, Builders<TestDoc>.Sort.Ascending(d => d.Value), 4, CancellationToken.None))
            {
                seen.Add(doc.Value);
            }

            Assert.Equal(Enumerable.Range(1, 25).ToList(), seen);
        }

        [Fact]
        public async Task TokenOverloads_CancelledToken_ThrowBeforeAnyWrite()
        {
            string coll = NewCollection();
            CancellationToken token = Cancelled();

            await Assert.ThrowsAnyAsync<OperationCanceledException>(() => _helper.CreateDocumentAsync(coll, Doc("a", 1), token));
            await Assert.ThrowsAnyAsync<OperationCanceledException>(() => _helper.CountAsync(coll, Builders<TestDoc>.Filter.Empty, token));
            await Assert.ThrowsAnyAsync<OperationCanceledException>(() => _helper.DeleteManyAsync(coll, Builders<TestDoc>.Filter.Empty, token));

            Assert.Equal(0, await _helper.CountAsync(coll, Builders<TestDoc>.Filter.Empty));
        }

        // ---- Cancellation overloads: they work with a live token and observe a cancelled one ----

        [Fact]
        public async Task TokenOverloads_Reads_WorkWithALiveToken()
        {
            string coll = await SeedAsync(Doc("a", 1), Doc("b", 2));
            FilterDefinition<TestDoc> all = Builders<TestDoc>.Filter.Empty;
            SortDefinition<TestDoc> byValue = Builders<TestDoc>.Sort.Ascending(d => d.Value);
            CancellationToken token = CancellationToken.None;

            TestDoc? single = await _helper.GetSingleAsync(coll, Builders<TestDoc>.Filter.Eq(d => d.Name, "b"), token);
            List<TestDoc> filtered = await _helper.GetFilteredDocumentsAsync(coll, all, byValue, 1, token);
            List<NameOnly> projected = await _helper.GetProjectedAsync(coll, all, Builders<TestDoc>.Projection.Expression(d => new NameOnly { Name = d.Name }), byValue, 5, token);
            long count = await _helper.CountAsync(coll, all, token);
            bool exists = await _helper.ExistsAsync(coll, Builders<TestDoc>.Filter.Eq(d => d.Name, "a"), token);
            List<TestDoc> aggregated = await _helper.AggregateAsync(coll, new EmptyPipelineDefinition<TestDoc>().Match(all), token);

            Assert.NotNull(single);
            Assert.Equal(2, single.Value);
            Assert.Equal("a", Assert.Single(filtered).Name);
            Assert.Equal(2, projected.Count);
            Assert.Equal(2, count);
            Assert.True(exists);
            Assert.Equal(2, aggregated.Count);
        }

        [Fact]
        public async Task TokenOverloads_Writes_WorkWithALiveToken()
        {
            string coll = NewCollection();
            CancellationToken token = CancellationToken.None;
            TestDoc doc = Doc("a", 1);
            FilterDefinition<TestDoc> byId = Builders<TestDoc>.Filter.Eq(d => d.Id, doc.Id);

            await _helper.CreateDocumentAsync(coll, doc, token);
            UpdateResult updated = await _helper.UpdateDocumentAsync(coll, byId, Builders<TestDoc>.Update.Set(d => d.Value, 2), token);
            UpdateResult many = await _helper.UpdateManyAsync(coll, byId, Builders<TestDoc>.Update.Set(d => d.Value, 3), token);
            UpdateResult upserted = await _helper.UpsertAsync(coll, Builders<TestDoc>.Filter.Eq(d => d.Name, "new"), Builders<TestDoc>.Update.Set(d => d.Value, 9), token);
            ReplaceOneResult replaced = await _helper.ReplaceDocumentAsync(coll, byId, new TestDoc { Id = doc.Id, Name = "r", Value = 4 }, token);
            DeleteResult deleted = await _helper.DeleteDocumentAsync(coll, byId, token);
            DeleteResult deletedMany = await _helper.DeleteManyAsync(coll, Builders<TestDoc>.Filter.Empty, token);

            Assert.Equal(1, updated.ModifiedCount);
            Assert.Equal(1, many.ModifiedCount);
            Assert.NotNull(upserted.UpsertedId);
            Assert.Equal(1, replaced.ModifiedCount);
            Assert.Equal(1, deleted.DeletedCount);
            Assert.Equal(1, deletedMany.DeletedCount);
        }

        private static CancellationToken Cancelled()
        {
            CancellationTokenSource source = new CancellationTokenSource();
            source.Cancel();
            return source.Token;
        }

        private static TestDoc Doc(string name, int value)
        {
            return new TestDoc { Id = ObjectId.GenerateNewId().ToString(), Name = name, Value = value };
        }

        // ---- Typed indexes ----

        private async Task<List<BsonDocument>> IndexesAsync(string collection)
        {
            IAsyncCursor<BsonDocument> cursor = await _helper.Database.GetCollection<BsonDocument>(collection).Indexes.ListAsync();
            return await cursor.ToListAsync();
        }

        private static string NewCollection() => "g_" + Guid.NewGuid().ToString("N");

        private async Task<string> SeedAsync(params TestDoc[] docs)
        {
            string collection = NewCollection();
            await _helper.CreateManyAsync(collection, docs);
            return collection;
        }
    }
}
