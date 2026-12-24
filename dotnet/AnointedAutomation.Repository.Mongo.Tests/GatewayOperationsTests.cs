// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

// Tests for the gateway operations added to IMongoHelper in 5.2.0: TryInsertAsync with a per-operation durability,
// index creation that recovers from a spec conflict, CreateCollectionAsync with a block compressor, the database-name
// keyed once guard and the leased queue base. Each fact runs against MongoHelper (its own bodies) and against a
// third-party style implementer that only supplies Database (the default interface bodies).

using MongoDB.Bson;
using MongoDB.Bson.Serialization.Attributes;
using MongoDB.Driver;
using MongoDB.Driver.Core.Clusters;
using MongoDB.Driver.Core.Connections;
using MongoDB.Driver.Core.Servers;
using Moq;
using System;
using System.Net;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Xunit;

namespace AnointedAutomation.Repository.Mongo.Tests
{
    public class GatewayOperationsTests : IClassFixture<MongoServerFixture>
    {
        // ---- Per-operation durability on update, upsert, find-and-modify and delete ----

        private static readonly MongoDurabilityPolicy MoneyPolicy = new MongoDurabilityPolicy(MongoWriteConcernMode.W1, true);
        private readonly IMongoHelper _concrete;
        private readonly IMongoDatabase _database;
        private readonly IMongoHelper _defaults;

        public GatewayOperationsTests(MongoServerFixture fixture)
        {
            _concrete = fixture.Helper;
            _database = fixture.Helper.Database;
            Mock<IMongoHelper> mock = new Mock<IMongoHelper> { CallBase = true };
            mock.SetupGet(h => h.Database).Returns(_database);
            _defaults = mock.Object;
        }

        [Theory]
        [InlineData(false)]
        [InlineData(true)]
        public async Task CollectionExistsAsync_Created_ReturnsTrue(bool useDefaultBodies)
        {
            IMongoHelper helper = Pick(useDefaultBodies);
            string coll = NewCollection();
            await _concrete.CreateCollectionAsync(coll, MongoBlockCompressor.ServerDefault, CancellationToken.None);

            Assert.True(await helper.CollectionExistsAsync(coll, CancellationToken.None));
        }

        [Theory]
        [InlineData(false)]
        [InlineData(true)]
        public async Task CollectionExistsAsync_Missing_ReturnsFalse(bool useDefaultBodies)
        {
            IMongoHelper helper = Pick(useDefaultBodies);

            Assert.False(await helper.CollectionExistsAsync(NewCollection(), CancellationToken.None));
        }

        [Fact]
        public async Task CreateCollection_BlankName_Throws()
        {
            await Assert.ThrowsAsync<ArgumentException>(() => _concrete.CreateCollectionAsync(" ", MongoBlockCompressor.Zstd, CancellationToken.None));
        }

        [Fact]
        public async Task CreateCollection_NoneCompressor_Throws()
        {
            await Assert.ThrowsAsync<ArgumentOutOfRangeException>(() => _concrete.CreateCollectionAsync(NewCollection(), MongoBlockCompressor.None, CancellationToken.None));
        }

        [Fact]
        public async Task CreateCollection_ServerDefault_PassesNoStorageEngine()
        {
            string coll = NewCollection();

            bool created = await _concrete.CreateCollectionAsync(coll, MongoBlockCompressor.ServerDefault, CancellationToken.None);

            Assert.True(created);
            using (IAsyncCursor<BsonDocument> cursor = await _database.ListCollectionsAsync(new ListCollectionsOptions { Filter = new BsonDocument("name", coll) }))
            {
                BsonDocument listed = (await cursor.ToListAsync()).Single();
                Assert.False(listed["options"].AsBsonDocument.Contains("storageEngine"));
            }
        }

        [Fact]
        public async Task CreateCollection_UnknownCompressor_Throws()
        {
            await Assert.ThrowsAsync<ArgumentOutOfRangeException>(() => _concrete.CreateCollectionAsync(NewCollection(), (MongoBlockCompressor)99, CancellationToken.None));
        }

        // ---- CreateCollectionAsync ----

        [Theory]
        [InlineData(false)]
        [InlineData(true)]
        public async Task CreateCollection_Zstd_CreatesItWithTheCompressorOnce(bool useDefaultBodies)
        {
            IMongoHelper helper = Pick(useDefaultBodies);
            string coll = NewCollection();

            bool first = await helper.CreateCollectionAsync(coll, MongoBlockCompressor.Zstd, CancellationToken.None);
            bool second = await helper.CreateCollectionAsync(coll, MongoBlockCompressor.Zstd, CancellationToken.None);

            Assert.True(first);
            Assert.False(second);
            using (IAsyncCursor<BsonDocument> cursor = await _database.ListCollectionsAsync(new ListCollectionsOptions { Filter = new BsonDocument("name", coll) }))
            {
                BsonDocument listed = (await cursor.ToListAsync()).Single();
                string config = listed["options"]["storageEngine"]["wiredTiger"]["configString"].AsString;
                Assert.Contains("block_compressor=zstd", config);
            }
        }

