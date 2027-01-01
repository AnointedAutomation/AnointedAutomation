// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using AnointedAutomation.ETL;
using AnointedAutomation.Repository.Mongo;
using EphemeralMongo;
using MongoDB.Bson;
using MongoDB.Driver;
using Xunit;

namespace AnointedAutomation.ETL.Tests
{
    /// <summary>Tests for Mongo target failure handling.</summary>
    public sealed class MongoFailureTests
    {
        /// <summary>Proves connection loss during write reports unknown outcomes (not false written) so callers can reconcile.</summary>
        [Fact]
        public async Task Mongo_ConnectionLoss_ReportsUnknownOutcomes()
        {
            using IMongoRunner runner = await MongoRunner.RunAsync(new MongoRunnerOptions { UseSingleNodeReplicaSet = false });
            string connectionString = runner.ConnectionString.Contains('?', StringComparison.Ordinal)
                ? runner.ConnectionString + "&serverSelectionTimeoutMS=1000&connectTimeoutMS=1000"
                : runner.ConnectionString + "?serverSelectionTimeoutMS=1000&connectTimeoutMS=1000";
            MongoHelper helper = new MongoHelper("etl_tests", connectionString);
            MongoRecordTarget target = new MongoRecordTarget(helper, "loss_" + Guid.NewGuid().ToString("N"), "id", batchSize: 2);

            // Dispose runner to force connection failure.
            runner.Dispose();

            List<MigrationRecord> batch = new List<MigrationRecord>
            {
                new MigrationRecord("1", new Dictionary<string, FieldValue> { ["id"] = FieldValue.FromString("1") }, 0),
                new MigrationRecord("2", new Dictionary<string, FieldValue> { ["id"] = FieldValue.FromString("2") }, 0),
            };

            IReadOnlyList<RecordOutcome> outcomes = await target.WriteBatchAsync(batch, false, CancellationToken.None);

            Assert.Equal(2, outcomes.Count);
            Assert.All(outcomes, o => Assert.Equal(RecordOutcomeKind.UnknownOutcome, o.Kind));
        }
    }
}
