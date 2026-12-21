// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System;
using System.Threading;
using System.Threading.Tasks;
using AnointedAutomation.Optimization.Logging;
using MongoDB.Bson;
using MongoDB.Driver;

namespace AnointedAutomation.Repository.Mongo
{
    /// <summary>Serializes the first topology check and enforces transaction requirements on every validation.</summary>
    internal sealed class MongoTopology
    {
        private readonly Action<LogMessage> _log;
        private readonly SemaphoreSlim _topologyLock = new SemaphoreSlim(1, 1);

        internal MongoTopology(Action<LogMessage> log)
        {
            _log = log;
        }

        internal MongoTopologyKind DetectedTopology { get; private set; }

        internal static TransactionOptions? BuildTransactionOptions(MongoHelper helper)
        {
            MongoDurabilityPolicy policy = helper.Durability.StrictestPolicy;
            if (policy.IsDefault)
            {
                return null;
            }
            ReadConcern? readConcern = policy.WriteConcern == MongoWriteConcernMode.Majority ? ReadConcern.Majority : null;
            return new TransactionOptions(
                readConcern: readConcern,
                readPreference: ReadPreference.Primary,
                writeConcern: policy.ApplyTo(helper.Database.Settings.WriteConcern));
        }

        internal async Task<MongoTopologyKind> ValidateAsync(MongoHelper helper, CancellationToken cancellationToken)
        {
            if (DetectedTopology == MongoTopologyKind.Unknown)
            {
                await _topologyLock.WaitAsync(cancellationToken);
                try
                {
                    if (DetectedTopology == MongoTopologyKind.Unknown)
                    {
                        DetectedTopology = await DetectTopologyAsync(helper, cancellationToken);
                    }
                }
                finally
                {
                    _topologyLock.Release();
                }
            }
            EnforceTopology(helper, DetectedTopology);
            return DetectedTopology;
        }

        private async Task<MongoTopologyKind> DetectTopologyAsync(MongoHelper helper, CancellationToken cancellationToken)
        {
            BsonDocument reply;
            try
            {
                Command<BsonDocument> hello = new BsonDocumentCommand<BsonDocument>(new BsonDocument("hello", 1));
                reply = await helper.Database.RunCommandAsync(hello, null, cancellationToken);
            }
            catch (OperationCanceledException)
            {
                throw;
            }
            catch (Exception ex)
            {
                _log(LogMessage.Error($"MongoHelper.ValidateAsync: hello on db '{helper.DbName}' failed", ex));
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

        private void EnforceTopology(MongoHelper helper, MongoTopologyKind kind)
        {
            if (kind != MongoTopologyKind.Standalone)
            {
                return;
            }
            if (helper.Durability.Transactions == MongoTransactionMode.Required)
            {
                string message = $"MongoHelper: Transactions=Required but db '{helper.DbName}' is on a standalone server (hello has no setName). "
                    + "Transactions need a replica set or sharded cluster; run a replica set (a single-node one works) or use Auto/Off.";
                _log(LogMessage.Error(message));
                throw new InvalidOperationException(message);
            }
            if (helper.Durability.UsesMajority)
            {
                string message = $"MongoHelper: WriteConcern=Majority but db '{helper.DbName}' is on a standalone server (hello has no setName). "
                    + "Majority acknowledgement needs a replica set or sharded cluster; run a replica set or use W1/Default.";
                _log(LogMessage.Error(message));
                throw new InvalidOperationException(message);
            }
        }
    }
}
