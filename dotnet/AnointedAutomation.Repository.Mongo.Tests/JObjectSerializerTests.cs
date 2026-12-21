// Copyright © Anointed Automation Corporation., 2026. Open source, provided "as is" without warranty (see LICENSE). Stewarded by Alexander Fields https://www.alexanderfields.me Jesus is King ✝️

// Edited by Takeria Thompson
using System.IO;
using MongoDB.Bson;
using MongoDB.Bson.IO;
using MongoDB.Bson.Serialization;
using MongoDB.Bson.Serialization.Serializers;
using Newtonsoft.Json.Linq;
using Xunit;

namespace AnointedAutomation.Repository.Mongo.Tests
{
    /// <summary>
    /// Tests for the JObjectSerializer class.
    /// </summary>
    public class JObjectSerializerTests
    {

        [Fact]
        public void Deserialize_WithBsonNull_ReturnsNull()
        {
            // Arrange
            JObjectSerializer serializer = new JObjectSerializer();

            // Create a document with a null field
            BsonDocument wrapperDoc = new BsonDocument
            {
                { "testField", BsonNull.Value }
            };

            using MemoryStream stream = new MemoryStream();
            using (BsonBinaryWriter writer = new BsonBinaryWriter(stream))
            {
                BsonDocumentSerializer.Instance.Serialize(
                    BsonSerializationContext.CreateRoot(writer),
                    new BsonSerializationArgs(),
                    wrapperDoc);
            }

            stream.Position = 0;
            using BsonBinaryReader reader = new BsonBinaryReader(stream);

            // Read the wrapper document to get to the null field
            reader.ReadStartDocument();
            reader.ReadBsonType();
            reader.SkipName();

            BsonDeserializationContext context = BsonDeserializationContext.CreateRoot(reader);
            BsonDeserializationArgs args = new BsonDeserializationArgs();

            // Act
            JObject? result = serializer.Deserialize(context, args);

            // Assert
            Assert.Null(result);
        }

        [Fact]
        public void Deserialize_WithValidBsonDocument_ReturnsJObject()
        {
            // Arrange
            JObjectSerializer serializer = new JObjectSerializer();
            BsonDocument bsonDoc = new BsonDocument
            {
                { "name", "test" },
                { "value", 456 }
            };

            using MemoryStream stream = new MemoryStream();
            using (BsonBinaryWriter writer = new BsonBinaryWriter(stream))
            {
                BsonDocumentSerializer.Instance.Serialize(
                    BsonSerializationContext.CreateRoot(writer),
                    new BsonSerializationArgs(),
                    bsonDoc);
            }

            stream.Position = 0;
            using BsonBinaryReader reader = new BsonBinaryReader(stream);
            BsonDeserializationContext context = BsonDeserializationContext.CreateRoot(reader);
            BsonDeserializationArgs args = new BsonDeserializationArgs();

            // Act
            JObject? result = serializer.Deserialize(context, args);

            // Assert
            Assert.NotNull(result);
            JToken? name = result["name"];
            Assert.NotNull(name);
            Assert.Equal("test", name.ToString());
            JToken? value = result["value"];
            Assert.NotNull(value);
            Assert.Equal(456, value.ToObject<int>());
        }

        [Fact]
        public void RoundTrip_SerializeAndDeserialize_PreservesData()
        {
            // Arrange
            JObjectSerializer serializer = new JObjectSerializer();
            JObject original = JObject.Parse("{\"id\":\"abc123\",\"count\":42,\"active\":true}");

            // Serialize
            using MemoryStream stream = new MemoryStream();
            using (BsonBinaryWriter writer = new BsonBinaryWriter(stream))
            {
                BsonSerializationContext serContext = BsonSerializationContext.CreateRoot(writer);
                serializer.Serialize(serContext, new BsonSerializationArgs(), original);
            }

            // Deserialize
            stream.Position = 0;
            using BsonBinaryReader reader = new BsonBinaryReader(stream);
            BsonDeserializationContext deserContext = BsonDeserializationContext.CreateRoot(reader);
            JObject? result = serializer.Deserialize(deserContext, new BsonDeserializationArgs());
            Assert.NotNull(result);

            // Assert
            JToken? originalId = original["id"];
            JToken? resultId = result["id"];
            Assert.NotNull(originalId);
            Assert.NotNull(resultId);
            Assert.Equal(originalId.ToString(), resultId.ToString());
            JToken? originalCount = original["count"];
            JToken? resultCount = result["count"];
            Assert.NotNull(originalCount);
            Assert.NotNull(resultCount);
            Assert.Equal(originalCount.ToObject<int>(), resultCount.ToObject<int>());
            JToken? originalActive = original["active"];
            JToken? resultActive = result["active"];
            Assert.NotNull(originalActive);
            Assert.NotNull(resultActive);
            Assert.Equal(originalActive.ToObject<bool>(), resultActive.ToObject<bool>());
        }

