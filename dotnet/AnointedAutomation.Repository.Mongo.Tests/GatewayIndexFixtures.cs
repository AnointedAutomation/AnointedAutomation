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
