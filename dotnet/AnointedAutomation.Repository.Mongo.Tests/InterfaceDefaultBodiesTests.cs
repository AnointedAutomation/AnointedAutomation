// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

// Tests for the default interface bodies added to IMongoHelper in 5.1.0. The implementer is a Moq proxy with CallBase on
// that implements only the abstract members (Database) and overrides none of the defaults, exactly like a third-party
// IMongoHelper written before 5.1.0, so every call below runs the body that lives in the interface.

using Moq;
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
    public class InterfaceDefaultBodiesTests : IClassFixture<MongoServerFixture>
    {
        private readonly IMongoDatabase _database;
        private readonly IMongoHelper _helper;

        public InterfaceDefaultBodiesTests(MongoServerFixture fixture)
        {
            _database = fixture.Helper.Database;
            Mock<IMongoHelper> mock = new Mock<IMongoHelper> { CallBase = true };
            mock.SetupGet(h => h.Database).Returns(_database);
            _helper = mock.Object;
        }

        [Fact]
        public async Task AggregateWithOptions_Default_RunsThePipeline()
        {
            string coll = await SeedAsync(Doc("x", 1), Doc("y", 2));
            PipelineDefinition<TestDoc, BsonDocument> pipeline = new EmptyPipelineDefinition<TestDoc>().Match(ByName("x")).As<TestDoc, TestDoc, BsonDocument>();

            List<BsonDocument> result = await _helper.AggregateAsync(coll, pipeline, new AggregateOptions { AllowDiskUse = true }, CancellationToken.None);

            Assert.Single(result);
        }

        [Fact]
        public async Task AggregateWithToken_Default_RunsThePipeline()
        {
            string coll = await SeedAsync(Doc("x", 1), Doc("y", 2));
            PipelineDefinition<TestDoc, BsonDocument> pipeline = new EmptyPipelineDefinition<TestDoc>().Match(ByName("y")).As<TestDoc, TestDoc, BsonDocument>();

            List<BsonDocument> result = await _helper.AggregateAsync(coll, pipeline, CancellationToken.None);

            Assert.Single(result);
        }

        [Fact]
        public async Task CountUpTo_Default_StopsAtTheLimit()
        {
            string coll = await SeedAsync(Doc("x", 1), Doc("x", 2), Doc("x", 3));

            Assert.Equal(2, await _helper.CountUpToAsync(coll, ByName("x"), 2, CancellationToken.None));
            await Assert.ThrowsAsync<ArgumentOutOfRangeException>(() => _helper.CountUpToAsync(coll, ByName("x"), 0, CancellationToken.None));
        }

        [Fact]
        public async Task Count_Default_CountsMatches()
        {
            string coll = await SeedAsync(Doc("x", 1), Doc("x", 2), Doc("y", 3));

            Assert.Equal(2, await _helper.CountAsync(coll, ByName("x"), CancellationToken.None));
        }

        [Fact]
        public async Task CreateDocument_Default_InsertsTheDocument()
        {
            string coll = NewCollection();

            await _helper.CreateDocumentAsync(coll, Doc("new", 9), CancellationToken.None);

            Assert.Equal(1, await _database.GetCollection<TestDoc>(coll).CountDocumentsAsync(ByName("new")));
        }

        [Fact]
        public async Task DeleteDocument_Default_DeletesOneMatch()
        {
            string coll = await SeedAsync(Doc("x", 1), Doc("x", 2));

            DeleteResult result = await _helper.DeleteDocumentAsync(coll, ByName("x"), CancellationToken.None);

            Assert.Equal(1, result.DeletedCount);
        }

        [Fact]
        public async Task DeleteMany_Default_DeletesEveryMatch()
        {
            string coll = await SeedAsync(Doc("x", 1), Doc("x", 2), Doc("y", 3));

            DeleteResult result = await _helper.DeleteManyAsync(coll, ByName("x"), CancellationToken.None);

            Assert.Equal(2, result.DeletedCount);
        }

        [Fact]
        public async Task EnsureIndexes_Default_CreatesAllModels_AndAnEmptyListCreatesNone()
        {
            string coll = await SeedAsync(Doc("a", 1));
            List<CreateIndexModel<TestDoc>> models = new List<CreateIndexModel<TestDoc>>
            {
                new CreateIndexModel<TestDoc>(Builders<TestDoc>.IndexKeys.Ascending(d => d.Name)),
                new CreateIndexModel<TestDoc>(Builders<TestDoc>.IndexKeys.Descending(d => d.Value))
            };

            List<string> names = await _helper.EnsureIndexesAsync(coll, models, CancellationToken.None);

            Assert.Equal(2, names.Count);
            Assert.Empty(await _helper.EnsureIndexesAsync(coll, new List<CreateIndexModel<TestDoc>>(), CancellationToken.None));
        }

        [Fact]
        public async Task EnsureIndex_Default_CreatesTheIndex_AndDropIndexRemovesIt()
        {
            string coll = await SeedAsync(Doc("a", 1));
            CreateIndexModel<TestDoc> model = new CreateIndexModel<TestDoc>(Builders<TestDoc>.IndexKeys.Ascending(d => d.Name));

            string name = await _helper.EnsureIndexAsync(coll, model, CancellationToken.None);
            Assert.Equal("Name_1", name);
            Assert.Equal(name, await _helper.EnsureIndexAsync(coll, model, CancellationToken.None));

            await _helper.DropIndexAsync(coll, name, CancellationToken.None);
            List<BsonDocument> indexes = await (await _database.GetCollection<BsonDocument>(coll).Indexes.ListAsync()).ToListAsync();
            Assert.DoesNotContain(indexes, i => string.Equals(i["name"].AsString, name, StringComparison.Ordinal));
        }

        [Fact]
        public async Task EveryDefault_HonoursACancelledToken()
        {
            string coll = await SeedAsync(Doc("x", 1));
            using CancellationTokenSource source = new CancellationTokenSource();
            await source.CancelAsync();

            await Assert.ThrowsAnyAsync<OperationCanceledException>(() => _helper.CountAsync(coll, ByName("x"), source.Token));
            await Assert.ThrowsAnyAsync<OperationCanceledException>(() => _helper.GetSingleAsync(coll, ByName("x"), source.Token));
        }

        [Fact]
        public async Task Exists_Default_ReportsPresenceAndAbsence()
        {
            string coll = await SeedAsync(Doc("x", 1));

            Assert.True(await _helper.ExistsAsync(coll, ByName("x"), CancellationToken.None));
            Assert.False(await _helper.ExistsAsync(coll, ByName("none"), CancellationToken.None));
        }

        [Fact]
        public async Task FindOneAndDelete_Default_RemovesTheHighestSortKey()
        {
            string coll = await SeedAsync(Doc("x", 3), Doc("x", 1));
            FindOneAndDeleteOptions<TestDoc, TestDoc> options = new FindOneAndDeleteOptions<TestDoc, TestDoc>
            {
                Sort = Builders<TestDoc>.Sort.Descending(d => d.Value)
            };

            TestDoc? deleted = await _helper.FindOneAndDeleteAsync(coll, ByName("x"), options, CancellationToken.None);

            Assert.Equal(3, deleted!.Value);
            Assert.Equal(1, await _database.GetCollection<TestDoc>(coll).CountDocumentsAsync(FilterDefinition<TestDoc>.Empty));
        }

        [Fact]
        public async Task FindOneAndUpdate_Default_ClaimsTheLowestSortKey()
        {
            string coll = await SeedAsync(Doc("x", 3), Doc("x", 1), Doc("x", 2));
            FindOneAndUpdateOptions<TestDoc, TestDoc> options = new FindOneAndUpdateOptions<TestDoc, TestDoc>
            {
                Sort = Builders<TestDoc>.Sort.Ascending(d => d.Value),
                ReturnDocument = ReturnDocument.After
            };

            TestDoc? claimed = await _helper.FindOneAndUpdateAsync(coll, ByName("x"), Builders<TestDoc>.Update.Set(d => d.Name, "claimed"), options, CancellationToken.None);

            Assert.NotNull(claimed);
            Assert.Equal(1, claimed.Value);
            Assert.Equal("claimed", claimed.Name);
        }

        [Fact]
        public async Task GetFilteredDocuments_Default_SortsAndLimits()
        {
            string coll = await SeedAsync(Doc("x", 3), Doc("x", 1), Doc("x", 2));

            List<TestDoc> docs = await _helper.GetFilteredDocumentsAsync(coll, ByName("x"), Builders<TestDoc>.Sort.Ascending(d => d.Value), 2, CancellationToken.None);

            Assert.Equal(new[] { 1, 2 }, docs.Select(d => d.Value).ToArray());
            await Assert.ThrowsAsync<ArgumentOutOfRangeException>(() => _helper.GetFilteredDocumentsAsync(coll, ByName("x"), null, 0, CancellationToken.None));
        }

        [Fact]
        public async Task GetProjectedPaged_Default_ReturnsTheWindow_AndRejectsBadPaging()
        {
            string coll = await SeedAsync(Doc("a", 1), Doc("b", 2), Doc("c", 3));
            ProjectionDefinition<TestDoc, NameOnly> projection = Builders<TestDoc>.Projection.Expression(d => new NameOnly { Name = d.Name });
            SortDefinition<TestDoc> sort = Builders<TestDoc>.Sort.Ascending(d => d.Value);

            List<NameOnly> window = await _helper.GetProjectedPagedAsync(coll, FilterDefinition<TestDoc>.Empty, projection, sort, 1, 1, CancellationToken.None);

            Assert.Equal("b", Assert.Single(window).Name);
            await Assert.ThrowsAsync<ArgumentOutOfRangeException>(() => _helper.GetProjectedPagedAsync(coll, FilterDefinition<TestDoc>.Empty, projection, sort, -1, 1, CancellationToken.None));
            await Assert.ThrowsAsync<ArgumentOutOfRangeException>(() => _helper.GetProjectedPagedAsync(coll, FilterDefinition<TestDoc>.Empty, projection, sort, 0, 0, CancellationToken.None));
        }

        [Fact]
        public async Task GetProjected_Default_ProjectsSortsAndLimits()
        {
            string coll = await SeedAsync(Doc("b", 2), Doc("a", 1));
            ProjectionDefinition<TestDoc, NameOnly> projection = Builders<TestDoc>.Projection.Expression(d => new NameOnly { Name = d.Name });

            List<NameOnly> items = await _helper.GetProjectedAsync(coll, FilterDefinition<TestDoc>.Empty, projection, Builders<TestDoc>.Sort.Ascending(d => d.Value), 1, CancellationToken.None);

            Assert.Equal("a", Assert.Single(items).Name);
        }

        [Fact]
        public async Task GetSingle_Default_ReturnsTheMatch()
        {
            string coll = await SeedAsync(Doc("a", 1), Doc("b", 2));

            TestDoc? found = await _helper.GetSingleAsync(coll, ByName("b"), CancellationToken.None);

            Assert.Equal(2, found!.Value);
        }

        [Fact]
        public async Task ReplaceDocument_Default_ReplacesTheMatch()
        {
            TestDoc original = Doc("old", 1);
            string coll = await SeedAsync(original);
            TestDoc replacement = new TestDoc { Id = original.Id, Name = "replaced", Value = 7 };

            ReplaceOneResult result = await _helper.ReplaceDocumentAsync(coll, ByName("old"), replacement, CancellationToken.None);

            Assert.Equal(1, result.ModifiedCount);
            Assert.Equal(1, await _database.GetCollection<TestDoc>(coll).CountDocumentsAsync(ByName("replaced")));
        }

        [Fact]
        public async Task StreamProjected_Default_YieldsEveryProjection()
        {
            string coll = await SeedAsync(Doc("a", 1), Doc("b", 2));
            ProjectionDefinition<TestDoc, NameOnly> projection = Builders<TestDoc>.Projection.Expression(d => new NameOnly { Name = d.Name });
            List<string?> names = new List<string?>();

            await foreach (NameOnly item in _helper.StreamProjectedAsync(coll, FilterDefinition<TestDoc>.Empty, projection, Builders<TestDoc>.Sort.Ascending(d => d.Value), 1, CancellationToken.None))
            {
                names.Add(item.Name);
            }

            Assert.Equal(new string?[] { "a", "b" }, names);
        }

        [Fact]
        public async Task Stream_Default_YieldsEveryDocumentInOrder()
        {
            string coll = await SeedAsync(Doc("a", 1), Doc("b", 2), Doc("c", 3));
            List<int> values = new List<int>();

            await foreach (TestDoc doc in _helper.StreamAsync(coll, FilterDefinition<TestDoc>.Empty, Builders<TestDoc>.Sort.Ascending(d => d.Value), 2, CancellationToken.None))
            {
                values.Add(doc.Value);
            }

            Assert.Equal(new[] { 1, 2, 3 }, values);
        }

        [Fact]
        public async Task UpdateDocument_Default_UpdatesOneMatch()
        {
            string coll = await SeedAsync(Doc("x", 1), Doc("x", 2));

            UpdateResult result = await _helper.UpdateDocumentAsync(coll, ByName("x"), Builders<TestDoc>.Update.Set(d => d.Value, 99), CancellationToken.None);

            Assert.Equal(1, result.ModifiedCount);
        }

        [Fact]
        public async Task UpdateMany_Default_UpdatesEveryMatch()
        {
            string coll = await SeedAsync(Doc("x", 1), Doc("x", 2), Doc("y", 3));

            UpdateResult result = await _helper.UpdateManyAsync(coll, ByName("x"), Builders<TestDoc>.Update.Set(d => d.Value, 99), CancellationToken.None);

            Assert.Equal(2, result.ModifiedCount);
        }

        [Fact]
        public async Task Upsert_Default_InsertsWhenMissing()
        {
            string coll = NewCollection();

            UpdateResult result = await _helper.UpsertAsync(coll, ByName("fresh"), Builders<TestDoc>.Update.Set(d => d.Value, 5), CancellationToken.None);

            Assert.NotNull(result.UpsertedId);
            Assert.Equal(1, await _database.GetCollection<TestDoc>(coll).CountDocumentsAsync(ByName("fresh")));
        }

        private static FilterDefinition<TestDoc> ByName(string name)
        {
            return Builders<TestDoc>.Filter.Eq(d => d.Name, name);
        }

        private static TestDoc Doc(string name, int value)
        {
            return new TestDoc { Id = ObjectId.GenerateNewId().ToString(), Name = name, Value = value };
        }

        private static string NewCollection() => "d_" + Guid.NewGuid().ToString("N");

        private async Task<string> SeedAsync(params TestDoc[] docs)
        {
            string collection = NewCollection();
            await _database.GetCollection<TestDoc>(collection).InsertManyAsync(docs);
            return collection;
        }
    }
}
