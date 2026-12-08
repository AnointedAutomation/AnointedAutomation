// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

// Tests for the gateway operations added to IMongoHelper in 5.2.0: TryInsertAsync with a per-operation durability,
// index creation that recovers from a spec conflict, CreateCollectionAsync with a block compressor, the database-name
// keyed once guard and the leased queue base. Each fact runs against MongoHelper (its own bodies) and against a
// third-party style implementer that only supplies Database (the default interface bodies).

using MongoDB.Bson;
using MongoDB.Bson.Serialization.Attributes;
using MongoDB.Driver;
using Moq;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Xunit;

namespace AnointedAutomation.Repository.Mongo.Tests
{
    public class GatewayOperationsTests : IClassFixture<MongoServerFixture>
    {
        private readonly IMongoHelper _concrete;
        private readonly IMongoHelper _defaults;
        private readonly IMongoDatabase _database;

        public GatewayOperationsTests(MongoServerFixture fixture)
        {
            _concrete = fixture.Helper;
            _database = fixture.Helper.Database;
            Mock<IMongoHelper> mock = new Mock<IMongoHelper> { CallBase = true };
            mock.SetupGet(h => h.Database).Returns(_database);
            _defaults = mock.Object;
        }

        private IMongoHelper Pick(bool useDefaultBodies) => useDefaultBodies ? _defaults : _concrete;

        private static string NewCollection() => "o_" + Guid.NewGuid().ToString("N");

        private static TestDoc Doc(string name, int value)
        {
            return new TestDoc { Id = ObjectId.GenerateNewId().ToString(), Name = name, Value = value };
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
            Assert.Equal(1, await helper.CountAsync(coll, Builders<TestDoc>.Filter.Eq(d => d.Id, doc.Id)));
        }

        [Theory]
        [InlineData(false)]
        [InlineData(true)]
        public async Task TryInsert_DuplicateKey_ReturnsFalseAndKeepsTheFirstDocument(bool useDefaultBodies)
        {
            IMongoHelper helper = Pick(useDefaultBodies);
            string coll = NewCollection();
            TestDoc first = Doc("first", 1);
            await helper.CreateDocumentAsync(coll, first);
            TestDoc second = new TestDoc { Id = first.Id, Name = "second", Value = 2 };

            bool inserted = await helper.TryInsertAsync(coll, second, MongoDurabilityPolicy.Default, CancellationToken.None);

            Assert.False(inserted);
            TestDoc? stored = await helper.GetSingleAsync(coll, Builders<TestDoc>.Filter.Eq(d => d.Id, first.Id), CancellationToken.None);
            Assert.NotNull(stored);
            Assert.Equal("first", stored.Name);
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
            Mock<IMongoDatabase> database = new Mock<IMongoDatabase>();
            database.Setup(d => d.GetCollection<TestDoc>("docs", It.IsAny<MongoCollectionSettings>())).Returns(collection.Object);
            Mock<IMongoHelper> mock = new Mock<IMongoHelper> { CallBase = true };
            mock.SetupGet(h => h.Database).Returns(database.Object);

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
            Mock<IMongoDatabase> database = new Mock<IMongoDatabase>();
            database.Setup(d => d.GetCollection<TestDoc>("docs", It.IsAny<MongoCollectionSettings>())).Returns(collection.Object);
            Mock<IMongoHelper> mock = new Mock<IMongoHelper> { CallBase = true };
            mock.SetupGet(h => h.Database).Returns(database.Object);

            await mock.Object.TryInsertAsync("docs", Doc("a", 1), MongoDurabilityPolicy.Default, CancellationToken.None);

            collection.Verify(c => c.WithWriteConcern(It.IsAny<WriteConcern>()), Times.Never);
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
            await helper.CreateDocumentAsync(coll, Doc("dup", 1));
            await Assert.ThrowsAsync<MongoWriteException>(() => helper.CreateDocumentAsync(coll, Doc("dup", 2), CancellationToken.None));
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

        [Fact]
        public async Task EnsureIndexRecreating_NullModel_Throws()
        {
            await Assert.ThrowsAsync<ArgumentNullException>(() => _concrete.EnsureIndexRecreatingOnConflictAsync<TestDoc>(NewCollection(), null!, CancellationToken.None));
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
        public async Task CreateCollection_BlankName_Throws()
        {
            await Assert.ThrowsAsync<ArgumentException>(() => _concrete.CreateCollectionAsync(" ", MongoBlockCompressor.Zstd, CancellationToken.None));
        }

        [Fact]
        public async Task CreateCollection_UnknownCompressor_Throws()
        {
            await Assert.ThrowsAsync<ArgumentOutOfRangeException>(() => _concrete.CreateCollectionAsync(NewCollection(), (MongoBlockCompressor)99, CancellationToken.None));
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

        [Fact]
        public void OncePerDatabase_BlankScopeOrDatabase_Throws()
        {
            Assert.Throws<ArgumentException>(() => MongoOncePerDatabase.Run(" ", "tenant_a", () => { }));
            Assert.Throws<ArgumentException>(() => MongoOncePerDatabase.Run("scope", "", () => { }));
        }

        // ---- MongoLeasedQueueBase ----

        public enum JobStatus
        {
            Queued = 0,
            Running = 1,
            Done = 2
        }

        public class Job
        {
            [BsonId]
            [BsonRepresentation(BsonType.ObjectId)]
            public string? Id { get; set; }

            public int Priority { get; set; }

            public JobStatus Status { get; set; }

            public DateTime? LeaseUntil { get; set; }

            public int Attempts { get; set; }
        }

        private sealed class JobQueue : MongoLeasedQueueBase<Job, JobStatus>
        {
            public JobQueue(IMongoHelper mongo, string collection) : base(mongo, collection) { }

            protected override System.Linq.Expressions.Expression<Func<Job, JobStatus>> StatusField => j => j.Status;

            protected override System.Linq.Expressions.Expression<Func<Job, DateTime?>> LeaseField => j => j.LeaseUntil;

            protected override System.Linq.Expressions.Expression<Func<Job, int>> AttemptsField => j => j.Attempts;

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

            public Task<long> ReclaimAsync(DateTime now)
            {
                return ReclaimExpiredAsync(JobStatus.Running, JobStatus.Queued, now, Builders<Job>.Update.Inc(AttemptsField, 0), CancellationToken.None);
            }

            public Task FinishAsync(string id)
            {
                return Mongo.UpdateDocumentAsync(CollectionName, Builders<Job>.Filter.Eq(j => j.Id, id),
                    Builders<Job>.Update.Combine(Builders<Job>.Update.Set(StatusField, JobStatus.Done), ClearLease()), CancellationToken.None);
            }
        }

        private async Task<string> SeedJobsAsync(params Job[] jobs)
        {
            string coll = NewCollection();
            await _concrete.CreateManyAsync(coll, jobs);
            return coll;
        }

        private static Job NewJob(int priority, JobStatus status, DateTime? lease)
        {
            return new Job { Id = ObjectId.GenerateNewId().ToString(), Priority = priority, Status = status, LeaseUntil = lease };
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
    }
}
