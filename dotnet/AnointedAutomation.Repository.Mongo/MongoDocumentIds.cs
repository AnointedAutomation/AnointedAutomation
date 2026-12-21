// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

using System.Collections.Generic;
using System.Reflection;
using System.Threading.Tasks;
using MongoDB.Bson;
using MongoDB.Driver;

namespace AnointedAutomation.Repository.Mongo
{
    internal static class MongoDocumentIds
    {
        internal static async Task<List<string>> AllAsync(IMongoCollection<BsonDocument> collection)
        {
            ProjectionDefinition<BsonDocument> projection = Builders<BsonDocument>.Projection.Include("_id");
            List<BsonDocument> documents = await collection.Find(FilterDefinition<BsonDocument>.Empty)
                .Project(projection)
                .ToListAsync();
            return documents.ConvertAll(MongoPaging.IdAsString);
        }

        internal static FilterDefinition<T> IdFilter<T>(string id)
        {
            return ObjectId.TryParse(id, out ObjectId objectId)
                ? Builders<T>.Filter.Eq("_id", objectId)
                : Builders<T>.Filter.Eq("_id", id);
        }

        internal static async Task<List<string>> PageAsync(IMongoCollection<BsonDocument> collection, int skip, int limit)
        {
            ProjectionDefinition<BsonDocument> projection = Builders<BsonDocument>.Projection.Include("_id");
            SortDefinition<BsonDocument> sort = Builders<BsonDocument>.Sort.Ascending("_id");
            List<BsonDocument> documents = await collection.Find(FilterDefinition<BsonDocument>.Empty)
                .Sort(sort)
                .Skip(skip)
                .Limit(limit)
                .Project(projection)
                .ToListAsync();
            return documents.ConvertAll(MongoPaging.IdAsString);
        }

        internal static object? Read<T>(T obj)
        {
            System.Type typeInfo = typeof(T);
            PropertyInfo? idProperty = typeInfo.GetProperty("_id");

            if (idProperty != null)
            {
                return idProperty.GetValue(obj, null);
            }

            return null;
        }
    }
}
