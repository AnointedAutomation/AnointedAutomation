// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using MongoDB.Bson;
using MongoDB.Driver;
using MongoDB.Driver.Core.Clusters;
using MongoDB.Driver.Core.Connections;
using MongoDB.Driver.Core.Servers;
using Moq;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Threading;
using System.Threading.Tasks;
using Xunit;

namespace AnointedAutomation.Repository.Mongo.Tests
{
    public class GatewayAdditionalOperationsTests : IClassFixture<MongoServerFixture>
    {
        private readonly IMongoHelper _concrete;
        private readonly IMongoDatabase _database;
        private readonly IMongoHelper _defaults;

        public GatewayAdditionalOperationsTests(MongoServerFixture fixture)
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

        private static TestDoc Doc(string name, int value)
        {
            return new TestDoc { Id = ObjectId.GenerateNewId().ToString(), Name = name, Value = value };
        }

        private static string NewCollection() => "o_" + Guid.NewGuid().ToString("N");

        private IMongoHelper Pick(bool useDefaultBodies) => useDefaultBodies ? _defaults : _concrete;
    }
}