        [Fact]
        public void Serialize_WithEmptyJObject_SerializesEmptyDocument()
        {
            // Arrange
            JObjectSerializer serializer = new JObjectSerializer();
            JObject jObject = new JObject();

            using MemoryStream stream = new MemoryStream();
            using BsonBinaryWriter writer = new BsonBinaryWriter(stream);
            BsonSerializationContext context = BsonSerializationContext.CreateRoot(writer);
            BsonSerializationArgs args = new BsonSerializationArgs();

            // Act
            serializer.Serialize(context, args, jObject);

            // Assert
            stream.Position = 0;
            using BsonBinaryReader reader = new BsonBinaryReader(stream);
            BsonDocument resultDoc = BsonDocumentSerializer.Instance.Deserialize(
                BsonDeserializationContext.CreateRoot(reader));

            Assert.Empty(resultDoc);
        }

        [Fact]
        public void Serialize_WithNestedJObject_SerializesNestedStructure()
        {
            // Arrange
            JObjectSerializer serializer = new JObjectSerializer();
            JObject jObject = JObject.Parse("{\"outer\":{\"inner\":\"value\"},\"array\":[1,2,3]}");

            using MemoryStream stream = new MemoryStream();
            using BsonBinaryWriter writer = new BsonBinaryWriter(stream);
            BsonSerializationContext context = BsonSerializationContext.CreateRoot(writer);
            BsonSerializationArgs args = new BsonSerializationArgs();

            // Act
            serializer.Serialize(context, args, jObject);

            // Assert
            stream.Position = 0;
            using BsonBinaryReader reader = new BsonBinaryReader(stream);
            BsonDocument resultDoc = BsonDocumentSerializer.Instance.Deserialize(
                BsonDeserializationContext.CreateRoot(reader));

            Assert.True(resultDoc.Contains("outer"));
            Assert.True(resultDoc["outer"].IsBsonDocument);
            Assert.Equal("value", resultDoc["outer"]["inner"].AsString);
        }

        [Fact]
        public void Serialize_WithNullJObject_WritesNull()
        {
            // Arrange
            JObjectSerializer serializer = new JObjectSerializer();
            JObject? jObject = null;

            using MemoryStream stream = new MemoryStream();
            using BsonBinaryWriter writer = new BsonBinaryWriter(stream);

            // We need to wrap in a document to write null
            writer.WriteStartDocument();
            writer.WriteName("testField");
            BsonSerializationContext context = BsonSerializationContext.CreateRoot(writer);
            BsonSerializationArgs args = new BsonSerializationArgs();

            // Act
            serializer.Serialize(context, args, jObject);
            writer.WriteEndDocument();

            // Assert
            stream.Position = 0;
            using BsonBinaryReader reader = new BsonBinaryReader(stream);
            BsonDocument resultDoc = BsonDocumentSerializer.Instance.Deserialize(
                BsonDeserializationContext.CreateRoot(reader));

            Assert.True(resultDoc["testField"].IsBsonNull);
        }
        [Fact]
        public void Serialize_WithValidJObject_SerializesBsonDocument()
        {
            // Arrange
            JObjectSerializer serializer = new JObjectSerializer();
            JObject jObject = JObject.Parse("{\"name\":\"test\",\"value\":123}");

            using MemoryStream stream = new MemoryStream();
            using BsonBinaryWriter writer = new BsonBinaryWriter(stream);
            BsonSerializationContext context = BsonSerializationContext.CreateRoot(writer);
            BsonSerializationArgs args = new BsonSerializationArgs();

            // Act
            serializer.Serialize(context, args, jObject);

            // Assert
            stream.Position = 0;
            using BsonBinaryReader reader = new BsonBinaryReader(stream);
            BsonDocument resultDoc = BsonDocumentSerializer.Instance.Deserialize(
                BsonDeserializationContext.CreateRoot(reader));

            Assert.Equal("test", resultDoc["name"].AsString);
            Assert.Equal(123, resultDoc["value"].AsInt32);
        }
    }
}