        [Fact]
        public async Task DeleteDocument_WithDurability_RunsOnTheScopedCollection()
        {
            ScopedCollectionRig rig = new ScopedCollectionRig(true);
            rig.Scoped.Setup(c => c.DeleteOneAsync(It.IsAny<FilterDefinition<TestDoc>>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync(new DeleteResult.Acknowledged(1));

            DeleteResult result = await rig.Helper.DeleteDocumentAsync("docs", Builders<TestDoc>.Filter.Empty, MoneyPolicy, CancellationToken.None);

            Assert.Equal(1, result.DeletedCount);
            AssertMoneyConcern(rig.Applied);
        }

        [Fact]
        public async Task DeleteMany_WithDurability_RunsOnTheScopedCollection()
        {
            ScopedCollectionRig rig = new ScopedCollectionRig(true);
            rig.Scoped.Setup(c => c.DeleteManyAsync(It.IsAny<FilterDefinition<TestDoc>>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync(new DeleteResult.Acknowledged(4));

            DeleteResult result = await rig.Helper.DeleteManyAsync("docs", Builders<TestDoc>.Filter.Empty, MoneyPolicy, CancellationToken.None);

            Assert.Equal(4, result.DeletedCount);
            AssertMoneyConcern(rig.Applied);
        }

        [Theory]
        [InlineData(false)]
        [InlineData(true)]
        public async Task DistinctAsync_CancelledToken_Throws(bool useDefaultBodies)
        {
            IMongoHelper helper = Pick(useDefaultBodies);
            string coll = NewCollection();
            await _concrete.CreateDocumentAsync(coll, Doc("a", 1));
            using (CancellationTokenSource cts = new CancellationTokenSource())
            {
                await cts.CancelAsync();

                await Assert.ThrowsAnyAsync<OperationCanceledException>(() => helper.DistinctAsync(coll, new ExpressionFieldDefinition<TestDoc, string?>(d => d.Name), FilterDefinition<TestDoc>.Empty, cts.Token));
            }
        }

        [Theory]
        [InlineData(false)]
        [InlineData(true)]
        public async Task DistinctAsync_WithToken_ReturnsDistinctValues(bool useDefaultBodies)
        {
            IMongoHelper helper = Pick(useDefaultBodies);
            string coll = NewCollection();
            await _concrete.CreateDocumentAsync(coll, Doc("a", 1));
            await _concrete.CreateDocumentAsync(coll, Doc("a", 2));
            await _concrete.CreateDocumentAsync(coll, Doc("b", 3));

            List<string?> values = await helper.DistinctAsync(coll, new ExpressionFieldDefinition<TestDoc, string?>(d => d.Name), FilterDefinition<TestDoc>.Empty, CancellationToken.None);

            Assert.Equal(2, values.Count);
            Assert.Contains("a", values);
            Assert.Contains("b", values);
        }

        [Theory]
        [InlineData(false)]
        [InlineData(true)]
        public async Task DropIndexIfExistsAsync_BlankIndexName_Throws(bool useDefaultBodies)
        {
            IMongoHelper helper = Pick(useDefaultBodies);

            await Assert.ThrowsAsync<ArgumentException>(() => helper.DropIndexIfExistsAsync(NewCollection(), " ", CancellationToken.None));
        }

        [Theory]
        [InlineData(false)]
        [InlineData(true)]
        public async Task DropIndexIfExistsAsync_MissingCollection_ReturnsFalse(bool useDefaultBodies)
        {
            IMongoHelper helper = Pick(useDefaultBodies);

            bool dropped = await helper.DropIndexIfExistsAsync(NewCollection(), "never_created", CancellationToken.None);

            Assert.False(dropped);
        }

        [Theory]
        [InlineData(false)]
        [InlineData(true)]
        public async Task DropIndexIfExistsAsync_Missing_ReturnsFalse(bool useDefaultBodies)
        {
            IMongoHelper helper = Pick(useDefaultBodies);
            string coll = NewCollection();
            await _concrete.CreateDocumentAsync(coll, Doc("a", 1));

            bool dropped = await helper.DropIndexIfExistsAsync(coll, "never_created", CancellationToken.None);

            Assert.False(dropped);
        }

        [Theory]
        [InlineData(false)]
        [InlineData(true)]
        public async Task DropIndexIfExistsAsync_Present_DropsAndReturnsTrue(bool useDefaultBodies)
        {
            IMongoHelper helper = Pick(useDefaultBodies);
            string coll = NewCollection();
            await _concrete.EnsureIndexAsync(coll, new CreateIndexModel<TestDoc>(
                Builders<TestDoc>.IndexKeys.Ascending(d => d.Name), new CreateIndexOptions { Name = "by_name" }), CancellationToken.None);

            bool dropped = await helper.DropIndexIfExistsAsync(coll, "by_name", CancellationToken.None);

            Assert.True(dropped);
            Assert.DoesNotContain("by_name", await GatewayIndexFixtures.IndexNamesAsync(_database, coll));
        }

        [Theory]
        [InlineData(false)]
        [InlineData(true)]
        public async Task DurabilityWrites_AgainstARealServer_UpdateUpsertFindAndDelete(bool useDefaultBodies)
        {
            IMongoHelper helper = Pick(useDefaultBodies);
            string coll = NewCollection();
            TestDoc first = Doc("a", 1);
            TestDoc second = Doc("b", 1);
            await helper.CreateDocumentAsync(coll, first, CancellationToken.None);
            await helper.CreateDocumentAsync(coll, second, CancellationToken.None);

            UpdateResult one = await helper.UpdateDocumentAsync(coll, Builders<TestDoc>.Filter.Eq(d => d.Id, first.Id), Builders<TestDoc>.Update.Set(d => d.Value, 5), MoneyPolicy, CancellationToken.None);
            UpdateResult many = await helper.UpdateManyAsync(coll, Builders<TestDoc>.Filter.Empty, Builders<TestDoc>.Update.Inc(d => d.Value, 10), MoneyPolicy, CancellationToken.None);
            TestDoc upsertDoc = Doc("c", 0);
            UpdateResult upserted = await helper.UpsertAsync(coll, Builders<TestDoc>.Filter.Eq(d => d.Id, upsertDoc.Id), Builders<TestDoc>.Update.Set(d => d.Name, "c"), MoneyPolicy, CancellationToken.None);
            TestDoc? claimed = await helper.FindOneAndUpdateAsync(coll, Builders<TestDoc>.Filter.Eq(d => d.Id, second.Id), Builders<TestDoc>.Update.Set(d => d.Value, 99),
                new FindOneAndUpdateOptions<TestDoc, TestDoc> { ReturnDocument = ReturnDocument.After }, MoneyPolicy, CancellationToken.None);
            DeleteResult deletedOne = await helper.DeleteDocumentAsync(coll, Builders<TestDoc>.Filter.Eq(d => d.Id, first.Id), MoneyPolicy, CancellationToken.None);
            DeleteResult deletedMany = await helper.DeleteManyAsync(coll, Builders<TestDoc>.Filter.Empty, MoneyPolicy, CancellationToken.None);

            Assert.Equal(1, one.ModifiedCount);
            Assert.Equal(2, many.ModifiedCount);
            Assert.NotNull(upserted.UpsertedId);
            Assert.NotNull(claimed);
            Assert.Equal(99, claimed.Value);
            Assert.Equal(1, deletedOne.DeletedCount);
            Assert.Equal(2, deletedMany.DeletedCount);
            Assert.Equal(0, await _concrete.CountAsync(coll, Builders<TestDoc>.Filter.Empty));
        }

        [Fact]
        public async Task DurabilityWrites_DefaultPolicy_LeaveTheCollectionWriteConcernAlone()
        {
            ScopedCollectionRig rig = new ScopedCollectionRig(false);
            rig.Collection.Setup(c => c.UpdateOneAsync(It.IsAny<FilterDefinition<TestDoc>>(), It.IsAny<UpdateDefinition<TestDoc>>(), It.IsAny<UpdateOptions>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync(new UpdateResult.Acknowledged(1, 1, null));
            rig.Collection.Setup(c => c.DeleteOneAsync(It.IsAny<FilterDefinition<TestDoc>>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync(new DeleteResult.Acknowledged(1));

            await rig.Helper.UpdateDocumentAsync("docs", Builders<TestDoc>.Filter.Empty, Builders<TestDoc>.Update.Set(d => d.Value, 2), MongoDurabilityPolicy.Default, CancellationToken.None);
            await rig.Helper.DeleteDocumentAsync("docs", Builders<TestDoc>.Filter.Empty, MongoDurabilityPolicy.Default, CancellationToken.None);

            rig.Collection.Verify(c => c.WithWriteConcern(It.IsAny<WriteConcern>()), Times.Never);
        }

        [Fact]
        public async Task DurabilityWrites_NullDurability_Throws()
        {
            FilterDefinition<TestDoc> filter = Builders<TestDoc>.Filter.Empty;
            UpdateDefinition<TestDoc> update = Builders<TestDoc>.Update.Set(d => d.Value, 2);
            string coll = NewCollection();

            await Assert.ThrowsAsync<ArgumentNullException>(() => _concrete.UpdateDocumentAsync(coll, filter, update, null!, CancellationToken.None));
            await Assert.ThrowsAsync<ArgumentNullException>(() => _concrete.UpdateManyAsync(coll, filter, update, null!, CancellationToken.None));
            await Assert.ThrowsAsync<ArgumentNullException>(() => _concrete.UpsertAsync(coll, filter, update, null!, CancellationToken.None));
            await Assert.ThrowsAsync<ArgumentNullException>(() => _concrete.DeleteDocumentAsync(coll, filter, null!, CancellationToken.None));
            await Assert.ThrowsAsync<ArgumentNullException>(() => _concrete.DeleteManyAsync(coll, filter, null!, CancellationToken.None));
            await Assert.ThrowsAsync<ArgumentNullException>(() => _concrete.FindOneAndUpdateAsync(coll, filter, update, new FindOneAndUpdateOptions<TestDoc, TestDoc>(), null!, CancellationToken.None));
        }

        [Fact]
        public async Task EnsureIndexesRecreating_ConflictInOne_DropsAndRecreatesOnlyTheConflictingIndex()
        {
            MongoCommandException conflict = GatewayIndexFixtures.IndexConflict();
            CreateIndexModel<TestDoc> conflicting = new CreateIndexModel<TestDoc>(
                Builders<TestDoc>.IndexKeys.Ascending(d => d.Name), new CreateIndexOptions { Name = "by_name", Unique = true });
            CreateIndexModel<TestDoc> untouched = new CreateIndexModel<TestDoc>(
                Builders<TestDoc>.IndexKeys.Descending(d => d.Value), new CreateIndexOptions { Name = "by_value_desc" });
            List<CreateIndexModel<TestDoc>> models = new List<CreateIndexModel<TestDoc>> { conflicting, untouched };

            Mock<IMongoIndexManager<TestDoc>> indexes = new Mock<IMongoIndexManager<TestDoc>>();
            indexes.Setup(i => i.CreateManyAsync(It.IsAny<IEnumerable<CreateIndexModel<TestDoc>>>(), It.IsAny<CancellationToken>())).ThrowsAsync(conflict);
            bool conflictingDropped = false;
            indexes.Setup(i => i.DropOneAsync("by_name", It.IsAny<CancellationToken>())).Callback(() => conflictingDropped = true).Returns(Task.CompletedTask);
            indexes.Setup(i => i.CreateOneAsync(conflicting, It.IsAny<CreateOneIndexOptions>(), It.IsAny<CancellationToken>()))
                .Returns(() => conflictingDropped ? Task.FromResult("by_name") : Task.FromException<string>(conflict));
            indexes.Setup(i => i.CreateOneAsync(untouched, It.IsAny<CreateOneIndexOptions>(), It.IsAny<CancellationToken>())).ReturnsAsync("by_value_desc");
            Mock<IMongoCollection<TestDoc>> collection = new Mock<IMongoCollection<TestDoc>>();
            collection.SetupGet(c => c.Indexes).Returns(indexes.Object);
            collection.SetupGet(c => c.CollectionNamespace).Returns(new CollectionNamespace("db", "c"));
            Mock<IMongoDatabase> database = new Mock<IMongoDatabase>();
            database.Setup(d => d.GetCollection<TestDoc>("c", It.IsAny<MongoCollectionSettings>())).Returns(collection.Object);
            Mock<IMongoHelper> helperMock = new Mock<IMongoHelper> { CallBase = true };
            helperMock.SetupGet(h => h.Database).Returns(database.Object);

            List<string> names = await helperMock.Object.EnsureIndexesRecreatingOnConflictAsync("c", models, CancellationToken.None);

            Assert.Equal(new List<string> { "by_name", "by_value_desc" }, names);
            indexes.Verify(i => i.DropOneAsync("by_name", It.IsAny<CancellationToken>()), Times.Once);
            indexes.Verify(i => i.DropOneAsync("by_value_desc", It.IsAny<CancellationToken>()), Times.Never);
            indexes.Verify(i => i.CreateOneAsync(untouched, It.IsAny<CreateOneIndexOptions>(), It.IsAny<CancellationToken>()), Times.Once);
        }

        [Theory]
        [InlineData(false)]
        [InlineData(true)]
        public async Task EnsureIndexesRecreating_ConflictInOne_ReplacesItAndCreatesTheRest(bool useDefaultBodies)
        {
            IMongoHelper helper = Pick(useDefaultBodies);
            string coll = NewCollection();
            await helper.EnsureIndexAsync(coll, new CreateIndexModel<TestDoc>(
                Builders<TestDoc>.IndexKeys.Ascending(d => d.Name), new CreateIndexOptions { Name = "by_name" }), CancellationToken.None);
            List<CreateIndexModel<TestDoc>> models = new List<CreateIndexModel<TestDoc>>
            {
                new CreateIndexModel<TestDoc>(Builders<TestDoc>.IndexKeys.Ascending(d => d.Name), new CreateIndexOptions { Name = "by_name", Unique = true }),
                new CreateIndexModel<TestDoc>(Builders<TestDoc>.IndexKeys.Descending(d => d.Value), new CreateIndexOptions { Name = "by_value_desc" })
            };

            List<string> names = await helper.EnsureIndexesRecreatingOnConflictAsync(coll, models, CancellationToken.None);

            Assert.Equal(2, names.Count);
            Assert.Contains("by_name", names);
            Assert.Contains("by_value_desc", names);
        }

        [Fact]
        public async Task EnsureIndexesRecreating_EmptySequence_MakesNoCall()
        {
            List<string> names = await _concrete.EnsureIndexesRecreatingOnConflictAsync(NewCollection(), new List<CreateIndexModel<TestDoc>>(), CancellationToken.None);

            Assert.Empty(names);
        }

        // ---- EnsureIndexRecreatingOnConflictAsync ----

        [Theory]
        [InlineData(false)]
        [InlineData(true)]
        public async Task EnsureIndexRecreating_ConflictingDefinition_ReplacesTheStoredIndex(bool useDefaultBodies)
        {
            IMongoHelper helper = Pick(useDefaultBodies);
            string coll = NewCollection();
            await helper.EnsureIndexAsync(coll, new CreateIndexModel<TestDoc>(
                Builders<TestDoc>.IndexKeys.Ascending(d => d.Name), new CreateIndexOptions { Name = "by_name" }), CancellationToken.None);
            CreateIndexModel<TestDoc> unique = new CreateIndexModel<TestDoc>(
                Builders<TestDoc>.IndexKeys.Ascending(d => d.Name), new CreateIndexOptions { Name = "by_name", Unique = true });

            string name = await helper.EnsureIndexRecreatingOnConflictAsync(coll, unique, CancellationToken.None);

            Assert.Equal("by_name", name);
            await _concrete.CreateDocumentAsync(coll, Doc("dup", 1));
            await Assert.ThrowsAsync<MongoWriteException>(() => helper.CreateDocumentAsync(coll, Doc("dup", 2), CancellationToken.None));
        }

        [Fact]
        public async Task EnsureIndexRecreating_NullModel_Throws()
        {
            await Assert.ThrowsAsync<ArgumentNullException>(() => _concrete.EnsureIndexRecreatingOnConflictAsync<TestDoc>(NewCollection(), null!, CancellationToken.None));
        }

        [Theory]
        [InlineData(false)]
        [InlineData(true)]
        public async Task EnsureIndexRecreating_SameDefinitionTwice_IsIdempotent(bool useDefaultBodies)
        {
            IMongoHelper helper = Pick(useDefaultBodies);
            string coll = NewCollection();
            CreateIndexModel<TestDoc> model = new CreateIndexModel<TestDoc>(
                Builders<TestDoc>.IndexKeys.Ascending(d => d.Value), new CreateIndexOptions { Name = "by_value" });

            string first = await helper.EnsureIndexRecreatingOnConflictAsync(coll, model, CancellationToken.None);
            string second = await helper.EnsureIndexRecreatingOnConflictAsync(coll, model, CancellationToken.None);

            Assert.Equal("by_value", first);
            Assert.Equal("by_value", second);
        }

        [Theory]
        [InlineData(false)]
        [InlineData(true)]
        public async Task EnsureIndexRecreating_UnnamedModel_IsRejectedBeforeAnyIndexIsTouched(bool useDefaultBodies)
        {
            IMongoHelper helper = Pick(useDefaultBodies);
            string coll = NewCollection();
            CreateIndexModel<TestDoc> noOptions = new CreateIndexModel<TestDoc>(Builders<TestDoc>.IndexKeys.Ascending(d => d.Name));
            CreateIndexModel<TestDoc> emptyName = new CreateIndexModel<TestDoc>(Builders<TestDoc>.IndexKeys.Ascending(d => d.Name), new CreateIndexOptions { Name = "" });

            await Assert.ThrowsAsync<ArgumentException>(() => helper.EnsureIndexRecreatingOnConflictAsync(coll, noOptions, CancellationToken.None));
            await Assert.ThrowsAsync<ArgumentException>(() => helper.EnsureIndexRecreatingOnConflictAsync(coll, emptyName, CancellationToken.None));
            await Assert.ThrowsAsync<ArgumentException>(() => helper.EnsureIndexesRecreatingOnConflictAsync(coll, new[] { emptyName }, CancellationToken.None));
        }

        [Fact]
        public async Task FindOneAndUpdate_WithDurability_RunsOnTheScopedCollectionWithTheOptions()
        {
            ScopedCollectionRig rig = new ScopedCollectionRig(true);
            TestDoc found = Doc("a", 1);
            FindOneAndUpdateOptions<TestDoc, TestDoc> options = new FindOneAndUpdateOptions<TestDoc, TestDoc> { ReturnDocument = ReturnDocument.After };
            FindOneAndUpdateOptions<TestDoc, TestDoc>? seen = null;
            rig.Scoped.Setup(c => c.FindOneAndUpdateAsync(It.IsAny<FilterDefinition<TestDoc>>(), It.IsAny<UpdateDefinition<TestDoc>>(), It.IsAny<FindOneAndUpdateOptions<TestDoc, TestDoc>>(), It.IsAny<CancellationToken>()))
                .Callback<FilterDefinition<TestDoc>, UpdateDefinition<TestDoc>, FindOneAndUpdateOptions<TestDoc, TestDoc>, CancellationToken>((f, u, o, t) => seen = o)
                .ReturnsAsync(found);

            TestDoc? result = await rig.Helper.FindOneAndUpdateAsync("docs", Builders<TestDoc>.Filter.Empty, Builders<TestDoc>.Update.Set(d => d.Value, 2), options, MoneyPolicy, CancellationToken.None);

            Assert.Same(found, result);
            Assert.Same(options, seen);
            AssertMoneyConcern(rig.Applied);
        }

        [Fact]
        public async Task LeasedQueue_ClaimBatch_StopsWhenNothingIsLeftAndHonoursTheMaximum()
        {
            DateTime now = new DateTime(2026, 12, 1, 12, 0, 0, DateTimeKind.Utc);
            string coll = await SeedJobsAsync(NewJob(1, JobStatus.Queued, null), NewJob(2, JobStatus.Queued, null), NewJob(3, JobStatus.Queued, null));
            JobQueue queue = new JobQueue(_concrete, coll);

            IReadOnlyList<Job> two = await queue.ClaimManyAsync(2, now);
            IReadOnlyList<Job> rest = await queue.ClaimManyAsync(5, now);

            Assert.Equal(new[] { 1, 2 }, two.Select(j => j.Priority).ToArray());
            Assert.Equal(new[] { 3 }, rest.Select(j => j.Priority).ToArray());
        }

        [Fact]
        public async Task LeasedQueue_Claim_SkipsARunningJobWithALiveLeaseButTakesAnExpiredOne()
        {
            DateTime now = new DateTime(2026, 12, 1, 12, 0, 0, DateTimeKind.Utc);
            Job live = NewJob(1, JobStatus.Running, now.AddMinutes(1));
            Job expired = NewJob(2, JobStatus.Running, now.AddMinutes(-1));
            string coll = await SeedJobsAsync(live, expired);
            JobQueue queue = new JobQueue(_concrete, coll);

            Job? claimed = await queue.ClaimAsync(now);

            Assert.NotNull(claimed);
            Assert.Equal(expired.Id, claimed.Id);
            Assert.Null(await queue.ClaimAsync(now));
        }

        [Fact]
        public async Task LeasedQueue_Claim_TakesTheLowestPriorityQueuedJobAndLeasesIt()
        {
            DateTime now = new DateTime(2026, 12, 1, 12, 0, 0, DateTimeKind.Utc);
            string coll = await SeedJobsAsync(NewJob(2, JobStatus.Queued, null), NewJob(1, JobStatus.Queued, null));
            JobQueue queue = new JobQueue(_concrete, coll);

            Job? claimed = await queue.ClaimAsync(now);

            Assert.NotNull(claimed);
            Assert.Equal(1, claimed.Priority);
            Assert.Equal(JobStatus.Running, claimed.Status);
            Assert.Equal(1, claimed.Attempts);
            Assert.Equal(now.AddMinutes(5), claimed.LeaseUntil);
        }

        [Fact]
        public async Task LeasedQueue_Finish_ClearsTheLease()
        {
            DateTime now = new DateTime(2026, 12, 1, 12, 0, 0, DateTimeKind.Utc);
            string coll = await SeedJobsAsync(NewJob(1, JobStatus.Queued, null));
            JobQueue queue = new JobQueue(_concrete, coll);
            Job? claimed = await queue.ClaimAsync(now);
            Assert.NotNull(claimed);
            Assert.NotNull(claimed.Id);

            await queue.FinishAsync(claimed.Id);

            Job? done = await _concrete.GetSingleAsync(coll, Builders<Job>.Filter.Eq(j => j.Id, claimed.Id), CancellationToken.None);
            Assert.NotNull(done);
            Assert.Equal(JobStatus.Done, done.Status);
            Assert.Null(done.LeaseUntil);
        }

        [Fact]
        public void LeasedQueue_NullHelperOrBlankCollection_Throws()
        {
            Assert.Throws<ArgumentNullException>(() => new JobQueue(null!, "jobs"));
            Assert.Throws<ArgumentException>(() => new JobQueue(_concrete, " "));
        }

        [Fact]
        public async Task LeasedQueue_Reclaim_ReturnsLapsedRunningJobsToQueuedAndClearsTheLease()
        {
            DateTime now = new DateTime(2026, 12, 1, 12, 0, 0, DateTimeKind.Utc);
            Job lapsed = NewJob(1, JobStatus.Running, now.AddMinutes(-1));
            Job live = NewJob(2, JobStatus.Running, now.AddMinutes(1));
            string coll = await SeedJobsAsync(lapsed, live);
            JobQueue queue = new JobQueue(_concrete, coll);

            long reclaimed = await queue.ReclaimAsync(now);

            Assert.Equal(1, reclaimed);
            Job? back = await _concrete.GetSingleAsync(coll, Builders<Job>.Filter.Eq(j => j.Id, lapsed.Id), CancellationToken.None);
            Assert.NotNull(back);
            Assert.Equal(JobStatus.Queued, back.Status);
            Assert.Null(back.LeaseUntil);
            Job? untouched = await _concrete.GetSingleAsync(coll, Builders<Job>.Filter.Eq(j => j.Id, live.Id), CancellationToken.None);
            Assert.NotNull(untouched);
            Assert.Equal(JobStatus.Running, untouched.Status);
        }

        [Fact]
        public async Task MongoOncePerDatabase_RunAsync_HelperWithoutDbName_Throws()
        {
            Mock<IMongoHelper> helper = new Mock<IMongoHelper>();
            helper.SetupGet(h => h.DbName).Returns((string?)null);
            int runs = 0;

            await Assert.ThrowsAsync<InvalidOperationException>(() => MongoOncePerDatabase.RunAsync("scope_" + Guid.NewGuid().ToString("N"), helper.Object, () => { runs++; return Task.CompletedTask; }));

            Assert.Equal(0, runs);
        }

        [Fact]
        public async Task MongoOncePerDatabase_RunAsync_Helper_RunsOncePerDatabaseName()
        {
            string scope = "scope_" + Guid.NewGuid().ToString("N");
            Mock<IMongoHelper> helper = new Mock<IMongoHelper>();
            helper.SetupGet(h => h.DbName).Returns("tenant_a");
            int runs = 0;

            await MongoOncePerDatabase.RunAsync(scope, helper.Object, () => { runs++; return Task.CompletedTask; });
            await MongoOncePerDatabase.RunAsync(scope, helper.Object, () => { runs++; return Task.CompletedTask; });

            Assert.Equal(1, runs);
            Assert.True(MongoOncePerDatabase.IsDone(scope, "tenant_a"));
        }

        [Fact]
        public async Task MongoOncePerDatabase_RunAsync_NullHelper_Throws()
        {
            await Assert.ThrowsAsync<ArgumentNullException>(() => MongoOncePerDatabase.RunAsync("scope", NullArgument.Of<IMongoHelper>(), () => Task.CompletedTask));
        }

        [Fact]
        public void OncePerDatabase_BlankScopeOrDatabase_Throws()
        {
            Assert.Throws<ArgumentException>(() => MongoOncePerDatabase.Run(" ", "tenant_a", () => { }));
            Assert.Throws<ArgumentException>(() => MongoOncePerDatabase.Run("scope", "", () => { }));
        }

        [Fact]
        public async Task OncePerDatabase_ConcurrentCallersOfAFailedRun_AllFailAndTheNextCallRetries()
        {
            string scope = "scope_" + Guid.NewGuid().ToString("N");
            int runs = 0;
            TaskCompletionSource release = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
            Func<Task> failing = async () =>
            {
                Interlocked.Increment(ref runs);
                await release.Task;
                throw new InvalidOperationException("boom");
            };

            Task[] callers = Enumerable.Range(0, 8).Select(_ => Task.Run(() => MongoOncePerDatabase.RunAsync(scope, "tenant_a", failing))).ToArray();
            await Task.Delay(100);
            release.SetResult();
            foreach (Task caller in callers)
            {
                await Assert.ThrowsAsync<InvalidOperationException>(() => caller);
            }
            await MongoOncePerDatabase.RunAsync(scope, "tenant_a", () => { Interlocked.Increment(ref runs); return Task.CompletedTask; });

            Assert.Equal(2, runs);
            Assert.True(MongoOncePerDatabase.IsDone(scope, "tenant_a"));
        }

        [Fact]
        public async Task OncePerDatabase_ConcurrentFirstCallers_RunTheWorkOnce()
        {
            string scope = "scope_" + Guid.NewGuid().ToString("N");
            int runs = 0;
            TaskCompletionSource release = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
            Func<Task> work = async () =>
            {
                Interlocked.Increment(ref runs);
                await release.Task;
            };

            Task[] callers = Enumerable.Range(0, 16).Select(_ => Task.Run(() => MongoOncePerDatabase.RunAsync(scope, "tenant_a", work))).ToArray();
            await Task.Delay(100);
            Assert.False(MongoOncePerDatabase.IsDone(scope, "tenant_a"));
            release.SetResult();
            await Task.WhenAll(callers);

            Assert.Equal(1, runs);
            Assert.True(MongoOncePerDatabase.IsDone(scope, "tenant_a"));
        }

        [Fact]
        public async Task OncePerDatabase_DifferentDatabaseNames_EachRunOnce()
        {
            string scope = "scope_" + Guid.NewGuid().ToString("N");
            int runs = 0;

            await MongoOncePerDatabase.RunAsync(scope, "tenant_a", () => { runs++; return Task.CompletedTask; });
            await MongoOncePerDatabase.RunAsync(scope, "tenant_b", () => { runs++; return Task.CompletedTask; });

            Assert.Equal(2, runs);
        }

        [Fact]
        public async Task OncePerDatabase_FailedWork_IsNotMarkedAndRunsAgain()
        {
            string scope = "scope_" + Guid.NewGuid().ToString("N");
            int runs = 0;

            await Assert.ThrowsAsync<InvalidOperationException>(() => MongoOncePerDatabase.RunAsync(scope, "tenant_a", () => { runs++; throw new InvalidOperationException("boom"); }));
            await MongoOncePerDatabase.RunAsync(scope, "tenant_a", () => { runs++; return Task.CompletedTask; });

            Assert.Equal(2, runs);
            Assert.True(MongoOncePerDatabase.IsDone(scope, "tenant_a"));
        }

        [Fact]
        public async Task OncePerDatabase_KeyedByTheDatabaseOfADatabaseHandle()
        {
            string scope = "scope_" + Guid.NewGuid().ToString("N");
            int runs = 0;

            await MongoOncePerDatabase.RunAsync(scope, _database, () => { runs++; return Task.CompletedTask; });
            await MongoOncePerDatabase.RunAsync(scope, _database.DatabaseNamespace.DatabaseName, () => { runs++; return Task.CompletedTask; });

            Assert.Equal(1, runs);
        }

        [Fact]
        public void OncePerDatabase_Run_RunsSynchronousWorkOnce()
        {
            string scope = "scope_" + Guid.NewGuid().ToString("N");
            int runs = 0;

            MongoOncePerDatabase.Run(scope, "tenant_a", () => runs++);
            MongoOncePerDatabase.Run(scope, "tenant_a", () => runs++);

            Assert.Equal(1, runs);
        }

        // ---- MongoOncePerDatabase ----

        [Fact]
        public async Task OncePerDatabase_SameScopeAndDatabase_RunsOnce()
        {
            string scope = "scope_" + Guid.NewGuid().ToString("N");
            int runs = 0;

            await MongoOncePerDatabase.RunAsync(scope, "tenant_a", () => { runs++; return Task.CompletedTask; });
            await MongoOncePerDatabase.RunAsync(scope, "tenant_a", () => { runs++; return Task.CompletedTask; });

            Assert.Equal(1, runs);
            Assert.True(MongoOncePerDatabase.IsDone(scope, "tenant_a"));
        }

        [Theory]
        [InlineData(false)]
        [InlineData(true)]
        public async Task ReplaceDocumentAsync_NoUpsert_MissingMatchesNothing(bool useDefaultBodies)
        {
            IMongoHelper helper = Pick(useDefaultBodies);
            string coll = NewCollection();
            TestDoc doc = Doc("absent", 7);

            ReplaceOneResult result = await helper.ReplaceDocumentAsync(coll, Builders<TestDoc>.Filter.Eq(d => d.Id, doc.Id), doc, false, CancellationToken.None);

            Assert.Equal(0, result.MatchedCount);
            Assert.Equal(0, await _concrete.CountAsync(coll, FilterDefinition<TestDoc>.Empty));
        }

        [Theory]
        [InlineData(false)]
        [InlineData(true)]
        public async Task ReplaceDocumentAsync_Upsert_InsertsWhenMissing(bool useDefaultBodies)
        {
            IMongoHelper helper = Pick(useDefaultBodies);
            string coll = NewCollection();
            TestDoc doc = Doc("fresh", 7);

            ReplaceOneResult result = await helper.ReplaceDocumentAsync(coll, Builders<TestDoc>.Filter.Eq(d => d.Id, doc.Id), doc, true, CancellationToken.None);

            Assert.NotNull(result.UpsertedId);
            Assert.Equal(1, await _concrete.CountAsync(coll, Builders<TestDoc>.Filter.Eq(d => d.Id, doc.Id)));
        }

        [Theory]
        [InlineData(false)]
        [InlineData(true)]
        public async Task ReplaceDocumentAsync_Upsert_ReplacesAnExistingDocument(bool useDefaultBodies)
        {
            IMongoHelper helper = Pick(useDefaultBodies);
            string coll = NewCollection();
            TestDoc original = Doc("old", 1);
            await _concrete.CreateDocumentAsync(coll, original);
            TestDoc replacement = new TestDoc { Id = original.Id, Name = "new", Value = 2 };

            ReplaceOneResult result = await helper.ReplaceDocumentAsync(coll, Builders<TestDoc>.Filter.Eq(d => d.Id, original.Id), replacement, true, CancellationToken.None);

            Assert.Equal(1, result.MatchedCount);
            Assert.Null(result.UpsertedId);
            Assert.Equal(1, await _concrete.CountAsync(coll, Builders<TestDoc>.Filter.Eq(d => d.Name, "new")));
        }

        [Fact]
        public async Task TryInsert_AppliesTheOperationPolicyOnTopOfTheCollectionWriteConcern()
        {
            Mock<IMongoCollection<TestDoc>> collection = new Mock<IMongoCollection<TestDoc>>();
            Mock<IMongoCollection<TestDoc>> scoped = new Mock<IMongoCollection<TestDoc>>();
            MongoCollectionSettings settings = new MongoCollectionSettings { WriteConcern = WriteConcern.Acknowledged.With(wTimeout: TimeSpan.FromSeconds(7)) };
            collection.SetupGet(c => c.Settings).Returns(settings);
            collection.SetupGet(c => c.CollectionNamespace).Returns(new CollectionNamespace("db", "docs"));
            WriteConcern? applied = null;
            collection.Setup(c => c.WithWriteConcern(It.IsAny<WriteConcern>())).Callback<WriteConcern>(w => applied = w).Returns(scoped.Object);
            scoped.Setup(c => c.InsertOneAsync(It.IsAny<TestDoc>(), It.IsAny<InsertOneOptions>(), It.IsAny<CancellationToken>())).Returns(Task.CompletedTask);
            Mock<IMongoHelper> mock = InsertHelper(collection);

            bool inserted = await mock.Object.TryInsertAsync("docs", Doc("a", 1), new MongoDurabilityPolicy(MongoWriteConcernMode.W1, true), CancellationToken.None);

            Assert.True(inserted);
            Assert.NotNull(applied);
            WriteConcern.WCount count = Assert.IsType<WriteConcern.WCount>(applied.W);
            Assert.Equal(1, count.Value);
            Assert.Equal(true, applied.Journal);
            Assert.Equal(TimeSpan.FromSeconds(7), applied.WTimeout);
            scoped.Verify(c => c.InsertOneAsync(It.IsAny<TestDoc>(), It.IsAny<InsertOneOptions>(), It.IsAny<CancellationToken>()), Times.Once);
        }

        [Fact]
        public async Task TryInsert_DefaultPolicy_LeavesTheCollectionWriteConcernAlone()
        {
            Mock<IMongoCollection<TestDoc>> collection = new Mock<IMongoCollection<TestDoc>>();
            collection.SetupGet(c => c.Settings).Returns(new MongoCollectionSettings());
            collection.SetupGet(c => c.CollectionNamespace).Returns(new CollectionNamespace("db", "docs"));
            collection.Setup(c => c.InsertOneAsync(It.IsAny<TestDoc>(), It.IsAny<InsertOneOptions>(), It.IsAny<CancellationToken>())).Returns(Task.CompletedTask);
            Mock<IMongoHelper> mock = InsertHelper(collection);

            await mock.Object.TryInsertAsync("docs", Doc("a", 1), MongoDurabilityPolicy.Default, CancellationToken.None);

            collection.Verify(c => c.WithWriteConcern(It.IsAny<WriteConcern>()), Times.Never);
        }

        [Theory]
        [InlineData(false)]
        [InlineData(true)]
        public async Task TryInsert_DuplicateKey_ReturnsFalseAndKeepsTheFirstDocument(bool useDefaultBodies)
        {
            IMongoHelper helper = Pick(useDefaultBodies);
            string coll = NewCollection();
            TestDoc first = Doc("first", 1);
            await _concrete.CreateDocumentAsync(coll, first);
            TestDoc second = new TestDoc { Id = first.Id, Name = "second", Value = 2 };

            bool inserted = await helper.TryInsertAsync(coll, second, MongoDurabilityPolicy.Default, CancellationToken.None);

            Assert.False(inserted);
            TestDoc? stored = await _concrete.GetSingleAsync(coll, Builders<TestDoc>.Filter.Eq(d => d.Id, first.Id), CancellationToken.None);
            Assert.NotNull(stored);
            Assert.Equal("first", stored.Name);
        }

        // ---- TryInsertAsync ----

        [Theory]
        [InlineData(false)]
        [InlineData(true)]
        public async Task TryInsert_NewDocument_ReturnsTrueAndStoresIt(bool useDefaultBodies)
        {
            IMongoHelper helper = Pick(useDefaultBodies);
            string coll = NewCollection();
            TestDoc doc = Doc("a", 1);

            bool inserted = await helper.TryInsertAsync(coll, doc, new MongoDurabilityPolicy(MongoWriteConcernMode.W1, true), CancellationToken.None);

            Assert.True(inserted);
            Assert.Equal(1, await _concrete.CountAsync(coll, Builders<TestDoc>.Filter.Eq(d => d.Id, doc.Id)));
        }

        [Fact]
        public async Task TryInsert_NullDocument_Throws()
        {
            await Assert.ThrowsAsync<ArgumentNullException>(() => _concrete.TryInsertAsync<TestDoc>(NewCollection(), null!, MongoDurabilityPolicy.Default, CancellationToken.None));
        }

        [Fact]
        public async Task TryInsert_NullDurability_Throws()
        {
            await Assert.ThrowsAsync<ArgumentNullException>(() => _concrete.TryInsertAsync(NewCollection(), Doc("a", 1), null!, CancellationToken.None));
        }

        [Fact]
        public async Task UpdateDocument_WithDurability_RunsOnTheScopedCollection()
        {
            ScopedCollectionRig rig = new ScopedCollectionRig(true);
            rig.Scoped.Setup(c => c.UpdateOneAsync(It.IsAny<FilterDefinition<TestDoc>>(), It.IsAny<UpdateDefinition<TestDoc>>(), It.IsAny<UpdateOptions>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync(new UpdateResult.Acknowledged(1, 1, null));

            UpdateResult result = await rig.Helper.UpdateDocumentAsync("docs", Builders<TestDoc>.Filter.Empty, Builders<TestDoc>.Update.Set(d => d.Value, 2), MoneyPolicy, CancellationToken.None);

            Assert.Equal(1, result.ModifiedCount);
            AssertMoneyConcern(rig.Applied);
            rig.Scoped.Verify(c => c.UpdateOneAsync(It.IsAny<FilterDefinition<TestDoc>>(), It.IsAny<UpdateDefinition<TestDoc>>(), It.IsAny<UpdateOptions>(), It.IsAny<CancellationToken>()), Times.Once);
        }

        [Fact]
        public async Task UpdateMany_WithDurability_RunsOnTheScopedCollection()
        {
            ScopedCollectionRig rig = new ScopedCollectionRig(true);
            rig.Scoped.Setup(c => c.UpdateManyAsync(It.IsAny<FilterDefinition<TestDoc>>(), It.IsAny<UpdateDefinition<TestDoc>>(), It.IsAny<UpdateOptions>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync(new UpdateResult.Acknowledged(3, 3, null));

            UpdateResult result = await rig.Helper.UpdateManyAsync("docs", Builders<TestDoc>.Filter.Empty, Builders<TestDoc>.Update.Set(d => d.Value, 2), MoneyPolicy, CancellationToken.None);

            Assert.Equal(3, result.ModifiedCount);
            AssertMoneyConcern(rig.Applied);
        }

        [Fact]
        public async Task Upsert_WithDurability_RunsOnTheScopedCollectionAsAnUpsert()
        {
            ScopedCollectionRig rig = new ScopedCollectionRig(true);
            UpdateOptions? seen = null;
            rig.Scoped.Setup(c => c.UpdateOneAsync(It.IsAny<FilterDefinition<TestDoc>>(), It.IsAny<UpdateDefinition<TestDoc>>(), It.IsAny<UpdateOptions>(), It.IsAny<CancellationToken>()))
                .Callback<FilterDefinition<TestDoc>, UpdateDefinition<TestDoc>, UpdateOptions, CancellationToken>((f, u, o, t) => seen = o)
                .ReturnsAsync(new UpdateResult.Acknowledged(0, 0, BsonValue.Create("x")));

            await rig.Helper.UpsertAsync("docs", Builders<TestDoc>.Filter.Empty, Builders<TestDoc>.Update.Set(d => d.Value, 2), MoneyPolicy, CancellationToken.None);

            AssertMoneyConcern(rig.Applied);
            Assert.NotNull(seen);
            Assert.True(seen.IsUpsert);
        }

        private static void AssertMoneyConcern(WriteConcern? applied)
        {
            Assert.NotNull(applied);
            WriteConcern.WCount count = Assert.IsType<WriteConcern.WCount>(applied.W);
            Assert.Equal(1, count.Value);
            Assert.Equal(true, applied.Journal);
            Assert.Equal(TimeSpan.FromSeconds(7), applied.WTimeout);
        }

        private static TestDoc Doc(string name, int value)
        {
            return new TestDoc { Id = ObjectId.GenerateNewId().ToString(), Name = name, Value = value };
        }

        private static Mock<IMongoHelper> InsertHelper(Mock<IMongoCollection<TestDoc>> collection)
        {
            Mock<IMongoDatabase> database = new Mock<IMongoDatabase>();
            database.Setup(d => d.GetCollection<TestDoc>("docs", It.IsAny<MongoCollectionSettings>())).Returns(collection.Object);
            Mock<IMongoHelper> mock = new Mock<IMongoHelper> { CallBase = true };
            mock.SetupGet(h => h.Database).Returns(database.Object);
            return mock;
        }

        private static string NewCollection() => "o_" + Guid.NewGuid().ToString("N");

        private static Job NewJob(int priority, JobStatus status, DateTime? lease)
        {
            return new Job { Id = ObjectId.GenerateNewId().ToString(), Priority = priority, Status = status, LeaseUntil = lease };
        }

        // The default-bodies mock only runs the interface default bodies; its abstract members (CreateDocumentAsync(name, doc), CountAsync, GetSingleAsync) do nothing,
        // so setup and verification reads always go through _concrete, which uses the same database.
        private IMongoHelper Pick(bool useDefaultBodies) => useDefaultBodies ? _defaults : _concrete;

        private async Task<string> SeedJobsAsync(params Job[] jobs)
        {
            string coll = NewCollection();
            await _concrete.CreateManyAsync(coll, jobs);
            return coll;
        }

        public class Job
        {

            public int Attempts { get; set; }
            [BsonId]
            [BsonRepresentation(BsonType.ObjectId)]
            public string? Id { get; set; }

            public DateTime? LeaseUntil { get; set; }

            public int Priority { get; set; }

            public JobStatus Status { get; set; }
        }

        private sealed class JobQueue : MongoLeasedQueueBase<Job, JobStatus>
        {
            public JobQueue(IMongoHelper mongo, string collection) : base(mongo, collection) { }

            protected override System.Linq.Expressions.Expression<Func<Job, int>> AttemptsField => j => j.Attempts;

            protected override System.Linq.Expressions.Expression<Func<Job, DateTime?>> LeaseField => j => j.LeaseUntil;

            protected override System.Linq.Expressions.Expression<Func<Job, JobStatus>> StatusField => j => j.Status;

            public Task<Job?> ClaimAsync(DateTime now)
            {
                return ClaimOneAsync(
                    QueuedOrLeaseExpired(JobStatus.Queued, JobStatus.Running, now),
                    Builders<Job>.Update.Combine(Lease(JobStatus.Running, now.AddMinutes(5)), IncAttempt()),
                    Builders<Job>.Sort.Ascending(j => j.Priority),
                    CancellationToken.None);
            }

            public Task<IReadOnlyList<Job>> ClaimManyAsync(int max, DateTime now)
            {
                return ClaimBatchAsync(
                    max,
                    QueuedOrLeaseExpired(JobStatus.Queued, JobStatus.Running, now),
                    Lease(JobStatus.Running, now.AddMinutes(5)),
                    Builders<Job>.Sort.Ascending(j => j.Priority),
                    CancellationToken.None);
            }

            public Task FinishAsync(string id)
            {
                return Mongo.UpdateDocumentAsync(CollectionName, Builders<Job>.Filter.Eq(j => j.Id, id),
                    Builders<Job>.Update.Combine(Builders<Job>.Update.Set(StatusField, JobStatus.Done), ClearLease()), CancellationToken.None);
            }

            public Task<long> ReclaimAsync(DateTime now)
            {
                return ReclaimExpiredAsync(JobStatus.Running, JobStatus.Queued, now, Builders<Job>.Update.Inc(AttemptsField, 0), CancellationToken.None);
            }
        }

        // ---- MongoLeasedQueueBase ----

        public enum JobStatus
        {
            Queued = 0,
            Running = 1,
            Done = 2
        }

        private sealed class ScopedCollectionRig
        {

            public ScopedCollectionRig(bool applyConcern)
            {
                MongoCollectionSettings settings = new MongoCollectionSettings { WriteConcern = WriteConcern.Acknowledged.With(wTimeout: TimeSpan.FromSeconds(7)) };
                Collection.SetupGet(c => c.Settings).Returns(settings);
                Collection.SetupGet(c => c.CollectionNamespace).Returns(new CollectionNamespace("db", "docs"));
                if (applyConcern)
                {
                    Collection.Setup(c => c.WithWriteConcern(It.IsAny<WriteConcern>())).Callback<WriteConcern>(w => Applied = w).Returns(Scoped.Object);
                }
                Mock<IMongoDatabase> database = new Mock<IMongoDatabase>();
                database.Setup(d => d.GetCollection<TestDoc>("docs", It.IsAny<MongoCollectionSettings>())).Returns(Collection.Object);
                Mock<IMongoHelper> mock = new Mock<IMongoHelper> { CallBase = true };
                mock.SetupGet(h => h.Database).Returns(database.Object);
                Helper = mock.Object;
            }
            public WriteConcern? Applied { get; private set; }
            public Mock<IMongoCollection<TestDoc>> Collection { get; } = new Mock<IMongoCollection<TestDoc>>();
            public IMongoHelper Helper { get; }
            public Mock<IMongoCollection<TestDoc>> Scoped { get; } = new Mock<IMongoCollection<TestDoc>>();
        }
    }

    /// <summary>Builds index errors and reads index names for gateway tests.</summary>
    internal static class GatewayIndexFixtures
    {
        internal static MongoCommandException IndexConflict()
        {
            ConnectionId connection = new ConnectionId(new ServerId(new ClusterId(1), new DnsEndPoint("localhost", 27017)));
            return new MongoCommandException(connection, "index conflict", new BsonDocument("createIndexes", "c"),
                new BsonDocument { { "ok", 0 }, { "code", 85 }, { "codeName", "IndexOptionsConflict" } });
        }

        internal static async Task<List<string>> IndexNamesAsync(IMongoDatabase database, string collection)
        {
            using (IAsyncCursor<BsonDocument> cursor = await database.GetCollection<BsonDocument>(collection).Indexes.ListAsync())
            {
                List<BsonDocument> indexes = await cursor.ToListAsync();
                return indexes.Select(i => i["name"].AsString).ToList();
            }
        }
    }
}
